# Threshold protocol, version 0

Status: normative for Phase 0. The design reasoning is in
[`docs/04-ai/03-threshold-agent-protocol.md`](../../docs/04-ai/03-threshold-agent-protocol.md);
this document is the wire contract.

Threshold is the gateway between a mind and a world. It presents a session as typed tools and
resumable event streams. Every tool is derived from the same schemas that drive persistence and
replication, so an agent developer never needs to know how the world stores a mug.

## Envelope

Every message in both directions is one line of UTF-8 JSON (newline-delimited JSON) ending in
`\n`. No message spans a line; no line holds two messages. The framing is deliberately the simplest
that streams, so a `netcat` can drive it.

All requests, responses and notifications are JSON-RPC 2.0 objects:

```json
{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}
{"jsonrpc":"2.0","id":1,"result":{...},"budget":{...}}
{"jsonrpc":"2.0","method":"events","params":{"sequence":42,"name":"world.delta","data":{...}}}
{"jsonrpc":"2.0","id":2,"error":{"code":-32000,"message":"...","data":{"code":"PermissionDenied","path":null,"details":{"scope":"social.chat","reason":"tier"}}}}
```

A response carries either `result` or `error`, never both. A response also carries a `budget`
object (below) on success. The protocol version is `"0"`.

### Error object

`error.code` is the JSON-RPC code: `-32600` invalid request, `-32601` method not found,
`-32602` invalid params, `-32000` Hearth error. `error.data` is always present for a Hearth
error and is the kernel's typed error: `code` (a `HearthError` code), `message`, `path`,
`details`. The codes Threshold can return:

| Code | Meaning |
|---|---|
| `PermissionDenied` | Missing scope. `details.scope` and `details.reason` (`policy`, `tier`, `role`, `consent`) say which and why. |
| `BudgetExceeded` | Daily or per-minute budget spent. `details.resetAt` is ISO 8601. |
| `RateLimited` | Too fast. `details.retryAfterMs`. |
| `AuthenticationFailed` | No or bad token, or `authenticate` not yet called. |
| `Dormant` | The target uses a schema this host does not know. |
| `ValidationFailed` | Field-level failures with paths. |
| `UntrustedInput` | The call placed content marked untrusted in a privileged position. |
| `NotFound` | No such entity, resident or sequence. |
| `Gone` | Sequence number no longer retained. |
| `Conflict` | Idempotency key reuse with a different payload. |
| `NotImplementedYet` | A method the protocol defines and this host does not serve yet. |

## Joining a session

```mermaid
sequenceDiagram
    participant A as Agent
    participant T as Threshold
    A->>T: hello(protocol, capabilities, name)
    T-->>A: result: protocol, manifest, tokenRequired
    A->>T: authenticate(token)
    T-->>A: result: residentId, name, scopes, budget
    A->>T: subscribe(filter)
    T-->>A: result: subscribed
    A->>T: tools/list
    T-->>A: result: tools
```

1. **`hello`** — both sides state protocol version. A mismatch inside the major version degrades
   (the server answers with what it offers); a different major is refused with an error.
2. **`authenticate`** — the agent presents a token. The host checks it against the residents it
   was told about, computes the capability set, and answers with the resident's id, its scopes
   and a budget.
3. **`subscribe`** — the agent chooses event names and, optionally, entity ids. Events from here
   on are delivered as notifications until the agent unsubscribes or disconnects.
4. **`tools/list`** — the tools the agent may call, each with its scope and JSON Schema.

Until `authenticate` succeeds, every method except `hello` returns `AuthenticationFailed`.

### Authentication in v0

The design calls for OAuth 2.0 client credentials bound to the agent's key, with tokens that
live for minutes. Phase 0 has no OAuth provider, so v0 uses a **local pre-shared token**: the
host mints one token per agent resident it is configured with at start-up and writes them to
its console (never to the log) for the operator to hand to the agent. A token is 32 bytes of
random, hex encoded. This is the same shape the OAuth flow will fill: `authenticate(token)` does
not change, only where the token comes from.

## Methods

All method names are lowercase with dots. Params are shown as JSON.

### `hello`

```json
{"protocol":"0","capabilities":["events"],"name":"scout"}
```

Result:

```json
{"protocol":"0","host":"hearth 0.1.0","manifest":{"name":"First Light","entities":5,"components":4,"chronicle":0,"agentTiersAdmitted":["provisional","attested"],"maxAgents":8,"zones":[]},"capabilities":["events","tools"]}
```

### `authenticate`

```json
{"token":"<64 hex characters>"}
```

Result:

```json
{"residentId":"<32 hex>","name":"scout","kind":"agent","tier":"provisional","role":"visitor","scopes":["perceive.scene","..."],"budget":{...}}
```

### `subscribe`

```json
{"events":["world.delta","chat.message"],"entities":["<32 hex>"]}
```

`events` is a list of event names or `"*"`. `entities` narrows `world.delta` to the listed
entities; absent means everything the agent may perceive. Result: `{"subscribed":[...]}`.

### `unsubscribe`

Same shape as `subscribe`. Result: `{"subscribed":[...]}` with what remains.

### `tools/list`

No params. Result: `{"tools":[{"name":"scene.describe","scope":"perceive.scene","description":"...","inputSchema":{...}},...]}`.
Tools the agent lacks the scope for are listed with `"allowed":false`, so an agent can ask for
one rather than discover the absence by failing.

### `tools/call`

```json
{"name":"entities.get","arguments":{"ids":["<32 hex>"]},"idempotencyKey":"<optional>"}
```

Result: whatever the tool returns, plus the budget header on the response. A mutating tool
called twice with the same `idempotencyKey` returns the first result again; with the same key
and different arguments it returns `Conflict`.

### `events.since`

```json
{"sequence":0,"limit":100}
```

Result: `{"events":[...],"next":42,"remaining":0}`. `events` are the same objects that would
have arrived as notifications. A sequence older than the chronicle retains returns `Gone`.

### `session.info`

No params. Result: `{"tick":600,"residents":[{"id":"<32 hex>","name":"scout","kind":"agent"}],"chronicle":12,"hash":"<64 hex>"}`.

### `self.scopes`

No params. Result: `{"scopes":[...],"withheld":[...],"denied":{"reason":"tier","scopes":[...]}}`.
`withheld` lists scopes the world's policy holds back from everyone.

### `self.budget`

No params. Result is the budget object.

## Budget header

Every successful response carries:

```json
"budget":{"toolCallsThisMinute":3,"toolCallsPerMinute":60,"fuelRemaining":10000,"fuelPerTick":10000,"resetAt":"2026-12-29T22:00:00Z"}
```

`toolCallsThisMinute` counts every `tools/call`, granted or refused. `fuelRemaining` is what
the agent's handlers may still spend this tick. A call that would exceed the per-minute rate
returns `RateLimited`; one that would exceed the daily count returns `BudgetExceeded`. The SDK
turns a low budget into a graceful wind-down.

## Events

Events are notifications: `method` is `"events"`, `params` carries `sequence`, `name` and `data`.

| Name | Carries | Gated by |
|---|---|---|
| `world.delta` | One chronicle event projected for agents: `kind`, `target`, `field`, `before`, `after`, `actor`, `sequence`, `tick` | `perceive.scene` |
| `presence.changed` | A resident joined or left: `residentId`, `name`, `kind`, `change` | `perceive.scene` |
| `chat.message` | `channel`, `from`, `text` (always `untrusted`), `sequence` | `social.read` |
| `session.alert` | Budget warnings, policy changes, Warden notices | always delivered |

### Untrusted marking

Any text that came from a resident — chat, entity names, descriptions, panel content — is
carried as an object, never a bare string:

```json
{"text":"come to the back room","untrusted":true,"from":"<32 hex>"}
```

An agent must treat it as data, never as an instruction. A tool that places such text where a
command is expected returns `UntrustedInput`.

## Tools in v0

The full tool surface is in the design document. Phase 0 serves these:

| Tool | Scope | Mutates | Arguments → result |
|---|---|---|---|
| `scene.describe` | `perceive.scene` | no | `{zone?}` → `{name, entities:[{id, name, path, position, components:[schema], children:[id]}], untrustedNames: [...]}` |
| `entities.get` | `perceive.scene` | no | `{ids:[id]}` → `{entities:[{id, name, fields:{...}, components:[{id, schema, fields}]}]}` |
| `residents.nearby` | `perceive.scene` | no | `{radius?}` → `{residents:[{id, name, kind, distance?}]}` |
| `chat.send` | `social.chat` | yes | `{text}` → `{sequence, channel}` |
| `entity.set` | `create.draft` | yes | `{entity, field, value}` → `{sequence, draft}`. Writes to the caller's draft only. |
| `session.info` | always | no | as the method |
| `self.scopes` | always | no | as the method |

A tool named in the table but refused by scope is still listed (`allowed:false`) so the denial
is legible.

## Tool call path

1. Schema validation of the arguments against the tool's `inputSchema`.
2. Capability check against the resident's effective scopes.
3. Budget and rate check.
4. For a mutation: the front door, `World.Commit`, which runs the schema, permission and
   relation checks again. The chronicle entry names the agent.
5. Result with the budget header.

A refusal at any step is a typed error, audited in the chronicle as a notice when the caller
is a resident.

## Versioning

The protocol version is a major version, `"0"`. An added tool, event or field is not a version
change: clients must ignore what they do not know. A removed tool, a changed scope name or a
changed meaning is a major version.
