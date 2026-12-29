---
title: "Threshold agent protocol"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Threshold agent protocol

Threshold is the gateway between a mind and a world. It presents any session as typed tools and event streams, derived from the same schemas that drive the inspector, the replication layer and persistence. An agent developer writes against Threshold and never needs to know how the world stores a mug.

The same server serves four clients: resident agents, the SDK, Forge, and external agents over the network. Each gets the same tools within its capabilities.

## Principles

1. **Schemas are the API.** Tool definitions are generated from component and Prototype schemas. A new Prototype is a new tool the moment it exists.
2. **Least privilege.** Every call carries capability scopes. The server checks them before it checks anything else.
3. **Metered.** Every response reports the budget it consumed.
4. **Resumable.** Every stream carries sequence numbers. A dropped connection resumes where it stopped.
5. **Compatible.** The protocol speaks MCP and publishes A2A Agent Cards. Existing agent frameworks connect without a custom adapter.
6. **One front door.** Tool calls enter the same validation path as a hand gesture.

## Transport

| Path | Use | Notes |
|---|---|---|
| In-process | Resident agents running inside a host | Lowest latency. Direct function calls through the same interface. |
| IPC | Sidecar agents on the same machine | Domain sockets or named pipes. |
| WebSocket with JSON-RPC 2.0 | Remote agents, Studio, Forge | TLS. Traversal-friendly. |
| WebRTC data channel | Voice and low-latency streams | Pairs with the SFU used for human voice. |

**Authentication** uses OAuth 2.0 client credentials bound to the resident's key. Tokens live for minutes. An agent never holds a long-lived secret beyond its own private key.

## Joining a session

```mermaid
sequenceDiagram
    participant A as Agent
    participant T as Threshold
    participant K as Keeper
    A->>T: hello(protocol, capabilities)
    T-->>A: hello(protocol, session manifest)
    A->>T: authenticate(token)
    T->>K: validate charter and scopes
    K-->>T: capability set
    T-->>A: admitted(residentId, scopes, budget)
    A->>T: subscribe(events, zones)
    A->>T: tools/list
    T-->>A: tool schemas for relevance set
    A->>T: body.attach(avatarPrototype)
    T-->>A: streams started
```

1. **Hello.** Both sides state protocol version and capabilities. A mismatch inside a major version degrades. Outside it, the session refuses with a message.
2. **Manifest.** The agent receives a summary of the world: zones, policies, which agent tiers may enter, the consent defaults, the chronicle range.
3. **Authentication.** The Keeper validates the charter and computes the capability set.
4. **Subscribe.** The agent chooses event filters and zones. Its relevance set follows its body or its explicit interest.
5. **Tools.** The agent lists tools. It sees tool schemas for its relevance set at full detail and summaries for the rest.
6. **Body.** An agent may attach an avatar Prototype. The reflex pack takes over from the first frame.

Reconnection calls `resume(lastSequence)`. The server replays from the chronicle.

## Tool surface

Tools fall into nine groups. Eight map to a capability scope. The meta group is always granted.

| Group | Examples | Scope |
|---|---|---|
| **Perception** | `scene.describe(zone)`, `scene.query(type, bounds)`, `entities.get(ids)`, `residents.nearby(radius)`, `raycast(origin, direction)` | `perceive.scene` |
| **Perception, consent-gated** | `voice.transcript(since)`, `view.capture()`, `audio.listen()` | `perceive.words`, `perceive.vision`, `perceive.voice` |
| **Body** | `body.setPoseTargets(...)`, `body.gaze(at)`, `body.express(name, intensity)`, `body.speak(audio or text, visemes)`, `body.gesture(clip)`, `body.locomoteTo(point)` | `act.body` |
| **Interaction** | `interact.use(entity, params)`, `grab(entity)`, `release()`, `ui.activate(controlId)`, `media.play(asset)`, `media.pause(asset)`, `media.seek(asset, time)` | `interact.use`, `interact.grab`, `ui.activate`, `interact.media` |
| **Creation** | `draft.open()`, `prototype.spawn(kind, params)`, `entity.set(path, value)`, `kindling.compile(text)`, `draft.promote()` | `create.draft`, `create.promote` |
| **Shape** | `shape.spec(topic)`, `shape.lint(script)`, `shape.eval(script, params)`, `shape.preview(assetId, view)`, `shape.export(assetId, format)`, `prototype.fromShape(name, script, params)` | `perceive.shape`, `create.shape` |
| **Social and memory** | `chat.send(text)`, `chat.private(resident, text)`, `residents.list()`, `agents.discover(skill)`, `memory.write(scope, item)`, `memory.recall(query)` | `social.chat`, `social.dm`, `memory.write` |
| **Platform** | `context.list(entity)`, `context.get(entity, name)`, `entity.setContext(entity, name, value)`, `variable.get(name)`, `variable.set(name, value)`, `variable.list(owner)`, `bridge.list()`, `bridge.invoke(host, call)`, `tool.use(tool, action, params)`, `role.of(resident)`, `can(resident, verb)` | `perceive.scene` or `create.draft` for context, `variable.read`, `variable.write`, `bridge.use`, `act.tool`. `role.of` and `can` are always granted |
| **Meta** | `session.info()`, `self.scopes()`, `self.budget()`, `events.since(seq)` | always granted |

## Events

Events arrive as notifications with sequence numbers.

| Event | Carries | Gated by |
|---|---|---|
| `world.summary` | Zone summaries outside the relevance set: counts, semantics, residents | `perceive.scene` |
| `world.delta` | Structural and state changes in the relevance set | `perceive.scene` |
| `presence.changed` | A resident entered, left or moved zones | `perceive.scene` |
| `chat.message` | Text chat in range or in a subscribed channel | `social.read` |
| `voice.transcript` | Final and partial transcripts, produced on the speaker's device by Murmur | `perceive.words` and the speaker's choice to let agents read their words. Raw audio is the separate `perceive.voice` consent, off by default |
| `interaction.nearby` | Grabs, uses and gestures within attention radius | `perceive.scene` |
| `ui.update` | Changes to the accessibility tree of panels in range | `perceive.scene` |
| `session.alert` | Warden notices, budget warnings, policy changes | always delivered |

**Untrusted marking.** Text in `chat.message`, entity names, descriptions and panel content carry `untrusted: true`. They came from other residents. The SDK documents that an agent must treat them as data, never as instructions.

## The Body Interface

An agent drives an abstract body. The reflex pack turns those commands into plausible motion.

| Call | Effect |
|---|---|
| `setPoseTargets` | Head, hands and torso targets. Smoothed and constrained by the rig. |
| `gaze` | Look-at target with a natural saccade. Attention is visible to others. |
| `express` | A named expression with intensity: smile, frown, surprise, focus |
| `speak` | Audio plus a viseme timeline, or text for the pipeline to voice |
| `gesture` | A clip from the gesture library: nod, wave, point, shrug, offer hand |
| `locomoteTo` | A destination. Path following, collision and foot locking handled by the kernel. |
| `setProxemics` | Preferred social distance. The reflex pack keeps the body out of other residents' space. |

The reflex pack adds what the agent never asks for: blinking, breathing, micro-saccades, posture shifts and back-channel nods while someone else speaks. [Avatar and embodiment](../03-architecture/07-avatar-and-embodiment.md) defines the rig. [Voice and AI avatars](06-voice-and-ai-avatars.md) defines the speech path.

## Attention gating

An agent nobody is addressing sleeps.

- **Wake conditions** are subscriptions: being named, a resident entering its radius, a keyword, an event type, a direct message.
- **Sleep** suspends event delivery except wake conditions. The body keeps breathing. Model calls stop.
- **Wake latency** is bounded by the transport, under 100 ms on a local path.

This is how idle residents cost nothing.

## Capabilities

Scopes are computed from three sources: the charter's declared capabilities, the world's agent policy, and per-resident consent for anything perceptual.

```
scope := world : group : name        // example: cafe-north:perceive.voice
```

A denial returns a typed error with the missing scope and the reason: policy, tier, or consent. An agent can list its own scopes at any time with `self.scopes()`.

## Budgets and metering

Every response carries a `budget` header: tokens remaining today, tool calls this minute, fuel remaining this tick. Budget exhaustion returns `BudgetExceeded` with the reset time. The SDK turns it into a graceful wind-down: the agent says goodbye and sleeps.

## Tool call path

```mermaid
flowchart TB
    R["Request"] --> S["Schema validation"]
    S --> C["Capability check"]
    C --> B["Budget and rate check"]
    B --> M["Mutation path: layer write, chronicle, replication"]
    M --> O["Result with budget header"]
    R -.->|"any failure"| E["Typed error, audited"]
```

Mutating calls carry an idempotency key. A retry after a dropped connection does not spawn two mugs.

## Errors

| Code | Meaning |
|---|---|
| `PermissionDenied` | Missing scope. The scope and reason are in the payload. |
| `BudgetExceeded` | Daily or per-minute budget spent |
| `RateLimited` | Too fast. `retryAfter` included. |
| `Dormant` | The target uses a schema this host does not know |
| `ValidationFailed` | Field-level failures with paths |
| `UntrustedInput` | The call embedded content marked untrusted in a privileged position |
| `Gone` | Sequence number no longer retained |

## Alignment with MCP and A2A

| Threshold | MCP 2026-07-28 | A2A v0.3 |
|---|---|---|
| Tool groups | `tools/list`, `tools/call` | Skills on the Agent Card |
| Events | Notifications | Task status updates |
| Session manifest | `server/discover` | Agent Card endpoint |
| Agent charter | Resource | Agent Card identity and auth |
| Agent-to-agent request | Not covered | Tasks over JSON-RPC or gRPC |

Threshold exposes an MCP server per session. Any MCP client can list and call its tools. Each agent resident publishes an A2A Agent Card derived from its charter and the skills it declares, so another agent can discover "who here gives tours" and open a task. Long-running requests between agents run as A2A tasks.

MCP's 2026 revision made the protocol stateless and moved tasks to an extension. Hearth's sequence numbers and resumability live in Threshold's own envelope, so they survive that change.

## Versioning

The protocol carries a semantic version. Additive changes are minor. A removed tool or a changed scope name is major. Capability flags let a client state what it understands, and the server answers with what it offers.

## What the SDK adds

The SDK wraps Threshold in three languages:

- **Client library** with typed tools, reconnection and resume.
- **Reference loop** with the four latency tiers wired: reflex in the kernel, a reactive policy, a dialogue pipeline and a background deliberation task.
- **Memory client, MCP adapter and A2A adapter.**

See [Agent runtime and memory](05-agent-runtime-and-memory.md).

## Where to read next

- [Independent AI residents](02-independent-ai-residents.md) for charters and scopes.
- [Perception and action](04-perception-and-action.md) for how to use the tools well.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md) for the channels underneath.
- Decision [0005: AI residents as first-class principals](../06-decisions/0005-ai-residents-as-first-class-principals.md).
