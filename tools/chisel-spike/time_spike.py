"""Chisel spike: drive sculta.exe from a worker process and time it. Two numbers matter.
  in-process  : what sculta reports for its own evaluation (elapsed_ms in its JSON)
  end-to-end  : what an agent's tool call would cost, including process start, from this worker
"""
import json, os, statistics, subprocess, sys, time, platform

SCULTA = sys.argv[1]
SCRIPT = sys.argv[2]
RUNS = int(sys.argv[3]) if len(sys.argv) > 3 else 50

def one():
    t0 = time.perf_counter()
    out = subprocess.run([SCULTA, "eval", "--json", "--no-fs", "--strict", SCRIPT], capture_output=True, text=True)
    t1 = time.perf_counter()
    d = json.loads(out.stdout)
    return (t1 - t0) * 1000.0, d.get("elapsed_ms"), d

# warm-up
for _ in range(3): one()

e2e, inproc = [], []
for _ in range(RUNS):
    a, b, d = one()
    e2e.append(a); inproc.append(b)

print(f"machine      {platform.processor() or platform.machine()}, {platform.system()} {platform.release()}")
print(f"sculta       {subprocess.run([SCULTA, 'version'], capture_output=True, text=True).stdout.strip()}")
print(f"script       {os.path.basename(SCRIPT)}  ({sum(len(l) for l in open(SCRIPT))} bytes)")
print(f"runs         {RUNS} after 3 warm-up")
print(f"in-process   median {statistics.median(inproc):7.2f} ms   p95 {sorted(inproc)[int(RUNS*0.95)]:7.2f} ms   (sculta's own elapsed_ms)")
print(f"end-to-end   median {statistics.median(e2e):7.2f} ms   p95 {sorted(e2e)[int(RUNS*0.95)]:7.2f} ms   (worker spawn + eval + parse)")
print(f"result       ok={d.get('ok')} watertight={d['parts']['mug']['watertight']} non_manifold_edges={d['parts']['mug']['non_manifold_edges']} faces={d['parts']['mug']['faces']}")
