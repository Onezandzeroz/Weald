"""Prints the timeline of a spike run's slow frames, from the frame log.

A stall is a frame whose interval is long. This places it: in the contract's work (build, encode,
decode, apply, read in the frame itself), in the engine's process or physics step (Godot's report for
the frame before), on the GPU (the engine's measured render time), or outside the engine's frame,
in the wait between frames for the compositor, the driver or the system. The last is what is left.

    py -3.10 renderer/spike-godot/stall_timeline.py <frames.csv[.gz]> [--over-ms 50] [--limit 40]

Prints every frame over the threshold, then the medians of each phase over the measured frames
beside those over the slow ones, and where the slow frames' time went on the whole.
"""
import argparse
import csv
import gzip
import json
import statistics
import sys
from pathlib import Path


def open_log(path):
    return gzip.open(path, "rt", newline="") if path.endswith(".gz") else open(path, newline="")


def phases(row):
    contract = sum(float(row[k]) for k in ("build_ms", "encode_ms", "decode_ms", "apply_ms"))
    return {
        "interval": float(row["interval_ms"]),
        "contract": contract,
        "process": float(row["process_ms"]),
        "physics": float(row["physics_ms"]),
        "gpu": float(row["gpu_ms"]),
    }


def outside(p):
    return max(0.0, p["interval"] - p["contract"] - p["process"] - p["physics"])


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("log")
    parser.add_argument("--over-ms", type=float, default=50.0, help="a frame slower than this is a stall (default 50)")
    parser.add_argument("--limit", type=int, default=40, help="how many stall lines to print")
    parser.add_argument("--from-frame", type=int, default=0, help="the first measured frame, when the run's summary is not beside the log")
    args = parser.parse_args()

    with open_log(args.log) as handle:
        # The frame log separates its columns with a comma and a space, so every key but the first carries the space.
        rows = [{key.strip(): value for key, value in row.items()} for row in csv.DictReader(handle)]
    if not rows or "process_ms" not in rows[0]:
        print("this log predates the timeline columns (process_ms, physics_ms, unix_ms)")
        return 2

    # The measured window starts where the run's summary says the warm-up ended: before it, start-up and the
    # early screenshot make frames slow by design. A log without its summary is read whole, or from --from-frame.
    first = args.from_frame
    summary = Path(args.log)
    for suffix in (".csv.gz", ".csv"):
        if summary.name.endswith(suffix):
            summary = summary.with_name(summary.name[: -len(suffix)] + ".json")
            break
    if args.from_frame == 0 and summary.exists():
        with open(summary, encoding="utf-8") as handle:
            first = json.load(handle).get("frames_before_measurement", 0)

    all_frames = [phases(row) for row in rows[first:]]
    slow = [(i, p) for i, p in enumerate(all_frames) if p["interval"] > args.over_ms]
    print(f"{len(rows)} frames, {len(rows) - first} measured from frame {first + 1}, {len(slow)} measured frames over {args.over_ms:g} ms")
    print(f"{'frame':>6} {'interval':>9} {'contract':>9} {'process':>8} {'physics':>8} {'gpu':>7} {'outside':>8}  gen0 gen1  unix")
    for i, p in slow[: args.limit]:
        row = rows[first + i]
        print(f"{first + i + 1:>6} {p['interval']:>9.2f} {p['contract']:>9.2f} {p['process']:>8.2f} {p['physics']:>8.2f} {p['gpu']:>7.2f} {outside(p):>8.2f}  {row['gen0']:>4} {row['gen1']:>4}  {row['unix_ms']}")

    def med(key, items):
        return statistics.median(items[key] for _, items in items) if items else 0.0

    print()
    print(f"{'phase':<10} {'measured':>11} {'slow frames':>12}")
    for key in ("interval", "contract", "process", "physics", "gpu"):
        print(f"{key:<10} {med(key, list(enumerate(all_frames))):>11.3f} {med(key, slow):>12.3f}")
    print(f"{'outside':<10} {statistics.median(outside(p) for p in all_frames):>11.3f} {statistics.median(outside(p) for _, p in slow) if slow else 0.0:>12.3f}")

    if not slow:
        return 0

    # Where the slow frames' time went, over what a frame usually costs.
    usual = statistics.median(p["interval"] for p in all_frames)
    excess = {"contract": 0.0, "process": 0.0, "physics": 0.0, "gpu": 0.0, "outside": 0.0}
    for _, p in slow:
        excess["contract"] += max(0.0, p["contract"] - med("contract", list(enumerate(all_frames))))
        excess["process"] += max(0.0, p["process"] - med("process", list(enumerate(all_frames))))
        excess["physics"] += max(0.0, p["physics"] - med("physics", list(enumerate(all_frames))))
        excess["gpu"] += max(0.0, p["gpu"] - med("gpu", list(enumerate(all_frames))))
    beyond = sum(max(0.0, p["interval"] - usual) for _, p in slow)
    excess["outside"] = max(0.0, beyond - sum(excess.values()))
    total = sum(excess.values()) or 1.0
    print()
    print(f"the slow frames spend {beyond / 1000:.3f} s beyond a usual frame of {usual:.2f} ms:")
    for key, value in sorted(excess.items(), key=lambda pair: -pair[1]):
        print(f"  {key:<10} {value / 1000:>8.3f} s  {value / total:>5.0%}")

    largest = max(excess, key=excess.get)
    verdict = {
        "contract": "in the contract's work: the kernel's build or the codec",
        "process": "in the engine's process step: profile the engine, not the contract",
        "physics": "in the engine's physics step",
        "gpu": "on the GPU: the measured render time grows with the stall",
        "outside": "outside the engine's frame, in the wait between frames: the compositor, the driver or the system",
    }[largest]
    print()
    print(f"mostly {verdict}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
