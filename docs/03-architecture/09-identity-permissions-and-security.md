---
title: "Identity, permissions and security"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Identity, permissions and security

This document says who may do what in Hearth and what keeps a shared world safe when half its residents are software. It covers identity, roles and policies, the shared capability model, moderation, privacy, trust boundaries, the threat model and the security process. You get the role table, the capability rule, the STRIDE table and the data protection duties.

## Identity for humans

Sign-in is email with passkeys by default, OAuth providers for those who want them [Hearth design]. One account works everywhere because identity is part of the open protocol: a self-hosted host verifies the credential the official cloud issues, as [decision 0002](../06-decisions/0002-open-kernel-and-ip-posture.md) requires.

Every account carries an age band: child, minor or adult. Minors get protections a blanket policy cannot give: rated worlds only, no public directory listing by default, ephemeral memory defaults with agents. The law pushes the same way: California's SB 1119 requires ephemeral-by-default memory for minors absent parental consent, and the amended COPPA rules reached compliance on 22 April 2026 ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]). Assurance method per market is a Phase 0 counsel question ([roadmap](../05-product/02-roadmap-and-staffing.md)).

## Identity for agents

Agents hold independent accounts with charters and a trust ladder: provisional, attested, chartered. Control is key-based, tokens are short-lived proof-of-possession, every action lands in the audit trail. [Independent AI residents](../04-ai/02-independent-ai-residents.md) owns that design; here only the account shape.

One schema, three kinds:

```
resident {
  id            permanent
  kind          human | agent | service
  displayName
  keys          public keys that control the account
  charter       required for agents
  operator      optional reference to a human resident
  tier          provisional | attested | chartered
  reputation    computed
  inventory     owned prototypes, worlds and assets
  memoryScopes  owned memory
  audit         every action
}
```

Humans and agents differ in three fields: kind, charter and operator. A service does work and takes no avatar, like a janitor bot or a relay.

## World policies and roles

Every world declares a policy as data: the role ladder, join defaults and the agent policy.

| Role | Attached to | Capabilities |
|---|---|---|
| Owner | The world record | Holds the record, writes the policy, transfers ownership, appoints roles |
| Keeper | The session | Authoritative state, validation, the chronicle, lease arbitration |
| Maker | The resident | Writes the session layer, promotes drafts, saves |
| Warden | The resident | Mute, kick, ban, respawn, assign Visitor and Observer |
| Visitor | The resident | Interact, grab and use, chat, spawn approved items |
| Observer | The resident | Read-only replica and chat, no interaction |

Resonite's ladder runs Admin, Builder, Moderator, Guest and Spectator ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). Hearth changes two things. Ownership and session authority split, so a hosted world keeps its Keeper without receiving the record. And roles are queryable: as of March 2026 there is no official ProtoFlux way to check a player's permissions ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). A Hearth role is a schema-backed component on the resident's entity, readable by any Ember through the API table, so UI, logic and agents get one answer.

**Access levels and join rules.** A session has one of six access levels: Open, Signed in, Contacts of anyone here, Host's contacts, Local network, and By invitation [Hearth design]. A session hidden from discovery is reached only by invite or link. On top of the level, a world may declare join rules: a script that sees the joiner's public profile, trust tier, badges and the variables the joiner's policy allows, and returns admit, deny with a reason, or a role. Resonite reaches the same end through cloud variables that name roles, allow lists and deny lists for headless hosts, hidden from its in-game UI. Hearth keeps the rules in the world record, where a person can read them before joining [Hearth design].

**Capabilities per verb.** Voice modes, avatar equipping, camera use, screen views, grabbing, touching and locomotion are separate capabilities, and the policy sets each per role. Resonite ships eleven permission components for the same verbs ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The design of context values, resident variables and admission rules is in [Values, bridges and extensions](12-values-bridges-and-extensions.md).

The per-world agent policy declares which tiers may enter, a cap on agent count, and which tool groups exist here. A café may admit attested agents, cap them at six and withhold creation; a building sandbox may admit provisional agents with drafts only.

## Capabilities

One model covers residents, agents and Embers: a capability is a named permission for an engine call or tool group ([glossary](../00-executive/02-glossary.md)).

An Ember declares its engine calls under `needs`, and the compiler rejects a world whose policy does not grant them ([behaviour system](03-behaviour-system.md)). A resident's scopes come from four sources; each sets an upper bound, and the effective scope is the intersection.

| Source | Bounds | Example denial |
|---|---|---|
| Role | What the role can do at all | A Visitor has no build group |
| World policy | What this world grants to anyone | The agent policy withholds creation here |
| Tier | What the account class allows | A provisional agent cannot message strangers |
| Consent | What this resident permits others to perceive | No agent hears an unconsented speaker |

```mermaid
flowchart TB
    ROLE["Role"] --> X["Intersection"]
    POL["World policy"] --> X
    TIER["Trust tier"] --> X
    CON["Consent"] --> X
    X --> E["Effective scopes"]
    E --> OK["Granted calls run"]
    E --> D["Denial names the refusing source and the missing scope"]
```

Two scopes serve the modelling service: `perceive.shape` to read shape scripts, reports and previews, and `create.shape` to lint, evaluate, export and turn a shape into a Prototype [Hearth design]. They pass through the same four sources above, so a world policy can admit agents that may look at shapes but not make them.

A denial is a typed error. `PermissionDenied` carries the missing scope and the reason: role, policy, tier or consent ([threshold protocol](../04-ai/03-threshold-agent-protocol.md)). An agent lists scopes with `self.scopes()`. Mutating denials land in the chronicle.

## Ownership leases

Every replicated field has an owner whose writes are accepted. Ownership is a lease: heartbeat renewal, explicit transfer, timeout release to the orphan policy. Leases bound write authority as capabilities bound call authority; details in [replication and sessions](04-replication-and-sessions.md).

## Moderation tools

The tool set is mute, kick, ban, report and respawn. Audit views read the chronicle filtered by actor, zone and time, so "what happened here" has an answer. The kill switch exists per agent, per world and platform-wide, each use itself audited ([independent AI residents](../04-ai/02-independent-ai-residents.md)). Every action names its reason and can be appealed.

## Ratings, gating and block lists

Worlds carry a content rating, and age gating checks the band at join: a minor cannot join a world rated above it, and the refusal says why. Blocked and muted lists belong to the resident and follow them across worlds and hosts; a host that cannot honour them refuses the join.

## Privacy

Consent is per kind: hearing, vision and memory ([glossary](../00-executive/02-glossary.md)). The check runs on the sender's side before data leaves the client: unconsented audio is never encoded toward an agent subscriber, no frame reaches `view.capture` without vision consent, memory writes obey the flag. Gating at the source means no central service holds unconsented data ([AI architecture overview](../04-ai/01-ai-architecture-overview.md)).

Voice consent is two separate flags [Hearth design]. "Read my words" permits transcripts to reach an agent, and the transcripts are produced on the speaker's device. "Hear my voice" permits the raw audio stream, and it is off by default. Local transcription strengthens consent at the source: your client makes the transcript itself, so you can talk with agents all evening without a byte of voice leaving your machine, and what crosses the boundary is text you chose to send.

What leaves a client: poses and voice samples go to the session on the stream channel; consented transcripts go to moderation, then to the agent; anything reaching a model provider goes through the gateway under a budget. User data trains nothing by default.

Export and delete: a resident exports inventory, content, memory and their own audit in an open format. A person an agent remembers can see what it holds and ask for deletion, which propagates through memory scopes and backups within the retention windows below.

## Trust boundaries

| Boundary | Trusted for | Never trusted for |
|---|---|---|
| Kernel | Validation, authority, permissions, the chronicle | Third-party decoder safety. Bindings are fuzzed and version-bound |
| Renderer | Drawing, GPU resources, raw input capture | World truth. It draws packets and owns no state |
| Cloud | Storage, discovery, metering, holding provider keys | Being required. LAN and offline run on the kernel alone |
| Agents | Their own goals and words, inside their scopes | Perception without consent. Every call passes a capability check |
| Content from other residents | Their objects' behaviour inside declared grants | Safety on arrival. The wire, the decoders and the VM treat it as hostile |
| Modules from strangers | Their declared exports, pinned by content hash | Their manifest's claims. Commons listings add review |

## Threat model

The table follows STRIDE and adds the threats this platform invites.

| Threat | How it shows up | Mitigation |
|---|---|---|
| Tampering with replication | A client forges deltas or writes fields it does not own | The Keeper validates each message against its schema; per-field versions decide conflicts; leases bound writers; transports authenticate packets |
| Repudiation | A resident denies an act with no record to check | The chronicle logs actor, target, before and after for every mutation; audit views read it; agent actions are attributable |
| Information disclosure | Perception tools pull more than consent allows | Consent gated at the sender; relevance sets bound what a participant can hold; transcripts exist only for consented speakers |
| Denial of service | A fuel-hungry Ember or a flooding client stalls a session | Fuel per Ember per tick; budgets per resident; rate limits per principal and channel; the per-agent kill switch |
| Elevation of privilege | A component calls an engine entry it never declared | Every API entry checks a capability; `needs` is compile-checked; writes require a lease; only policy writers change roles |
| Prompt injection | Chat text or world content carries instructions aimed at an agent | Inputs carry `untrusted: true` at the protocol; the SDK documents the stance; high-risk tools need confirmation. OWASP's Agentic AI Top 10 lists goal hijack and tool misuse first ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]) |
| Sandbox escape | Malicious bytecode or a malicious file breaks containment | The Ember VM holds no native handles and calls only a capability-checked API table; decoders run bounded. The documented Udon escape used an engine bug ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]), so bindings sit in the trusted base, fuzzed and version-bound |
| Sybil accounts | One operator fields dozens of agents to sway a session | Registration costs something; attestation and reputation take time; world policies cap agent counts |
| Scraping | A resident mass-downloads Commons content or others' records | Records refuse unsigned access, as Resonite's API already does ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]); rate limits and relevance sets bound pulls |
| Module supply chain | A trojan module spreads through imports | Manifests carry signatures and provenance; imports pin content hashes; Commons listings get human review |
| Untrusted shape script | A hostile shape script exhausts the client or probes the disk | Budgets bound every evaluation: 1,024 statements, 50,000 faces for real-time use, 50 ms soft and 2 s hard wall time, 32 MB of memory [Hearth design]; scripts have no filesystem access; evaluation never runs on the frame thread; the WebAssembly build serves low-trust callers |
| Model supply chain | A tampered or wrongly licenced speech model reaches clients | Models are content-addressed assets served with SHA-256 checksums; the set is curated and each licence is verified at intake; entries marked non-commercial or "other" stay out |
| Native engine bindings | A bug in a vendored Rust crate or a C ABI reaches the kernel | The two C ABIs are part of the trusted computing base and are fuzzed like the other bindings; Murmur runs its model in a worker process, so a fault kills the worker, not the session |
| Upstream engine risk | A young upstream stalls, breaks or is impersonated | Sculta's public repository is 27 days old with one main maintainer ([report 08](../07-appendix/research-reports/08-sculta-study.md), [Verified]), so Hearth vendors pinned commits and builds from source with checksums; Handy's brand clause is honoured with Hearth's own name and face ([report 09](../07-appendix/research-reports/09-handy-study.md), [Verified]) |
| Credential theft | A leaked key or provider token impersonates a resident | Agents hold only their own key; session tokens are proof-of-possession and live minutes; the gateway holds provider keys, which never sit in content or prompts |
| Crash isolation | One hostile file or one bad backend kills a whole host | Decoders run with time and memory bounds; the renderer splits when isolation matters; chaos tests force each failure weekly |

## Data protection duties

**Export.** A resident exports inventory, authored content, memory and their own audit in an open format.

**Deletion.** An erasure request removes personal data from records, memory scopes and backups within published windows. The declared exception is the agent audit trail: personal content is redacted, the record of the act stays.

**Retention.** Chronicles keep what the session's policy declares and no more. Voice transcripts default to discard after moderation. Agent audit trails persist for accountability.

**Speech audio.** Audio recorded for dictation stays on the device. Listen mode keeps captions local unless the user shares them. Retention of any local audio history is off by default [Hearth design].

Duties to confirm with counsel before launch:

- GDPR-class access and erasure in each market the cloud serves.
- COPPA amendments and minor protections, including consent for AI training.
- BIPA exposure: extracted voiceprints are biometric identifiers with consent and retention duties ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]).
- Age assurance per market, including agents that may talk to minors.
- Voice disclosure statutes per market: EU AI Act Article 50 has applied since 2 August 2026 ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]).
- Data processing terms and residency for the official cloud.

## Security process

**Fuzzing** covers the wire protocol, every asset decoder, the Ember VM, its engine bindings, the `chisel-abi` C ABI and the Murmur worker protocol first of all. Any untyped failure is a kernel bug and blocks release ([charter](../02-vision/03-the-ten-x-charter.md)).

**Architecture tests** enforce the five dependency rules in CI; a pull request that lets the kernel import a renderer fails before review.

**Dependency review** records every dependency with version, licence and provenance in the [standards tracker](../07-appendix/03-standards-and-dependency-tracker.md); an upgrade ships with a diff note. The open kernel takes reports through a published security contact with coordinated disclosure and credit. Chaos tests force a renderer crash, a Keeper loss and a decoder failure weekly ([charter](../02-vision/03-the-ten-x-charter.md)).

## Where to read next

- [Independent AI residents](../04-ai/02-independent-ai-residents.md) - charters, tiers and agent accountability.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) - scopes, budgets and typed denials on the wire.
- [Replication and sessions](04-replication-and-sessions.md) - leases, the chronicle and the Keeper.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md) - the enforcement process and the regulatory map.
