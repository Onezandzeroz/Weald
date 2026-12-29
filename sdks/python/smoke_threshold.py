"""End-to-end smoke test: starts a headless host, joins it as an agent, and checks the Threshold
protocol does what its specification says. Standard library only. Exit code 0 is success.

    py -3.10 sdks/python/smoke_threshold.py

The host binary is built if it is not there. Set HEARTH_BIN to point at a specific hearth.exe.
"""

from __future__ import annotations

import os
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "sdks" / "python"))

from hearth_threshold import Client, Event, ThresholdError, UntrustedText  # noqa: E402

PORT = int(os.environ.get("HEARTH_SMOKE_PORT", "42410"))
FIXTURE = ROOT / "corpus" / "worlds" / "first-light"
TOKEN_TTL_TICKS = 60 * 60 * 10  # ten minutes of world time; the test stops the host long before


def log(message: str) -> None:
    print(message, flush=True)


def build() -> Path:
    binary = ROOT / "host" / "Hearth.Host" / "bin" / "Debug" / "net10.0" / "hearth.exe"
    if binary.exists() and not os.environ.get("HEARTH_REBUILD"):
        return binary
    log("building hearth ...")
    env = dict(os.environ)
    home = Path.home() / ".dotnet"
    if (home / "dotnet.exe").exists():
        env["DOTNET_ROOT"] = str(home)
        env["PATH"] = str(home) + os.pathsep + env.get("PATH", "")
    subprocess.run(["dotnet", "build", "host/Hearth.Host", "-c", "Debug"], cwd=ROOT, env=env, check=True)
    return binary


def start_host(binary: Path, port: int, agents: list[str]) -> tuple[subprocess.Popen, dict[str, str]]:
    env = dict(os.environ)
    home = Path.home() / ".dotnet"
    if (home / "dotnet.exe").exists():
        env["DOTNET_ROOT"] = str(home)
    process = subprocess.Popen(
        [str(binary), "host", "run", str(FIXTURE), "--listen", f"127.0.0.1:{port}", "--ticks", str(TOKEN_TTL_TICKS), "--agent", agents[0]],
        cwd=ROOT, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
    )
    tokens: dict[str, str] = {}
    deadline = time.monotonic() + 20
    while time.monotonic() < deadline:
        line = process.stdout.readline() if process.stdout else ""
        if not line:
            if process.poll() is not None:
                raise RuntimeError("host exited early")
            time.sleep(0.02)
            continue
        line = line.strip()
        log(f"  host> {line}")
        if line.startswith("token"):
            _, name, token = line.split()
            tokens[name] = token
        if line.startswith("ticks"):
            break
        if tokens:
            break
    return process, tokens


def stop(process: subprocess.Popen) -> None:
    if process.poll() is None:
        process.terminate()
    try:
        process.wait(timeout=10)
    except subprocess.TimeoutExpired:
        process.kill()


def check(condition: bool, what: str) -> None:
    if not condition:
        raise AssertionError(what)
    log(f"ok   {what}")


def journey(port: int, tokens: dict[str, str]) -> None:
    """One agent's complete first session, in the order the specification describes it."""
    log("\n== an agent joins a headless world ==")
    client = Client("127.0.0.1", port)
    try:
        # 1. hello
        hello = client.hello("scout")
        check(hello["protocol"] == "0", "hello answers with protocol 0")
        check(hello["manifest"]["name"] == "First Light" and hello["manifest"]["entities"] == 5, "hello carries the session manifest")

        # 2. nothing works before authenticate
        try:
            client.tools()
            raise AssertionError("tools/list worked before authenticate")
        except ThresholdError as error:
            check(error.code == "AuthenticationFailed", "before authenticate, every method is AuthenticationFailed")

        # 3. a bad token is refused
        try:
            client.authenticate("00" * 32)
            raise AssertionError("a made-up token was accepted")
        except ThresholdError as error:
            check(error.code == "AuthenticationFailed", "a bad token is AuthenticationFailed")

        # 4. authenticate
        me = client.authenticate(tokens["scout"])
        check(me["kind"] == "agent" and me["tier"] == "provisional", "the agent is admitted at tier provisional")
        check("perceive.scene" in client.scopes and "create.draft" in client.scopes, "scopes include perceive.scene and create.draft")
        check("create.promote" not in client.scopes, "a provisional agent does not hold create.promote")

        # 5. subscribe before anything happens
        subscribed = client.subscribe(["world.delta", "chat.message"])
        check(subscribed == ["world.delta", "chat.message"], "subscribe lists the event names it took")

        # 6. tools
        tools = {t["name"]: t for t in client.tools()}
        check(set(tools) == {"scene.describe", "entities.get", "residents.nearby", "chat.send", "entity.set", "session.info", "self.scopes"}, "tools/list names the seven Phase 0 tools")
        check(all(t["allowed"] for t in tools.values()), "every Phase 0 tool is allowed for this agent")
        check(all("inputSchema" in t for t in tools.values()), "every tool carries an input schema")

        # 7. read the scene
        scene = client.call_tool("scene.describe")
        names = [e["name"].text for e in scene["entities"]]
        check(names == ["First Light", "Room", "Floor", "Table", "Lamp"], "scene.describe lists the five entities in tree order")
        check(isinstance(scene["entities"][0]["name"], UntrustedText), "entity names arrive marked untrusted")
        lamp = next(e for e in scene["entities"] if e["name"].text == "Lamp")
        check(lamp["components"] == ["core.mesh", "core.light"], "Lamp has a mesh and a light")

        # 8. entities.get
        got = client.call_tool("entities.get", {"ids": [lamp["id"]]})
        check(len(got["entities"]) == 1 and got["entities"][0]["components"][1]["schema"] == "core.light", "entities.get reads the Lamp with its components")
        try:
            client.call_tool("entities.get", {"ids": ["0" * 32]})
            raise AssertionError("an unknown entity was returned")
        except ThresholdError as error:
            check(error.code == "NotFound", "an unknown entity is NotFound")

        # 9. a draft write, which stays out of the shared world
        before = client.session_info()["hash"]
        written = client.call_tool("entity.set", {"entity": lamp["id"], "field": "position", "value": [1, 2, 3]})
        check(written["sequence"] > 0 and written["draft"], "entity.set writes to the agent's draft and returns a sequence")
        check(client.session_info()["hash"] == before, "a draft write does not change the shared hash")

        # 10. chat, and the chronicle names the agent
        sent = client.call_tool("chat.send", {"text": "hello from the smoke test"})
        check(sent["channel"] == "session" and sent["sequence"] > written["sequence"], "chat.send lands in the session channel after the draft write")
        info = client.session_info()
        check(any(r["name"] == "scout" for r in info["residents"]), "session.info lists the agent as a resident")
        check(info["chronicle"] >= sent["sequence"], "the chronicle has grown to hold the chat line")

        # 11. validation and untrusted text
        try:
            client.call_tool("chat.send", {})
            raise AssertionError("chat.send without text worked")
        except ThresholdError as error:
            check(error.code == "ValidationFailed" and error.path == "arguments/text", "a missing argument is ValidationFailed with its path")
        try:
            client.call_tool("entity.set", {"entity": lamp["id"], "field": "position", "value": "not a vector"})
            raise AssertionError("a string was accepted as a vector")
        except ThresholdError as error:
            check(error.code in ("ValidationFailed", "FormatError"), "a value of the wrong shape is a typed error")

        # 12. events: replay from the start, then live
        time.sleep(0.25)
        replay = client.resume(0)
        kinds = [e.data["kind"] for e in replay]
        check("SetField" in kinds and "Notice" in kinds, f"events.since replays the draft write and the chat ({len(replay)} events)")
        check(any(e.name == "chat.message" and e.data["text"] == "hello from the smoke test" for e in replay), "the chat line arrives as a chat.message event with its text")
        check(all(replay[i].sequence < replay[i + 1].sequence for i in range(len(replay) - 1)), "events come back in sequence order")
        notes = [e.data["note"] for e in replay if e.data.get("note")]
        check(all(isinstance(n, UntrustedText) for n in notes), "notes in events are marked untrusted")
        check(all(e.data["actor"] == client.resident_id for e in replay), "every event names the agent as actor")

        # 13. budget header
        check(client.budget is not None and client.budget.tool_calls_this_minute == 7, "the budget header counts every tool call, granted or refused (7 so far)")
        check(client.self_budget()["toolCallsPerMinute"] == 60, "the per-minute limit is 60")

        # 14. scopes, with the withheld list
        scopes = client.self_scopes()
        check(scopes["scopes"] == client.scopes, "self.scopes agrees with authenticate")

        # 15. a second agent sees the same world and reads the chat
        log("\n== a second agent joins and reads what the first said ==")
        other = Client("127.0.0.1", port)
        try:
            other.hello("observer")
            other.authenticate(tokens["scout"])
            check(other.resident_id == client.resident_id, "the same token names the same resident")
            other.subscribe(["chat.message"])
            client.call_tool("chat.send", {"text": "anyone here?"})
            time.sleep(0.25)
            live = other.drain(0.5)
            check(any(e.name == "chat.message" and e.data["text"] == "anyone here?" for e in live), "the second connection receives the chat as a live chat.message event")
        finally:
            other.close()
    finally:
        client.close()


def main() -> int:
    binary = build()
    port = PORT
    log(f"starting host on 127.0.0.1:{port} with one agent")
    host = None
    try:
        host, tokens = start_host(binary, port, ["scout"])
        check("scout" in tokens, "the host mints a token for the agent")
        journey(port, tokens)
        log("\nPASS  Threshold v0 end to end")
        return 0
    finally:
        if host is not None:
            stop(host)


if __name__ == "__main__":
    try:
        code = main()
    except Exception as exception:  # noqa: BLE001
        log(f"FAIL {exception!r}")
        code = 1
    sys.exit(code)
