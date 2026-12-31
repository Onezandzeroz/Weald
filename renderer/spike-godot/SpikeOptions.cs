using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

/// <summary>
/// What the spike was asked to do, from the arguments after "++" on Godot's command line. Every
/// number that changes the load is here, so a results file can name the run exactly.
/// </summary>
public sealed record SpikeOptions(
    int Frames,
    string? FramesOut,
    int Avatars,
    int Env,
    int Segments,
    Viewport.Msaa Msaa,
    Vector2I Resolution,
    int Warmup,
    double WarmupSeconds,
    double Seconds,
    bool Xr,
    bool Pin,
    bool Orbit,
    IReadOnlyList<(string Path, int Frame)> Shots)
{
    /// <summary>
    /// What SteamVR asks of an Index at the reference setting of 100 percent: 2016 by 2240 per eye,
    /// which is 1.4 times the panel on each axis, not the panel itself. A desktop run renders both
    /// eyes of it, so its load of pixels is the headset's. The first matrix rendered the panel's
    /// 2880 by 1600 and so drew half the pixels.
    /// </summary>
    public static readonly Vector2I ReferenceResolution = new(2016 * 2, 2240);

    /// <summary>The samples per pixel the MSAA setting names, for the setup line of a run.</summary>
    public int MsaaSamples => Msaa switch
    {
        Viewport.Msaa.Msaa2X => 2,
        Viewport.Msaa.Msaa4X => 4,
        Viewport.Msaa.Msaa8X => 8,
        _ => 0,
    };

    public const string Usage = """
        --frames=N         frames to run before quitting; 0 runs until closed (default 0)
        --seconds=S         seconds to run, at least, from the first frame; with --frames, both must be met (default 0)
        --frames-out=PATH  write one CSV line per frame to PATH
        --avatars=N        avatars in the crowd (default 50)
        --env=N            extra instanced boxes behind the crowd (default 0)
        --segments=N       segments around each bone of the avatar mesh (default 28)
        --msaa=N           0, 2, 4 or 8 (default 4)
        --resolution=WxH   desktop render resolution (default 4032x2240, both eyes of an Index at SteamVR's 100 percent)
        --warmup=N         frames left out of the summary (default 60)
        --warmup-seconds=S  seconds left out of the summary too, so a run measures a machine's steady state, not its burst (default 0)
        --xr               render through OpenXR
        --pin              with --xr, keep the fixed standing view instead of following the headset
        --shot=PATH        save a frame as a PNG at the end of the run (desktop runs only)
        --shot=PATH@FRAME  save it at frame FRAME instead, so one run can show two moments
        --orbit            turn the fixed view slowly, so two shots from one run show whether a shot is the frame that was drawn
        """;

    public static SpikeOptions Parse(string[] args)
    {
        var frames = 0;
        string? framesOut = null;
        var avatars = 50;
        var env = 0;
        var segments = AvatarFactory.DefaultSegments;
        var msaa = Viewport.Msaa.Msaa4X;
        var resolution = ReferenceResolution;
        var warmup = 60;
        var warmupSeconds = 0.0;
        var seconds = 0.0;
        var xr = false;
        var pin = false;
        var orbit = false;
        var shots = new List<(string Path, int Frame)>();

        foreach (var arg in args)
        {
            if (arg == "--help")
            {
                Console.WriteLine(Usage);
                System.Environment.Exit(0);
            }

            var split = arg.IndexOf('=');
            var key = split < 0 ? arg : arg[..split];
            var value = split < 0 ? "" : arg[(split + 1)..];

            switch (key)
            {
                case "--frames": frames = Number(key, value); break;
                case "--frames-out": framesOut = value; break;
                case "--avatars": avatars = Number(key, value); break;
                case "--env": env = Number(key, value); break;
                case "--segments": segments = Number(key, value); break;
                case "--msaa":
                    msaa = Number(key, value) switch { 0 => Viewport.Msaa.Disabled, 2 => Viewport.Msaa.Msaa2X, 4 => Viewport.Msaa.Msaa4X, 8 => Viewport.Msaa.Msaa8X, _ => throw Bad(key, value, "0, 2, 4 or 8") };
                    break;
                case "--resolution":
                    var size = value.Split('x');
                    if (size.Length != 2)
                    {
                        throw Bad(key, value, "a width and height like 2880x1600");
                    }

                    resolution = new Vector2I(int.Parse(size[0], CultureInfo.InvariantCulture), int.Parse(size[1], CultureInfo.InvariantCulture));
                    break;
                case "--warmup": warmup = Number(key, value); break;
                case "--warmup-seconds": warmupSeconds = Clock(key, value); break;
                case "--seconds": seconds = Clock(key, value); break;
                case "--xr": xr = true; break;
                case "--pin": pin = true; break;
                case "--orbit": orbit = true; break;
                case "--shot":
                    var at = value.LastIndexOf('@');
                    shots.Add(at > 0 && int.TryParse(value[(at + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var frame)
                        ? (value[..at], frame)
                        : (value, 0));
                    break;
                default: throw new FormatException($"Unknown argument {key}. Options:\n{Usage}");
            }
        }

        if (pin && !xr)
        {
            throw new FormatException("--pin keeps the view fixed in VR; it needs --xr.");
        }

        return new SpikeOptions(frames, framesOut, avatars, env, segments, msaa, resolution, warmup, warmupSeconds, seconds, xr, pin, orbit, shots);
    }

    private static double Clock(string key, string value)
    {
        if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds))
        {
            throw Bad(key, value, "a number of seconds");
        }

        return seconds;
    }

    private static int Number(string key, string value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            throw Bad(key, value, "a whole number");
        }

        return number;
    }

    private static FormatException Bad(string key, string value, string expected) => new($"{key} got '{value}' and needs {expected}. Options:\n{Usage}");
}
