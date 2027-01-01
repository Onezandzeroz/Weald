"""A 30-second check before a timing run: is the processor at its clock or capped?

Runs the spike windowed at 50 avatars for a short warm-up and a short window, sampling the CPU
clock once a second as run_protocol.py does, and prints the clock over the window with the frame
interval and the battery's state. A capped processor reads near 800 MHz; the gate's runs read 2,600.

    py -3.10 <this>.py [--avatars 50] [--seconds 12]
"""
import argparse
import csv
import statistics
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = Path(r"C:\Users\Jesst\AIALL\RND\NeosVR\FightDeck")
sys.path.insert(0, str(REPO / "renderer" / "spike-godot"))
import run_protocol as protocol  # noqa: E402  (for the Godot path, the counter and the nominal clock)

WARMUP = 6


def battery():
    command = ["powershell", "-NoProfile", "-Command",
               "(Get-CimInstance -Namespace root\\wmi -ClassName BatteryStatus | Select-Object PowerOnline, Charging, ChargeRate | Format-List | Out-String).Trim(); "
               "(Get-CimInstance Win32_Battery | Select-Object EstimatedChargeRemaining | Format-List | Out-String).Trim()"]
    return subprocess.run(command, capture_output=True, text=True).stdout.replace("\r", "").replace("\n", "; ")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--avatars", type=int, default=50)
    parser.add_argument("--seconds", type=int, default=12)
    args = parser.parse_args()

    frames = HERE / f"clock-check-{int(time.time())}.csv"
    samples = frames.with_suffix(".clock.csv")
    total = WARMUP + args.seconds
    command = [
        str(protocol.DEFAULT_GODOT), "--xr-mode", "off", "--path", str(protocol.PROJECT), "--resolution", "1920x1080",
        "--position", "100,100", "--quit-after", "90000", "++",
        f"--seconds={total}", f"--warmup-seconds={WARMUP}", f"--avatars={args.avatars}", "--msaa=4",
        f"--frames-out={frames}",
    ]
    sampler = subprocess.Popen(["typeperf", protocol.CLOCK_COUNTER, "-si", "1", "-sc", str(total + 4), "-o", str(samples)],
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        result = subprocess.run(command, capture_output=True, text=True, errors="replace", timeout=total + 90)
    finally:
        try:
            sampler.wait(timeout=15)
        except subprocess.TimeoutExpired:
            sampler.kill()

    with open(samples, newline="") as handle:
        rows = list(csv.reader(handle))[1:]
    mhz = [max(float(v) for v in row[1:] if v.strip()) * protocol.nominal_mhz() / 100 for row in rows if any(v.strip() for v in row[1:])]
    window = mhz[WARMUP + 1:]
    summary = next((line for line in result.stdout.splitlines() if line.startswith("HEARTH_SPIKE summary ")), result.stdout[-300:])
    print(f"battery: {battery()}")
    print(f"clock over the window: p50 {statistics.median(window):.0f} MHz, min {min(window):.0f}, max {max(window):.0f}  (warm-up min {min(mhz[1:WARMUP + 1]):.0f} MHz; nominal {protocol.nominal_mhz()} MHz)")
    print(summary[:400])
    frames.unlink(missing_ok=True)
    samples.unlink(missing_ok=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
