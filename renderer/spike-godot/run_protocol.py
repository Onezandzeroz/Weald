"""Runs the renderer spike's measurement protocol and keeps every run's evidence.

Desktop proxy only; the headset runs have their own runner, run_headset.py, which needs SteamVR
up and the headset on the desk. See docs/05-product/08-renderer-spike-protocol.md.

Each run loads the machine for a warm-up before it measures, because a laptop's first seconds
run at a burst clock that its sustained load cannot hold. The CPU clock is sampled every second
through the run and kept with the evidence, so a run says which clock it measured.

    py -3.10 renderer/spike-godot/run_protocol.py                 # the full matrix, three runs per count
    py -3.10 renderer/spike-godot/run_protocol.py --runs 1        # one pass, for a smoke check
    py -3.10 renderer/spike-godot/run_protocol.py --counts 50 --msaa 0 --out results/<date>-desktop-msaa0
        # a diagnostic: where the GPU's time goes. Not the protocol's matrix.
"""

import argparse
import csv
import gzip
import json
import os
import shutil
import statistics
import subprocess
import winreg
from datetime import date
from pathlib import Path

PROJECT = Path(__file__).resolve().parent
REPO = PROJECT.parent.parent
DEFAULT_GODOT = Path(r"C:\Users\Jesst\AIALL\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe")
DOTNET_ROOT = Path.home() / ".dotnet"

COUNTS = (0, 10, 20, 50)
WARMUP_SECONDS, RUN_SECONDS = 15, 30

# Reading a frame back to the CPU stalls the loop for a fifth of a second, so the early shot is taken
# early in the warm-up, where nothing is measured, and the late one after the last measured frame.
EARLY_SHOT_FRAME = 60
CLOCK_COUNTER = r"\Processor Information(*)\% Processor Performance"


def environment() -> dict:
    """The process environment Godot needs on this machine: the per-user .NET runtime."""
    return dict(os.environ, DOTNET_ROOT=str(DOTNET_ROOT))


def nominal_mhz() -> int:
    with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"HARDWARE\DESCRIPTION\System\CentralProcessor\0") as key:
        return winreg.QueryValueEx(key, "~MHz")[0]


def clock_mhz(samples: Path) -> dict:
    """Per-second CPU clock over a run: the fastest logical processor's percent of nominal, in MHz."""
    with open(samples, newline="") as handle:
        rows = list(csv.reader(handle))
    fastest = []
    for row in rows[1:]:
        values = [float(v) for v in row[1:] if v.strip()]
        if values:
            fastest.append(max(values))
    mhz = [v * nominal_mhz() / 100 for v in fastest]
    warmup, measured = mhz[1:WARMUP_SECONDS + 1], mhz[WARMUP_SECONDS + 1:]
    whole = lambda values, pick: round(pick(values)) if values else 0
    return {
        "warmup_min_mhz": whole(warmup, min),
        "min_mhz": whole(measured, min),
        "p50_mhz": whole(measured, statistics.median),
        "max_mhz": whole(measured, max),
    }


def sampled_run(command: list[str], out: Path) -> subprocess.CompletedProcess:
    """Runs a command with the CPU clock sampled once a second into a file beside <out>."""
    clock_samples = out.with_name(out.name + "-clock.csv")
    sampler = subprocess.Popen(["typeperf", CLOCK_COUNTER, "-si", "1", "-sc", str(RUN_SECONDS + 4), "-o", str(clock_samples)],
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        return subprocess.run(command, capture_output=True, text=True, errors="replace", env=environment(), timeout=RUN_SECONDS + 120)
    finally:
        # The sampler outlives a full run by a few seconds. A run that ended early must not sit
        # waiting for it: that wait once hid the failure message behind its own timeout.
        try:
            sampler.wait(timeout=10)
        except subprocess.TimeoutExpired:
            sampler.kill()
            sampler.wait()


def run(godot: Path, avatars: int, out: Path, msaa: int = 4) -> dict:
    """One run. Returns the setup line, the summary and the clock, and fails loudly if the run shows no motion."""
    csv_path = out.with_suffix(".csv")
    early, late = out.with_name(out.name + "-early.png"), out.with_name(out.name + "-late.png")
    clock_samples = out.with_name(out.name + "-clock.csv")

    # The project enables OpenXR; "--xr-mode off" keeps a desktop run from trying to start it.
    command = [
        str(godot), "--xr-mode", "off", "--path", str(PROJECT), "--resolution", "1920x1080", "--position", "100,100", "--quit-after", "90000", "++",
        f"--seconds={RUN_SECONDS}", f"--warmup-seconds={WARMUP_SECONDS}", f"--avatars={avatars}", f"--msaa={msaa}",
        f"--frames-out={csv_path}", f"--shot={early}@{EARLY_SHOT_FRAME}", f"--shot={late}",
    ]
    result = sampled_run(command, out)

    out.with_suffix(".log").write_text(result.stdout + result.stderr, encoding="utf-8")
    setup = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE setup:")), None)
    summary = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE summary ")), None)
    failed = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE failed:")), None)
    if result.returncode != 0 or setup is None or summary is None:
        raise SystemExit(f"Run {out.name} failed (exit {result.returncode}): {failed or result.stdout[-800:]}")

    measured = json.loads(summary[len("HEARTH_SPIKE summary "):])
    if measured.get("late_frames") is None or measured["measured_frames"] < 100:
        raise SystemExit(f"Run {out.name} measured too little: {summary[len('HEARTH_SPIKE summary '):][:300]}")
    measured["cpu_clock"] = clock_mhz(clock_samples)
    out.with_suffix(".json").write_text(json.dumps(measured, indent=2), encoding="utf-8")

    # Two shots from one run must differ when avatars are animated. When they matched, once, the
    # avatars turned out to be drawn as static meshes and every timing had been of the wrong scene.
    keep_shots(early, late, out.name, animated=avatars > 0)

    # Thirty seconds of frames is most of a megabyte of text; it compresses five times over.
    with open(csv_path, "rb") as src, gzip.open(csv_path.with_suffix(".csv.gz"), "wb", compresslevel=9) as dst:
        shutil.copyfileobj(src, dst)
    csv_path.unlink()
    return {"setup": setup, "summary": measured}


def halve(png_path: Path) -> None:
    """Keeps a shot at half size, so twelve of them weigh what one does. Needs Pillow; skips without it."""
    try:
        from PIL import Image
    except ImportError:
        return
    with Image.open(png_path) as shot:
        shot.resize((shot.width // 2, shot.height // 2), Image.LANCZOS).save(png_path, optimize=True)


def keep_shots(early: Path, late: Path, name: str, animated: bool) -> None:
    """Keeps a run's two shots at half size, and refuses the run when they match: an animated crowd cannot draw the same frame twice."""
    halve(early)
    halve(late)
    if animated and early.read_bytes() == late.read_bytes():
        raise SystemExit(f"Run {name} shows no motion: its two shots are identical. Not recording it.")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--godot", type=Path, default=DEFAULT_GODOT)
    parser.add_argument("--counts", type=int, nargs="+", default=list(COUNTS))
    parser.add_argument("--runs", type=int, default=3)
    parser.add_argument("--out", type=Path, default=PROJECT / "results" / f"{date.today().isoformat()}-desktop")
    parser.add_argument("--msaa", type=int, default=4, choices=(0, 2, 4, 8),
                        help="samples per pixel (default 4, the protocol's). Another value is a diagnostic: keep it in its own directory.")
    args = parser.parse_args()
    # Absolute, because Godot resolves the paths it is given against the project folder, not here.
    args.out = args.out.resolve()
    args.out.mkdir(parents=True, exist_ok=True)

    runs = []
    for avatars in args.counts:
        for index in range(1, args.runs + 1):
            name = f"avatars-{avatars:02d}-run-{index}"
            print(f"running {name} ({RUN_SECONDS}s) ...", flush=True)
            record = run(args.godot, avatars, args.out / name, args.msaa)
            runs.append((avatars, index, record["setup"], record["summary"]))
            interval, clock = record["summary"]["interval_ms"], record["summary"]["cpu_clock"]
            print(f"  interval p50 {interval['p50']:.2f} ms, p99 {interval['p99']:.2f} ms; cpu {clock['p50_mhz']} MHz (min {clock['min_mhz']})", flush=True)

    # The protocol reports the worst of a configuration's runs, because a frame rate is a promise about the tail.
    print("\n| Avatars | Runs | interval p50 | interval p99 | interval max | late frames | GPU p99 | CPU clock p50 | CPU clock min | build p50 | encode p50 | decode p50 | apply p50 | draw calls | primitives |")
    print("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|")
    medians = {}
    for avatars in args.counts:
        summaries = [s for a, _, _, s in runs if a == avatars]
        worst = lambda key: max(s["interval_ms"][key] for s in summaries)
        medians[avatars] = statistics.median(s["interval_ms"]["p50"] for s in summaries)
        phases = {key: statistics.median(s[key + "_ms"]["p50"] for s in summaries) for key in ("build", "encode", "decode", "apply")}
        clocks = [s["cpu_clock"] for s in summaries]
        print(f"| {avatars} | {len(summaries)} | {medians[avatars]:.2f} ms | {worst('p99'):.2f} ms | {worst('max'):.2f} ms | "
              f"{max(s['late_frames'] for s in summaries)} | {max(s['gpu_ms']['p99'] for s in summaries):.2f} ms | "
              f"{statistics.median(c['p50_mhz'] for c in clocks):.0f} MHz | {min(c['min_mhz'] for c in clocks)} MHz | "
              f"{phases['build']:.3f} ms | {phases['encode']:.3f} ms | {phases['decode']:.3f} ms | {phases['apply']:.3f} ms | "
              f"{max(s['draw_calls'] for s in summaries)} | {max(s['primitives'] for s in summaries):,} |")

    if 0 in medians and 50 in medians:
        print(f"\nPer avatar, 0 to 50: {(medians[50] - medians[0]) / 50 * 1000:.0f} µs of frame interval (desktop, mono, one view's draw calls).")
        if 20 in medians:
            print(f"Per avatar, 0 to 20: {(medians[20] - medians[0]) / 20 * 1000:.0f} µs.")

    (args.out / "runs.json").write_text(json.dumps([
        {"avatars": a, "run": i, "setup": setup, "summary": s} for a, i, setup, s in runs
    ], indent=2), encoding="utf-8")
    try:
        where = args.out.relative_to(REPO)
    except ValueError:
        where = args.out
    print(f"\nEvidence kept in {where}")


if __name__ == "__main__":
    main()
