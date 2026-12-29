"""MCP eval timing with a cache-busting parameter per run, so each call is a real evaluation."""
import json, statistics, subprocess, sys, time

MCP = sys.argv[1]; RUNS = int(sys.argv[2]) if len(sys.argv) > 2 else 20
def script(i):
    r = 0.040 + i * 0.0001
    return f"body = cyl(r={r}, h=0.095, segs=48) | shell(t=0.004, open_top=true)\nhandle = torus(R=0.028, r=0.006, segs=32) | rot(90, 0, 0) | move(0.046, 0, 0.0475) | intersect(box(0.02, 0.02, 0.06, at=(0.046, 0, 0.0475)))\nmug = body | add(handle)\n"

p = subprocess.Popen([MCP], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf-8")
_id = 0
def rpc(method, params=None):
    global _id; _id += 1
    p.stdin.write(json.dumps({"jsonrpc": "2.0", "id": _id, "method": method, "params": params or {}}) + "\n"); p.stdin.flush()
    while True:
        line = p.stdout.readline()
        if not line: raise SystemExit("mcp closed")
        msg = json.loads(line)
        if msg.get("id") == _id: return msg

rpc("initialize", {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "hearth-spike", "version": "0"}})
p.stdin.write(json.dumps({"jsonrpc": "2.0", "method": "notifications/initialized"}) + "\n"); p.stdin.flush()
for i in range(3): rpc("tools/call", {"name": "eval", "arguments": {"code": script(1000 + i)}})
times, reported = [], []
for i in range(RUNS):
    t0 = time.perf_counter()
    r = rpc("tools/call", {"name": "eval", "arguments": {"code": script(i)}})
    times.append((time.perf_counter() - t0) * 1000)
    text = r["result"]["content"][0]["text"]
    reported.append(float(text.split("[")[1].split("ms")[0]))
print(f"eval via MCP, unique script each call   median {statistics.median(times):6.2f} ms   p95 {sorted(times)[int(RUNS*0.95)]:6.2f} ms   ({RUNS} runs, one process)")
print(f"  of which sculta reports its own eval   median {statistics.median(reported):6.2f} ms")
print(f"  last result: {text[:120].replace(chr(10), ' ')}")
p.stdin.close(); p.wait(timeout=10)
