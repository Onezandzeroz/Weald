---
title: "Success metrics"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# Success metrics

This document turns the 10x charter into numbers with owners. Each commitment and each further commitment gets a metric with a formula, an instrumentation point, a target and a cadence, then product, trust, performance and quality groups follow, and a section covers the two engine services, Chisel and Murmur. A governance section assigns owners and picks the public numbers. An anti-metrics section lists what Hearth refuses to chase. Read it beside the charter: there lives the promise, here the instrument.

Shared formula conventions:

```
share(x)       = x / total
p99            = 99th percentile over sessions in the window
rate(x, base)  = upheld complaints / agent-hours * 1000
```

## Structure commitments 1 to 7

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 1 | Cross-boundary wires | Wires with source and target in different Embers, per saved world | Linter in the save path and in CI | 0 | Every save, weekly report |
| 2 | Prototype reuse share | Prototype instance entities / total entities per world | Telemetry on template worlds and Forge-built worlds | 80% in new worlds | Monthly |
| 3 | Kindling round trip | Saves where parse(print(model)) equals model / total saves | Property test on every save, nightly run over the content corpus | 100% | Every save, nightly corpus |
| 4 | Idle evaluations | Ember evaluations per tick on an idle world | Benchmark suite in CI | 0 | Every commit |
| 5 | Untyped failures | Failures without a typed error and source span / total failures raised | Fuzzing suite | 0 | Nightly |
| 6 | Compatibility pass rate | Version pairs that join and sync cleanly / pairs tested | CI matrix: every minor version against every later minor | 100% | Per release candidate |
| 7 | Corpus pass rate | Frozen corpus worlds that load / corpus size | Corpus test as a release gate | 100% | Per release |

## Trust and scale commitments 8 to 12

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 8 | Time to first resident | Median minutes from pip install to a first spoken greeting | Timed study with ten developers new to the SDK, plus telemetry timers per cohort | Under 60 minutes | Every alpha cohort |
| 9 | Audit completeness | Sampled agent actions with chronicle entries / sampled actions | Audit completeness test, sampled human review | 100% | Weekly sample |
| 10 | Consent coverage | Perception deliveries preceded by a consent check / deliveries | Integration test per release, consent UI review per study | 100% | Per release |
| 11 | Frame time and capacity | p99 frame time in ms at 20 avatars; sustained residents per headless host | Frame benchmark on the reference PC, scripted-agent load test | p99 under 11 ms, 100 residents per host | Nightly benchmark, load test per gate |
| 12 | Agent cost per hour | Gateway spend / active conversation hours; model calls made while idle | Inference gateway metering per resident-hour | Under $2 per active hour, zero idle calls | Monthly |

## The two further commitments

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 13 | Onboarding time | Median minutes to a built and shared interactive object, measured with Forge and without | Usability study with twelve first-time users, plus client telemetry | 10 with Forge, 30 without | Every phase gate |
| 14 | Robustness | Seconds from Keeper loss to a new authoritative Keeper; seconds of work lost on a renderer crash | Chaos tests in CI that force each failure weekly | Handover under 5 s, loss at most 1 s | Weekly |

## Product metrics

| Metric | Definition | Target | Source |
|---|---|---|---|
| Time to first resident | Commitment 8 read as a funnel: median hours per cohort | Under 1 hour | SDK telemetry |
| Developer retention at 4 weeks | Developers running an agent in week 4 / developers whose first agent ran in week 1 | Hearth target: 40% by public alpha, to be measured from the first cohorts | Cloud alpha records |
| Resident-hours by kind | Sum of session hours, split human and agent | No target. The split is the signal: agents must earn hours alongside humans (Hearth design) | Session records |
| Worlds created and shared | New world records per week; shared means exported as a package or listed in a library | Reported per phase, to be measured | Records service |
| Forge-assisted share | Saves touched by Forge / total saves | Reported, not gated | Client telemetry |
| Consent settings usage | Residents who changed at least one consent setting / active residents; studies measure first-time users finding the controls unaided | 8 of 12 unaided in studies, the MVP acceptance bar | Consent service, usability studies |
| Voice minutes per active agent | Agent voice minutes / agents active that week | To be measured in alpha. It separates conversation from shelfware (Hearth design) | Voice pipeline metering |

## Trust metrics

| Metric | Definition and formula | Target | Source |
|---|---|---|---|
| Upheld complaints per 1,000 agent-hours | rate(upheld complaints, agent-hours) as defined above | Baseline measured in alpha, then a falling trend quarter over quarter (Hearth target) | Enforcement records, session records |
| Undisclosed-agent incidents | Upheld cases of an agent presenting as human | Zero, gated at G4 | Enforcement records |
| Audit completeness | Commitment 9 | 100% | Chronicle sampling |
| Appeals upheld | Appeals that overturn enforcement / appeals decided | Reported, not gated: high indicts enforcement, zero indicts the appeal process (Hearth design) | Appeals records |

## Performance metrics

| Metric | Definition | Target | Source |
|---|---|---|---|
| Frame time p99 | Commitment 11 | Under 11 ms at 20 avatars on the reference PC | Nightly benchmark |
| Join to first frame | Seconds from joining a session to first rendered frame | Hearth target: under 15 s on the reference PC, confirmed at gate G3 | Client telemetry |
| Keeper handover time | Commitment 14 | Under 5 s | Chaos tests |
| Residents per headless host | Sustained residents at low activity | 100 | Scripted-agent load test |
| Idle Ember evaluations | Commitment 4 | 0 | Benchmark suite |

## Quality metrics

| Metric | Definition and formula | Target | Source |
|---|---|---|---|
| Crash-free sessions | Sessions with no kernel or renderer crash / sessions | Above 99% at public release | Crash reporting |
| Corpus pass rate | Commitment 7 | 100% | Release gate |
| Compatibility matrix pass rate | Commitment 6 | 100% | CI matrix |
| Typed versus untyped failure ratio | Untyped failures / typed failures | 0. Any untyped failure is a kernel bug | Fuzzing, production error reports |

## The two engines

Chisel and Murmur are kernel services, defined in [Native modelling](../03-architecture/10-modelling-with-chisel.md) and [Native speech input](../03-architecture/11-speech-input-with-murmur.md). These metrics measure the agent build loop and the speech path. Handy publishes no end-to-end latency ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified], so the latency targets below are Hearth targets, measured in the Phase 0 spikes.

| Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|
| Forge shape first-pass validity | Forge-authored shape scripts that evaluate to a checked mesh on the first attempt / shape scripts submitted | Forge build loop telemetry, Chisel result events | Hearth target: 80% or better | Weekly in alpha, every gate |
| Description to validated mesh | Seconds from a text description of a prop to a checked mesh asset in a draft layer | Forge loop timers, from prompt acceptance to the Chisel store event | Hearth target: under 60 s | Every gate, monthly report |
| Budget rejections | Evaluations a Chisel budget rejects / total shape evaluations | Threshold tool telemetry on `shape.eval` | Reported, not gated. A sustained rise means the budget defaults are wrong (Hearth design) | Weekly |
| Final-text latency | Time from detected end of speech to final text, p50 and p95, on a CPU-only machine | Murmur worker events, client telemetry | Hearth target: within 300 ms, p50 and p95 | Nightly benchmark, every gate |
| First partial in Talk | Time from speech start to the first partial transcript in Talk mode | Murmur live decode events | Hearth target: under 500 ms | Nightly benchmark, every gate |
| Dictation word error rate | Word error rate on a fixed test set, with and without the session vocabulary | Offline runs against the fixed test set | Baseline to be measured in Phase 0 | Every gate |
| Dictated share | Human-to-agent messages that arrive as dictated text / human-to-agent messages | Chat pipeline telemetry marking the input path | Reported per phase, to be measured | Monthly |
| Hear-my-voice opt-out | Sessions where "hear my voice" stays off / sessions | Consent service records | Reported, not gated. A privacy metric: the off-by-default state is the intended one (Hearth design) | Monthly |

## Completeness

The [parity matrix](../07-appendix/05-resonite-feature-parity.md) holds 107 features, and these metrics keep it honest ([decision 0009](../06-decisions/0009-completeness-against-a-checklist.md)).

| Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|
| Parity coverage | Features grouped from the wiki inventory that have a row in the matrix / features grouped | The wiki is pulled again through its API and diffed against report 10 | 100% at every gate | Every gate |
| Parity shipped | Core rows whose phase has shipped / core rows whose phase is due. Tail rows are counted and reported apart | Release checklist against the matrix | 100% of due core rows at each gate. All 107 by the end of Phase 4, tail rows reported | Every gate |
| Standard library coverage | Documented ProtoFlux node purposes with a Kindling equivalent / documented node purposes | A checklist kept beside the Kindling compiler | 100% by the end of Phase 2 | Monthly from Phase 1 |
| Native library coverage | Resonite component categories with a Hearth family / 34 categories | The same checklist | 100% by the end of Phase 2 | Monthly from Phase 1 |
| Wiki drift | Pages and categories new on the wiki since the last re-read | The same diff | Every new feature has a row before the gate closes | Every gate |

Parity coverage and the due core rows gate from G3 on. Tail rows and the rest are reported.

## Metric governance

| Group | Owner | Displayed | Public |
|---|---|---|---|
| Structure, commitments 1 to 7 | Kernel lead | CI dashboard, gate report | Yes, at every gate |
| Trust and scale, commitments 8 to 12 | Platform lead | Gate report, alpha dashboard | 8 and 12 public, 9 and 10 as summaries |
| Product | Product lead | Weekly alpha dashboard | Aggregates only |
| Trust | Safety lead | Enforcement console | Incident counts public |
| Performance | Engine lead | Nightly benchmark board | Yes |
| Quality | Release manager | Release checklist | Yes |
| Completeness | Product lead | Gate report | Yes, at every gate |
| The two engines | Kernel lead | Gate report, alpha dashboard | Latency and validity numbers public at gates, the consent share as a summary |

Owners are roles, because the team does not exist yet. A definition changes only through a decision record in [06-decisions](../06-decisions/README.md). A target moves only at a gate review. Every public number links to the query or test that produces it. The roadmap requires charter metrics instrumented and published at gate G4; this section defines that phrase.

## Anti-metrics

Numbers Hearth deliberately refuses to optimise, with the distortion each would cause.

| Anti-metric | Why refused | Watched instead |
|---|---|---|
| Session length for minors | Growth here would push design toward engagement traps. California requires ephemeral defaults for minors and regulators are examining companion chatbots that serve them ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | Safety outcomes for minors: upheld reports, crisis protocol activations |
| Message volume | Rewards spam and loud agents | Complaints per 1,000 agent-hours, rate-limit hits |
| Token consumption | Rewards verbose agents and silent idle spend | Budget adherence, cost per active conversation hour |
| Registered accounts | A vanity number that hides churn | Resident-hours by kind, developer retention at 4 weeks |

The cautionary baseline sits in the research: hosted voice agents ran four to nineteen dollars per hour with idle cost unbounded ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. Optimising tokens would rebuild exactly that.

## Where to read next

- [The 10x charter](../02-vision/03-the-ten-x-charter.md) - the commitments these instruments measure.
- [MVP definition](01-mvp-definition.md) - which numbers gate the first release.
- [Risks and mitigations](04-risks-and-mitigations.md) - what moves these numbers and what would stop the project.
- [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md) and [Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md) - the services behind the two engines.
- [Inference gateway and economics](../04-ai/08-inference-gateway-and-economics.md) - where cost and token metering live.
