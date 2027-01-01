using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

/// <summary>
/// One line per frame to a CSV, then percentiles over the frames the caller marked as measured.
/// The rest are warm-up: shaders compile, buffers upload, the first packet is a full reload, and a
/// machine's burst gives way to its steady state. Every time is milliseconds.
/// </summary>
public sealed class FrameLog : IDisposable
{
    /// <summary>Whether a compositor paces the loop, as a headset's does. A desktop run is not paced.</summary>
    private readonly bool _paced;

    private readonly List<double> _warmupIntervals = [];

    /// <summary>
    /// The refresh rate a paced run is held to, or 0 when nothing paces it. It is read off the
    /// warm-up frames: a compositor releases a frame per refresh period, so their median interval
    /// is that period. The engine does not report the rate itself.
    /// </summary>
    public double RefreshHz { get; private set; }

    /// <summary>A frame slower than this has missed its slot and the compositor reprojects the last one.</summary>
    public double LateAfter => RefreshHz > 0 ? 1000.0 / RefreshHz * 1.5 : double.MaxValue;

    private double _measuredSeconds;

    /// <param name="Interval">Wall-clock time since the previous frame began. The frame's cost.</param>
    /// <param name="Build">The kernel's work: drawing the world and posing the avatars.</param>
    /// <param name="Encode">Writing the packet to bytes with the contract codec.</param>
    /// <param name="Decode">Reading it back on the renderer's side.</param>
    /// <param name="Apply">Turning the packet into Godot nodes: bone poses, transforms, lights.</param>
    /// <param name="Gpu">What the engine reports for the GPU's render of the frame before this one.</param>
    /// <param name="Process">The engine's process step of the frame before this one, as Godot reports it: every node's work, this one's included.</param>
    /// <param name="Physics">The engine's physics step of the frame before this one.</param>
    /// <param name="UnixMs">The wall clock when this frame began, to line a frame up with a system log.</param>
    public readonly record struct Sample(double Interval, double Build, double Encode, double Decode, double Apply, double Gpu, int DrawCalls, long Primitives, double Process, double Physics, double UnixMs);

    /// <summary>
    /// Where a frame's time went, which is what attributes or bounds a stall. The contract's work is
    /// read in the frame itself; the engine's process and physics are Godot's for the frame before; what
    /// is left of the interval was spent outside the engine's frame, in the wait for the compositor, the
    /// driver or the system.
    /// </summary>
    public readonly record struct Timeline(double Interval, double Contract, double Process, double Physics, double Gpu)
    {
        /// <summary>The interval less the contract's work and the engine's two steps. Small and it is the wait between frames.</summary>
        public double Outside => Interval - Contract - Process - Physics;
    }

    public Timeline Of(Sample sample) => new(sample.Interval, sample.Build + sample.Encode + sample.Decode + sample.Apply, sample.Process, sample.Physics, sample.Gpu);

    /// <summary>What the garbage collector did between this frame and the last: bytes allocated, and collections by generation.</summary>
    private readonly record struct Collections(long AllocatedBytes, int Gen0, int Gen1, int Gen2);

    private static readonly string[] Columns =
    [
        "frame", "interval_ms", "build_ms", "encode_ms", "decode_ms", "apply_ms", "gpu_ms", "draw_calls", "primitives",
        "alloc_kb", "gen0", "gen1", "gen2",
        "process_ms", "physics_ms", "unix_ms",
    ];

    private readonly StreamWriter? _writer;

    private readonly List<Sample> _samples = [];
    private readonly List<Collections> _collections = [];

    private long _allocatedBytes;
    private int _gen0, _gen1, _gen2;
    private bool _counted;

    private int _frames;

    public FrameLog(string? path, bool paced)
    {
        _paced = paced;
        if (path is not null)
        {
            // Flushed as it is written: a run that is killed must still leave its frames on disk.
            _writer = new StreamWriter(path, append: false) { NewLine = "\n", AutoFlush = true };
            _writer.WriteLine(string.Join(", ", Columns));
        }
    }

    public int Frames => _frames;

    /// <summary>Anything the run should state about itself that is not a timing: integrity checks, mostly.</summary>
    public Dictionary<string, object> Notes { get; } = [];

    /// <param name="measured">Whether the frame counts toward the summary. The caller decides when the warm-up is over.</param>
    public void Add(Sample sample, bool measured)
    {
        _frames++;

        // Read at the same point each frame, so a frame's counts cover the span of its interval.
        var allocated = GC.GetTotalAllocatedBytes();
        var (g0, g1, g2) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        var collected = _counted ? new Collections(allocated - _allocatedBytes, g0 - _gen0, g1 - _gen1, g2 - _gen2) : default;
        (_allocatedBytes, _gen0, _gen1, _gen2, _counted) = (allocated, g0, g1, g2, true);

        if (_writer is not null)
        {
            _writer.WriteLine(string.Join(", ", _frames, Millis(sample.Interval), Millis(sample.Build), Millis(sample.Encode), Millis(sample.Decode), Millis(sample.Apply), Millis(sample.Gpu), sample.DrawCalls, sample.Primitives,
                collected.AllocatedBytes / 1024, collected.Gen0, collected.Gen1, collected.Gen2,
                Millis(sample.Process), Millis(sample.Physics), sample.UnixMs));
        }

        if (!measured)
        {
            if (_paced && sample.Interval > 0)
            {
                _warmupIntervals.Add(sample.Interval);
            }

            return;
        }

        if (_paced && RefreshHz == 0 && _warmupIntervals.Count > 0)
        {
            _warmupIntervals.Sort();
            RefreshHz = Math.Round(1000.0 / _warmupIntervals[_warmupIntervals.Count / 2]);
        }

        _samples.Add(sample);
        _collections.Add(collected);
        _measuredSeconds += sample.Interval / 1000;
    }

    /// <summary>
    /// The steady state as one JSON object, with percentiles by the nearest-rank method. The two
    /// clocks are reported beside each other: the animation's and the wall's. Their ratio says
    /// whether the motion ran at real speed, which a still shot cannot.
    /// </summary>
    public string Summary(double animatedSeconds, double wallSeconds)
    {
        var summary = new Dictionary<string, object>
        {
            ["frames"] = _frames,
            ["frames_before_measurement"] = _frames - _samples.Count,
            ["measured_frames"] = _samples.Count,
            ["refresh_hz"] = RefreshHz,
            ["measured_seconds"] = _measuredSeconds,
            ["late_frame_after_ms"] = LateAfter,
            ["animated_seconds"] = animatedSeconds,
            ["wall_seconds"] = wallSeconds,
        };
        if (_samples.Count > 0)
        {
            summary["late_frames"] = _samples.Count(s => s.Interval > LateAfter);
            summary["interval_ms"] = Spread(_samples, s => s.Interval);
            summary["gpu_ms"] = Spread(_samples, s => s.Gpu);
            summary["build_ms"] = Spread(_samples, s => s.Build);
            summary["encode_ms"] = Spread(_samples, s => s.Encode);
            summary["decode_ms"] = Spread(_samples, s => s.Decode);
            summary["apply_ms"] = Spread(_samples, s => s.Apply);
            summary["draw_calls"] = _samples.Max(s => s.DrawCalls);
            summary["primitives"] = _samples.Max(s => s.Primitives);
            summary["alloc_kb_per_frame"] = _collections.Average(c => c.AllocatedBytes) / 1024.0;
            summary["collections"] = new Dictionary<string, int>
            {
                ["gen0"] = _collections.Sum(c => c.Gen0),
                ["gen1"] = _collections.Sum(c => c.Gen1),
                ["gen2"] = _collections.Sum(c => c.Gen2),
            };

            // The interval of the frames a collection fell in, beside the others: whether the tail is the collector's.
            summary["interval_ms_by_collections"] = new Dictionary<string, object?>
            {
                ["none"] = SpreadWhere(c => c.Gen0 + c.Gen1 + c.Gen2 == 0),
                ["gen0"] = SpreadWhere(c => c.Gen0 > 0 && c.Gen1 + c.Gen2 == 0),
                ["gen1"] = SpreadWhere(c => c.Gen1 > 0 && c.Gen2 == 0),
                ["gen2"] = SpreadWhere(c => c.Gen2 > 0),
            };
        }

        foreach (var (key, value) in Notes)
        {
            summary[key] = value;
        }

        return JsonSerializer.Serialize(summary);
    }

    private static Dictionary<string, double> Spread(List<Sample> samples, Func<Sample, double> pick)
    {
        var values = new List<double>(samples.Count);
        for (var i = 0; i < samples.Count; i++)
        {
            values.Add(pick(samples[i]));
        }

        return Spread(values);
    }

    /// <summary>The interval of the measured frames whose collections match, or null when no frame does.</summary>
    private object? SpreadWhere(Func<Collections, bool> match)
    {
        var values = new List<double>();
        for (var i = 0; i < _samples.Count; i++)
        {
            if (match(_collections[i]))
            {
                values.Add(_samples[i].Interval);
            }
        }

        if (values.Count == 0)
        {
            return null;
        }

        var spread = Spread(values);
        spread["frames"] = values.Count;
        return spread;
    }

    private static Dictionary<string, double> Spread(List<double> values)
    {
        values.Sort();
        return new Dictionary<string, double>
        {
            ["p50"] = Percentile(values, 50),
            ["p95"] = Percentile(values, 95),
            ["p99"] = Percentile(values, 99),
            ["max"] = values[^1],
        };
    }

    private static double Percentile(List<double> sorted, double p) => sorted[(int)Math.Ceiling(p / 100 * sorted.Count) - 1];

    private static string Millis(double value) => value.ToString("0.000", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        _writer?.Dispose();
    }
}
