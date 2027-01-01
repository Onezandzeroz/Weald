---
title: "Decision records"
volume: decisions
status: draft
version: "0.1"
updated: 2026-12-29
---

# Decision records

Each record captures one decision that would be expensive to reverse: the context that forced it, the decision, what follows from it, and the options that lost. Nine records exist. They are **proposed** until the gate named inside each one confirms them.

| Number | Decision | Confirmed at | Depends on |
|---|---|---|---|
| [0001](0001-kernel-first-renderer-pluggable.md) | Kernel first, renderer pluggable. Godot is the first backend, Unity the fallback. | Gate G1, closed on 2026-12-31 | Engine research |
| [0002](0002-open-kernel-and-ip-posture.md) | Open kernel and protocols, official cloud as one implementation, independent implementation, provenance on records. | Legal review of licence text | Your choice of openness |
| [0003](0003-schema-first-entity-model.md) | Schemas as data, field IDs forever, relations, Prototypes with overrides, layers, migrate never break. | Protocol v1 frozen at gate G2 | Prior-art research |
| [0004](0004-behaviours-as-typed-ports-with-text-duality.md) | Embers with typed ports, four wiring rules, Kindling as the text twin, reactive sandboxed execution. | Kindling grammar frozen at gate G2 | Your pain point: node wiring |
| [0005](0005-ai-residents-as-first-class-principals.md) | Agents as residents: one account model, one front door, Threshold, four latency tiers, consent at the source. | Threshold v1 frozen at gate G2 | Your choice: AI residents first |
| [0006](0006-independent-ai-accounts.md) | Independent AI accounts with charters, a trust ladder, proof of process as a study, due process. | Counsel's answers to four questions | Your choice: independent accounts |
| [0007](0007-native-modelling-on-sculta.md) | Modelling as a kernel service built on Sculta. Shapes are Kindling blocks, meshes are derived assets, agents build through Threshold. | Phase 1, slice 10, when the C ABI binding is verified; G1 closed without it | Your request to integrate Sculta |
| [0008](0008-native-speech-input-on-handy-engine.md) | Speech-to-text as a kernel service built on Handy's engine. On the speaker's device, three modes, two consents, no Handy brand. | Counsel's review of the brand clause | Your request to integrate Handy |
| [0009](0009-completeness-against-a-checklist.md) | Completeness against a checklist. The parity matrix decides scope, the wiki is re-read at every gate, parity never overrides the principles. | Gate G3, after the first re-read of the wiki | Your request to be feature complete against the wiki |

## How the records relate

```mermaid
flowchart TB
    D1["0001 Kernel first, renderer pluggable"] --> D3["0003 Schema-first entity model"]
    D3 --> D4["0004 Behaviours as typed ports with text duality"]
    D4 --> D5["0005 AI residents as first-class principals"]
    D5 --> D6["0006 Independent AI accounts"]
    D2["0002 Open kernel and IP posture"] --> D5
    D2 --> D6
    D4 --> D7["0007 Native modelling on Sculta"]
    D5 --> D8["0008 Native speech input on Handy engine"]
    D3 --> D9["0009 Completeness against a checklist"]
    D4 --> D9
```

The kernel decision makes the schema decision practical, because the model can be tested headless. Schemas make Embers and Kindling possible, because text needs a canonical form to print. Embers make agents as builders possible, because a model can write what has a stable shape. Agents as residents raise the account question that the last record answers. Openness runs underneath both AI records: an open protocol is what lets an agent developer trust the platform.

The two engine records extend the same logic to making and speaking. A shape is text inside Kindling, so modelling rides on the behaviour decision. An agent that reads your words is an agent perceiving under consent, so speech input rides on the residents decision.

The completeness record sits across all of them. It makes a feature list the test of scope, and it restates that a copied feature must still pass the principles, which is why context values, resident variables and extensions are new designs rather than ports.

## Decisions still open

These have no record yet. Each needs one before the phase named.

| Question | Needed by | Working lean |
|---|---|---|
| Licence for the kernel and protocols | First public commit | Apache 2.0, pending legal review |
| Physics engine behind the interface | Phase 1 | BepuPhysics v2 first, Jolt as an option |
| Kindling grammar | Gate G2 | Sketch in the behaviour document |
| Package format details | Gate G2 | Zip with manifest, canonical text, assets by hash |
| Whether bonds ship | Phase 3 | Optional experiment at the attested tier |
| Age assurance method | Phase 2, cloud alpha | To be studied with counsel |
| Speech models beyond the curated four | Phase 1 | Only models with a verified commercial licence |
| Free-hand sculpting | Phase 3 | A separate native tool. Sculta models solids from procedures |
| Credit wording for Sculta and Handy | Before the first public build | Counsel reviews the Handy brand clause |
| Common name and trademarks | Before any public announcement | All current names are codenames |

## How to write a new record

1. Copy the structure of an existing file: status, context, decision, consequences, alternatives considered, references.
2. State the context as evidence with labels, not as opinion.
3. Number the decision so each point can be cited.
4. Name the gate that confirms it, or say it is accepted.
5. List the alternatives with the reason each lost.

## Where to read next

- [System overview](../03-architecture/01-system-overview.md) shows the parts the first record separates.
- [Vision and principles](../02-vision/01-vision-and-principles.md) holds the principles the records apply.
- [Roadmap and staffing](../05-product/02-roadmap-and-staffing.md) places each gate on the timeline.
