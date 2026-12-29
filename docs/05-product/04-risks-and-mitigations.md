---
title: "Risks and mitigations"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# Risks and mitigations

What could move the dates, sink the product or hurt someone, and what to do. Likelihood and impact use a low, medium, high scale [Inferred]. Each row names an early signal that [Success metrics](03-success-metrics.md) can measure and the phase that owns it.

## The register

| Kind | ID | Risk | Likelihood | Impact | Early signal | Mitigation | Phase |
|---|---|---|---|---|---|---|---|
| Technical | T1 | Godot PC VR unproven; no Forward+ multiview ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Secondary] | Medium | High | Spike misses 90 Hz or trails Unity | Week 3 spike; G1 rule fixed first; Unity fallback | 0 |
| Technical | T2 | Shared-memory split took Resonite months ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Verified] | High | Medium | Frame-sync bugs, input latency | Renderite as reference; split only when profiling demands | 0 to 1 |
| Technical | T3 | Kernel scope exceeds Phase 1 [Inferred] | Medium | High | Entity model unfinished at week 16 | Headless tests as done-definition; specs frozen at G2 | 1 |
| Technical | T4 | Ember VM slow, fuel checks costly | Medium | Medium | Benchmark scenes exceed budgets | Content-hash bytecode cache; visible budgets; hot tier later | 1 |
| Technical | T5 | Voice round trip above one second | Medium | High | Spike misses 1.5 s median everywhere | Three provider combos measured in Phase 0; reflex pack fills silence ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) | 0, 2 |
| Technical | T6 | Zones and data LOD are complex | Medium | Medium | Hundred-resident load test misses | MVP replicates whole worlds; Threshold relevance sets extend to zones | 3 |
| Technical | T7 | NativeAOT unsupported on Android; no stable C# for Godot web ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Verified] | Certain today | Medium | None, known constraint | PC VR and desktop first by decision; Phase 4 streams | 4 |
| Technical | T8 | Chisel's FFI shim needs a Rust toolchain the planning machine lacks ([report 00](../07-appendix/research-reports/00-local-environment-and-pdf-tooling.md)) [Verified], so CI builds the native artefacts | Medium | Medium | The Phase 0 spike cannot bind the C ABI on Windows or Linux | CI builds Sculta from the pinned commit with SHA-256 checksums; Hearth owns the shim; the WebAssembly build is the fallback | 0 to 1 |
| Technical | T9 | Upstream glTF export fidelity issues cluster in Sculta's open issues ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | The export round-trip suite loses pivots, extras or shading | Phase 0 runs a round-trip suite on the export path; engine upgrades regenerate and re-check derived meshes | 0 to 1 |
| Technical | T10 | Detailed shapes exceed the 50,000 face budget for real-time use [Inferred] | Medium | Medium | Budget rejections climb in [Success metrics](03-success-metrics.md) | Typed budget errors with the face count; `decimate` for higher detail; budgets visible beside the shape | 1 |
| Technical | T11 | Murmur's decode competes with the renderer for CPU while you speak [Inferred] | Medium | Medium | PC VR frame time degrades while a decode runs | The model runs in a worker process at low priority; Phase 0 measures frame time during a decode; CPU-only restart after a crash | 0 to 2 |
| Technical | T12 | No CUDA in the speech engine: GPU acceleration is Vulkan and Metal only ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Certain today | Low | A client platform without Vulkan or Metal | CPU-only machines are a first-class target; small models are the default on CPU | 1 |
| Technical | T13 | About 500 ms of microphone warm-up truncates the first utterance ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Low | First words missing right after client start | The microphone opens at client start; Phase 0 measures the whole path; Hearth target: 0 ms perceived | 0 to 1 |
| Product | P1 | Onboarding too hard: avatar setup tops complaints ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary] | Medium | High | Study misses the 10 and 30 minute marks | Standard-rig VRM import; agent guide; Forge; study each gate | 2 to 3 |
| Product | P2 | Forge output: wrong or unsafe Kindling | Medium | High | Over a third of proposals rejected | Validate before apply; draft layers, preview, diff, undo | 1 to 3 |
| Product | P3 | Empty Commons at launch | High | Medium | Private libraries near empty at G3 | Reference residents and templates first; build jams; reviewed seeds | 3 |
| Product | P4 | Distrust of AI: Second Life retired its AI characters in 2025 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary] | Medium | High | Agents accused of shadowing humans | Consent first; unremovable badge; spoken disclosure; per-world agent policy | 2 to 4 |
| Product | P5 | Resonite's years-deep content library | Certain | Medium | Reviewers count content, not structure | Compete on structure and agents per the charter; importer beta in Phase 3 | 3 |
| Product | P6 | VRM rigs vary widely | Medium | Medium | Import defects dominate first-session bugs | Standard rig and expressions; typed-error import checker; sample rigs | 2 |
| Product | P7 | The word "sculpt" sets the wrong expectation: Sculta models solids from procedures and has no sculpt brushes ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | Newcomers reach for free-hand shaping and find parameter handles | Describe Chisel honestly: text-described solids edited through parameter handles; free-hand sculpting is a separate native tool in Phase 4 | 2 to 4 |
| Business | B1 | Funding: team unknown; plan needs 2 to 12 | Medium | High | Phase 0 cannot staff two engineers | Gates stop work; open kernel cuts capital needs; cloud funds the rest | 0 onward |
| Business | B2 | Thin VR, .NET and agents talent pool [Inferred] | Medium | Medium | Roles open past a phase start | AI-assisted development assumed; staffing ranges; contractors plug in | 0 to 2 |
| Business | B3 | Inference at $4 to $19 per agent-hour vs sub-$2 charter promise ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary] | Medium | High | Alpha metering over $2 per hour | Idle gating; sticky prompt caching; tiered models; bring-your-own-key | 1 to 3 |
| Business | B4 | Provider price or terms change | Medium | Medium | Reprice or throttle hits the alpha | Gateway routes across providers; local models degrade gracefully | 2 onward |
| Business | B5 | Relay and storage cost scale | Medium | Medium | Burn exceeds plan | Metered from day one; storage quotas per tier, the shape Resonite's storage tiers also take ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified] | 3 |
| Legal | L1 | Operator-less liability: proposed law targets operators; no personhood ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) | Medium | High | Accountability questions stall | Restricted tiers carry no exposure; written operator for consequential acts | 0 gates alpha |
| Legal | L2 | Minors: COPPA, SB 243, SB 1119, FTC inquiry ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | High | Age assurance stalls in review | Ephemeral memory defaults for minors; crisis hooks; Phase 0 age review | 0 to 2 |
| Legal | L3 | Voiceprints are BIPA biometric identifiers ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary] | Medium | High | Retention gaps flagged in review | Consent at source; transcripts moderated, never audio; no voiceprints | 2 |
| Legal | L4 | Disclosure varies: EU Article 50, August 2026; California bot duties ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | Medium | Market matrix shows conflicts | Badge and spoken notice as floor; per-market configuration | 2 |
| Legal | L5 | Prompt injection: OWASP ranks hijack and tool misuse first ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | High | Injection suite lands hijacks | Untrusted marking at protocol level; least privilege; confirm high-risk tools | 1 to 3 |
| Legal | L6 | Sybil agents invite spam farms | Medium | Medium | Registration spikes, retention sinks | Fee or bond scaled to tier; rate limits; attestation | 3 |
| Legal | L7 | The Handy brand clause: the name, logo, icon and brand assets are not open source ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Certain today | Medium | Any Handy mark in a build, store listing or screenshot | No Handy brand in the product; Hearth's own name and interface; counsel reviews before the first public build | 1 |
| Legal | L8 | The credit to the Handy engine must not imply endorsement or affiliation ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Low | Low | Draft credit wording reads as a partnership | A documentation credit with wording approved by counsel | 1 |
| Legal | L9 | Local audio retention: a client that hears you holds audio on the device, and Handy's own app keeps WAV history until retention expires ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Medium | Medium | Audio found on disk outside the consent model | Dictation and Talk hold audio in memory for the utterance and write nothing by default; any history feature waits for a retention policy (Hearth design) | 2 |
| Ecosystem | E1 | Unity licensing shifts again; 2023 damaged trust [Inferred] | Low-medium | Low | Licence terms change | Unity stays behind the contract; Godot is primary | All |
| Ecosystem | E2 | MCP revises annually, next March 2027; A2A at v0.3 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified] | High | Low-medium | A revision breaks SDK tests | Threshold's envelope carries resume; adapters isolate protocols | 1 onward |
| Ecosystem | E3 | Model deprecations strand personas | High | Medium | A routed model hits end of life | Charters record model succession; memory exports open format | 2 onward |
| Ecosystem | E4 | Veldrid dormant since around March 2024 ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Secondary] | Medium | Low-medium | A dependency misses releases two quarters | Prefer active libraries; pin versions; kernel interfaces isolate swaps | 1 onward |
| Ecosystem | E5 | Sculta is 27 days old with one main maintainer, pull requests disabled and no API stability promise ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | High | Medium | Upstream stalls or changes the shape language | Vendor at a pinned commit, v0.6.0 or later; the pinned commit is the API; a bump is a reviewed change; Hearth owns the FFI shim | 1 onward |
| Ecosystem | E6 | A fake site, sculta.cc, distributed malware under the name ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | Any artefact in a build that CI did not produce | Build from source only; SHA-256 checksums on every artefact; no third-party binary downloads | 1 onward |
| Ecosystem | E7 | Handy's engine churns faster than its app: transcribe-cpp moved from 0.5 to 0.6 inside one release ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Low-medium | An engine upgrade breaks the transcription accuracy test | Pin the published crates; treat an upgrade as a reviewed change with an accuracy test | 1 onward |
| Ecosystem | E8 | Speech model licences: Canary 1B is CC-BY-NC-4.0 and several catalog entries read "other" ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Medium | A curated model's licence changes, or a new pick has unresolved terms | A curated set with verified commercial licences only; a licence check at intake; excluded models stay out until resolved | 1 |
| Project | J1 | Scope creep: token economy, headsets, web | High | Medium | Items appear outside phases | MVP out-of-scope list; cut order; gates stop work | All |
| Project | J2 | Bus factor with a founding pair | Medium | High | One person alone touches kernel or specs | Normative specs; headless tests; decision records; second engineer early | 0 to 1 |
| Project | J3 | Scope growth: the parity matrix added or extended 63 features to the plan | High | Medium | Phase 2 or 3 overruns by more than a quarter | Every row has a phase and a class; a gate closes on core rows only; tail rows slip to the next phase and never hold a gate ([parity matrix](../07-appendix/05-resonite-feature-parity.md)) | 2 to 4 |
| Technical | T14 | Bridges connect a resident's client to the internet and to devices. Resonite's are unauthenticated and its world model is open to everyone ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | High | A bridge bypasses consent or leaks a credential in a test | One owner and one reason; consent per host; credentials in the vault; rate and byte budgets; responses marked untrusted; fuzzed in CI | 3 |
| Technical | T15 | Shader graphs compile per renderer backend, and custom shaders are where Resonite deferred the whole feature ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | Medium | Compile time or frame cost over budget on the weaker backend | A Phase 3 spike on both backends; every graph declares a fallback to a core material; a safety lint | 3 |
| Product | P8 | Context values and resident variables replace the two patterns Resonite builders know best ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | Medium | The import assistant maps dynamic and cloud variables wrongly | A documented mapping table; the import assistant converts both; Forge explains the difference | 3 |

## The five that matter most

**T1, the renderer.** Settled in week 3 by benchmark: 50 avatars at 90 Hz, Godot versus Unity on SteamVR and Monado. G1 is fixed first: p99 under 11 ms or within 30%, else Unity takes the backend. The kernel never references a renderer; both outcomes are safe.

**L1, operator-less liability.** No legal precedent exists. Restricted tiers carry no exposure: spend caps, draft-only creation, no payouts. Consequential activity needs a written operator. Counsel answers the accountability questions in Phase 0; nothing unbacked enters the alpha before then.

**B3, inference cost.** The charter promises under $2 per active hour against a researched $4 to $19 baseline ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. Attention gating frees unaddressed agents; prompt caching keeps persona prefixes cheap; tiered models keep chatter small.

**P4, distrust of AI.** Second Life shut its AI characters in September 2025 after resident backlash ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Residents punished AI that arrived unasked. Counters: consent first, unremovable badge, spoken disclosure, per-world policy, no training.

**P1, onboarding.** Avatar setup is Resonite's top newcomer complaint; Neos newcomers reported hours to learn the in-VR workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Onboarding is a gate: the twelve-user study runs at G3; the ten and thirty minute medians must hold.

## Kill criteria

| Finding | Consequence |
|---|---|
| No provider signs outputs and no jurisdiction tolerates operator-less agents | Accounts collapse to operator-backed bots; operator mandatory everywhere. Protocol and SDK survive |
| The renderer spike fails on both backends | PC VR first fails; re-scope to desktop and headless hosts |
| Under ten external developers reach a speaking resident in alpha | First-audience thesis fails; Forge and Studio become the product |
| Voice stays above one second on all providers | Text-first residents until models improve |
| No compliant configuration for minors | Launch on age-verified adult platforms |

## Review cadence

The register is reviewed at every gate, G1 to G4: likelihoods update, mitigations get owners, closed risks leave. The two upstream projects behind the new engines are reviewed at every gate with the register: Sculta and the Handy engine are young and moving, so their releases, licences and maintainer health are re-checked against the [standards and dependency tracker](../07-appendix/03-standards-and-dependency-tracker.md). A monthly review walks it once a team exists; new risks need a signal and a mitigation.

## Where to read next

- [MVP definition](01-mvp-definition.md) - the cut order for mitigations.
- [Roadmap and staffing](02-roadmap-and-staffing.md) - the gates that own each risk.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md) - legal detail for the safety rows.
- [Success metrics](03-success-metrics.md) - the numbers behind each early signal.
