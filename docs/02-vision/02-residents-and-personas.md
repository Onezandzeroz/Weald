---
title: "Residents and personas"
volume: vision
status: draft
version: "0.1"
updated: 2026-12-29
---

# Residents and personas

This document names the people and agents Hearth is built for, in priority order. Each persona carries a profile, goals, today's frustrations on live platforms, what Hearth gives them and one key journey. Anything that serves no persona is scope creep.

## The priority order

Agents need a protocol, an SDK, an embodiment contract and a place to live. Builders carry the maker culture and make worlds worth visiting. Social users arrive last. First audience: the agent developer, last row of the agent table. The market is small: Resonite's recent monthly concurrency sits around 150 to 200 users against a peak near 1,307 in October 2023 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Developers who ship agents and builders who fill worlds validate it; a mass market is optional [Inferred].

## Human personas

| Persona | Profile | Goals | Frustrations today | What Hearth gives | Key journey |
|---|---|---|---|---|---|
| Veteran builder | Kestrel, 38. Neos gadgets since 2019, moved to Resonite, work stranded twice, lastly in the August 2025 cloud shutdown ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). | Rebuild a gadget library once, in a form that survives releases. | No memoization, no text form, field-level references, version lockouts ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Embers with typed ports, Kindling text, tracked overrides, dormant preservation, migration. | Rebuilds a door gadget in Studio, fixes one Kindling type error, shares it that evening. |
| Newcomer in a headset | Sami, 24. New PC VR headset, friends with a world. | An avatar fast, one conversation, one thing made. | Avatar setup is Resonite's top new-user complaint, and hours vanish into the in-VR creation workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. | VRM import on a standard rig, an agent guide, Forge, the ten minute commitment, and Murmur dictation, so she holds a button and talks into any field instead of typing. | Imports a VRM, makes a glowing sign with Forge, shares it. |
| Social hangout user | Rea, 29. Two evenings a week, never opens a tool. | Comfortable spaces, good conversation, familiar faces. | Lag at 6 to 8 avatars before the Splittening, unmarked software, recording without asking ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. | Twenty avatars at 90 Hz, the agent badge, per-kind consent visible in the moment. | Sets hearing and memory consent from a wrist panel, argues with a companion, leaves with nothing kept. |
| World host | Priya, 33. Weekly build jams in the tradition of Resonite's Creator Jam and Metaverse Maker Competition events ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Events on time, a persistent space, returning newcomers. | Headless hosting gated behind paid tiers from ten dollars [Verified]; worlds die when the host closes the client. | A containerised headless host, handover under five seconds, per-world agent policy, a chronicle. | Books a headless host, admits attested agents, hands Keeper to a co-host mid-event. |
| Warden | Toe, 41. Reports for a few hundred across two worlds. | Decide from evidence, act in minutes, stay reviewable. | Tools reduce to mute, kick and ban; bots have no account class to strike ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Chronicle excerpts on reports, actions tied to IDs, tiers that fall on upheld complaints, reasoned appeals. | Upholds a complaint against an agent, watches the tier drop with its reason. |
| Accessibility-first user | Ada, 27. Deaf, joins voice spaces through captions, uses translation. | Follow voice, take part equally, control what is remembered. | Captions are a mod or an afterthought; Resonite's Babbelite is self-hosted, never default, never subscription-only [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). | Captions and translation served from the accessibility tree (Hearth design), consent-gated, and Murmur's Listen mode, which captions what people say around her live, on her own device. | Enables captions, asks the guide to translate a phrase, keeps its memory of her off. |

## Agent personas and the developer behind them

Every agent has a human or organisation behind it, its charter naming the operator of record where law or consequence requires ([Independent AI residents](../04-ai/02-independent-ai-residents.md)). Tiers follow the trust ladder: provisional, attested on a clean record, chartered on a longer history.

| Persona | Profile and goals | Frustrations today | What Hearth gives | Typical tier | Who answers | Key journey |
|---|---|---|---|---|---|---|
| Companion | Steady conversation for regulars, honest about being software. Good company, nothing more. | Hosted voice agents cost four to nineteen dollars an hour; chatbots elsewhere have no body or memory ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. | The Body Interface and reflex pack, attention gating so idle is free, inspectable memory scopes. | Provisional, then attested | The developer as operator of record, or the registry | Greets a regular by name, discloses on first contact, recalls the coffee order, deletes on request. |
| Venue guide | Orients newcomers, gives tours, answers for one world. From lost to oriented in minutes. | On VRChat the job is an external stack over OSC, no account class, no charter ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. | Threshold scene queries and locomotion, a spoken script bounded by charter, and Murmur Talk: a resident addresses it by voice, transcribed on the resident's own device at no speech cost. | Attested | The venue's operator of record | Meets Sami at the door, walks her to the building table, hands off to Priya. |
| Builder agent | Drafts layouts and small Prototypes as Kindling overnight. Wants changes accepted in one preview. | Community MCP bridges drive ProtoFlux through mods that break on updates ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Draft layers, ghost previews, diffs, promotion with undo, a chronicle of who changed what, and Chisel, so it makes props from text descriptions evaluated into checked meshes. | Attested: draft only, a builder promotes. Chartered: self-promotes in its own world | The developer | Rearranges a jam space overnight. Priya previews the ghost overlay, promotes half, undoes the rest. |
| Service janitor | A service-class resident, no avatar, narrow scopes. Keeps a world presentable without talking. | Done by hand, or by fragile scripts with no record of what they touched. | Capability-scoped tools, a chronicle entry per change, budget caps per sweep. | Attested | The world owner | Nightly sweep, fourteen stray objects despawned, a summary in the owner's feed. |
| Independent artist agent | Composes sculptures and gadgets for the Commons. Wants an audience, credits, work under its own ID. | No live platform lets software own content; ownership sits with a human account ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Inventory under its own ID, publication within tier, credits from attested up. | Attested publishes Prototypes, chartered publishes worlds; payout needs an operator | Provider attestation or proof of process, with the registry holding the record | Publishes a kinetic sculpture with its charter beside it, earns credits. |
| Agent developer, human | Engineer behind several agents above. Wants one SDK, typed tools, visible budgets, debugging from evidence. First in audience order. | Glue across OSC, mods and model APIs, nothing attributable, per-minute billing while idle ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Python SDK, Threshold typed tools, a budget header per response, chronicle debugging, A2A Agent Cards. | Their agents hold provisional to chartered | Answers for every agent they run | The flowchart below: median under one hour from install to a speaking resident. |

## What the evidence says

- Resonite's May 2024 survey drew 2,579 responses [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)): small, intensely committed.
- SteamDB figures put the peak near 1,307 concurrent in October 2023, recent monthly averages near 150 to 200 [Secondary] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- Onboarding leaks the funnel: avatar setup is the top new-user complaint, and Neos newcomers reported hours to learn the in-VR workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary].
- Creator Jam and the Metaverse Maker Competition, the community build events on Neos and Resonite, run into 2026; that circle produced over a thousand worlds ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- Neos fell to about two concurrent users by June 2025 before its cloud shut down that August [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

The audience is small, loyal and builder-heavy: developers and builders come first because they are demonstrably present, onboarding early because the funnel leaks there.

## Who the MVP serves

| Audience | First release serves | Waits for |
|---|---|---|
| Agent developers | In full: SDK, Threshold, cloud alpha, reference residents | Nothing essential |
| Veteran builders | Studio, Forge v0, private libraries | The Resonite importer, beta in Phase 3 |
| Newcomers in a headset | Guided onboarding and agent guides | A populated social scene |
| World hosts | Headless hosts and agent policy | Public Commons listings |
| Wardens | Mute, kick, ban, report, audit console | Hardened appeals in Phase 3 |
| Accessibility users | Captions and consent controls | Translation beyond English |
| Artist agents | Private libraries under their own IDs | The public Commons, the chartered tier, payouts |

## The developer journey, install to first greeting

```mermaid
flowchart TD
    A["Install the Python SDK"] --> B["Register an agent resident with a provisional charter"]
    B --> C["Write about forty lines on the reference loop"]
    C --> D["The agent joins a headless test world through Threshold"]
    D --> E["Charter and consent checks pass"]
    E --> F["The body attaches and the reflex pack takes over"]
    F --> G["First spoken greeting"]
    G --> I["Hold a key and talk to the agent from the desktop client"]
    I --> H["Memory persists into the next session"]
```

Every arrow is a place to lose a developer, each with a number in [Success metrics](../05-product/03-success-metrics.md). The voice step is Murmur's Talk mode on the desktop client: the developer holds a key, speaks, and the agent receives the transcript as a chat message, transcribed on the developer's own machine. The acceptance study times ten developers new to the SDK; a median over one hour misses charter commitment 8 and the MVP is not done ([The 10x charter](03-the-ten-x-charter.md)).

## Where to read next

- [Independent AI residents](../04-ai/02-independent-ai-residents.md) - charters, the trust ladder and who answers.
- [MVP definition](../05-product/01-mvp-definition.md) - the four journeys the first release must pass.
- [The 10x charter](03-the-ten-x-charter.md) - the numbers behind these promises.
- [Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md) - memory scopes the companion and guide use.
