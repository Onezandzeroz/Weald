"""Records the headset half of the renderer spike's measurement protocol.

Needs the Valve Index plugged in and SteamVR running, with the headset on the desk and not worn:
the view is pinned at the standing pose, so it does not matter which way the headset lies. The
rendering path is the real one: OpenXR, stereo at what SteamVR asks for 100 percent, the
compositor's pacing. Set SteamVR to 90 Hz and its render resolution to 100 percent first.
See docs/05-product/08-renderer-spike-protocol.md.

The pass rule for a count is the worst of three runs: zero late frames, in runs that measured at
least 1,800 frames (20 seconds at 90 Hz). A run that measured fewer is refused: the headset was
not presenting. Each run takes two shots, from a witness viewport that shares the headset's scene,
and is refused if they match, as a desktop run is.

    py -3.10 renderer/spike-godot/run_headset.py             # 20 and 50 avatars, three runs each
    py -3.10 renderer/spike-godot/run_headset.py --runs 1    # one run per count, to check the setup
    py -3.10 renderer/spike-godot/run_headset.py --measured 60 --out results/<date>-headset-long
        # the same runs, 60 s measured each: how often a count drops a frame. Not the protocol's matrix.
"""

import argparse
import gzip
import json
import shutil
import statistics
from datetime import date
from pathlib import Path

import run_protocol as base

COUNTS = (20, 50)
WARMUP_SECONDS = 15
MEASURED_SECONDS = 20.0  # 1,800 frames at 90 Hz, 2,400 at 120 Hz: the rule is in seconds


def run(godot: Path, avatars: int, out: Path, measured_seconds: float) -> dict:
    """One headset run. Returns the setup line, the summary and the clock; refuses a run that did not present."""
    csv_path = out.with_suffix(".csv")
    early, late = out.with_name(out.name + "-early.png"), out.with_name(out.name + "-late.png")
    clock_samples = out.with_name(out.name + "-clock.csv")

    command = [
        str(godot), "--xr-mode", "on", "--path", str(base.PROJECT), "++",
        "--xr", "--pin", f"--seconds={WARMUP_SECONDS + measured_seconds}", f"--warmup-seconds={WARMUP_SECONDS}",
        f"--avatars={avatars}", f"--frames-out={csv_path}", f"--shot={early}@{base.EARLY_SHOT_FRAME}", f"--shot={late}",
    ]
    result = base.sampled_run(command, out)

    out.with_suffix(".log").write_text(result.stdout + result.stderr, encoding="utf-8")
    setup = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE setup:")), None)
    summary = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE summary ")), None)
    failed = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE failed:")), None)
    if result.returncode != 0 or setup is None or summary is None:
        raise SystemExit(f"Run {out.name} failed (exit {result.returncode}): {failed or result.stdout[-800:]}")

    measured = json.loads(summary[len("HEARTH_SPIKE summary "):])
    if measured.get("late_frames") is None or measured.get("measured_seconds", 0) < measured_seconds - 0.5:
        raise SystemExit(f"Run {out.name} measured {measured.get('measured_seconds', 0):.1f} s, less than the "
                         f"{measured_seconds:.0f} s of a headset that was presenting. Is SteamVR running with the headset connected?")
    if measured.get("node_pose_changes", 0) < measured["measured_frames"]:
        raise SystemExit(f"Run {out.name}: the avatars' bones did not take a new pose every frame. Not recording it.")
    base.keep_shots(early, late, out.name, animated=True)
    measured["cpu_clock"] = base.clock_mhz(clock_samples)
    measured["eye"] = next((word[4:] for word in setup.split() if word.startswith("eye=")), "?")
    out.with_suffix(".json").write_text(json.dumps(measured, indent=2), encoding="utf-8")

    with open(csv_path, "rb") as src, gzip.open(csv_path.with_suffix(".csv.gz"), "wb", compresslevel=9) as dst:
        shutil.copyfileobj(src, dst)
    csv_path.unlink()
    return {"setup": setup, "summary": measured}


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--godot", type=Path, default=base.DEFAULT_GODOT)
    parser.add_argument("--counts", type=int, nargs="+", default=list(COUNTS))
    parser.add_argument("--runs", type=int, default=3)
    parser.add_argument("--out", type=Path, default=base.PROJECT / "results" / f"{date.today().isoformat()}-headset")
    parser.add_argument("--measured", type=float, default=MEASURED_SECONDS,
                        help="seconds measured per run, after the 15 s of warm-up (default 20, the protocol's)")
    args = parser.parse_args()
    # Absolute, because Godot resolves the paths it is given against the project folder, not here.
    args.out = args.out.resolve()
    args.out.mkdir(parents=True, exist_ok=True)

    runs = []
    print("The picture goes to the headset's compositor. Godot's desktop window shows nothing in this mode, so it is\n"
          "minimised; to watch the picture, open SteamVR's display mirror or put the headset on.", flush=True)
    for avatars in args.counts:
        for index in range(1, args.runs + 1):
            name = f"avatars-{avatars:02d}-run-{index}"
            print(f"running {name} ({WARMUP_SECONDS + args.measured:.0f}s) ...", flush=True)
            record = run(args.godot, avatars, args.out / name, args.measured)
            runs.append((avatars, index, record["setup"], record["summary"]))
            s = record["summary"]
            print(f"  {s['refresh_hz']:.0f} Hz, eye {s['eye']}: interval p50 {s['interval_ms']['p50']:.2f} ms, "
                  f"p99 {s['interval_ms']['p99']:.2f} ms, max {s['interval_ms']['max']:.2f} ms, late {s['late_frames']} "
                  f"of {s['measured_frames']} frames; cpu {s['cpu_clock']['p50_mhz']} MHz", flush=True)

    print("\n| Avatars | Runs | Refresh | Eye | measured s (least) | late frames (most) | interval p99 (worst) | interval max (worst) | CPU clock p50 | Rule |")
    print("|---:|---:|---:|---:|---:|---:|---:|---:|---|")
    verdicts = {}
    for avatars in args.counts:
        summaries = [s for a, _, _, s in runs if a == avatars]
        least = min(s["measured_seconds"] for s in summaries)
        late = max(s["late_frames"] for s in summaries)
        verdict = "**pass**" if least >= args.measured - 0.5 and late == 0 else "**miss**"
        verdicts[avatars] = verdict
        clocks = [s["cpu_clock"]["p50_mhz"] for s in summaries]
        print(f"| {avatars} | {len(summaries)} | {summaries[0]['refresh_hz']:.0f} Hz | {summaries[0]['eye']} | {least:.1f} | {late} | "
              f"{max(s['interval_ms']['p99'] for s in summaries):.2f} ms | {max(s['interval_ms']['max'] for s in summaries):.2f} ms | "
              f"{statistics.median(clocks):.0f} MHz | {verdict} |")

    (args.out / "runs.json").write_text(json.dumps([
        {"avatars": a, "run": i, "setup": setup, "summary": s} for a, i, setup, s in runs
    ], indent=2), encoding="utf-8")
    try:
        where = args.out.relative_to(base.REPO)
    except ValueError:
        where = args.out
    print(f"\nEvidence kept in {where}")


if __name__ == "__main__":
    main()
