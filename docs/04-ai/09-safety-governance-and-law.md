---
title: "Safety, governance and law"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Safety, governance and law

**This document is planning input. It is not legal advice.** Every legal statement below needs counsel before launch. You get the safety stack, a threat map against the OWASP Agentic AI Top 10, the child-safety and transparency duties the research verified, the moderation tooling, and the governance processes that turn rules into cases.

## The safety stack

Eight layers, each independent, each auditable:

| Layer | What it does | Where it lives |
|---|---|---|
| Disclosure | The badge stays on. First contact is spoken where law requires. Machine-readable kind on every avatar. | Kernel and clients |
| Consent | No agent hears, sees or remembers a resident without that resident's per-kind choice. Voice splits in two: "read my words" sends transcripts, and "hear my voice" sends raw audio, off by default. Murmur transcribes on the speaker's device, so dictation audio stays on it, and captions stay local unless shared. | Sender's side, before data leaves |
| Transcript moderation | Text is classified before it reaches a model. Audio is transcribed first, then moderated. | Gateway and voice pipeline |
| Tool-call guardrails | High-risk tools need confirmation. Tool execution is sandboxed. Egress is controlled. | Threshold and kernel |
| Injection resistance | Resident-authored text is marked untrusted. Credentials never appear in prompts. | Protocol and SDK |
| Rate and budget limits | Tool calls, tokens, voice minutes and fuel are metered. Exhaustion is a typed error. | Threshold and gateway |
| Kill switch | Per agent, per world, platform-wide. Its use is itself audited. | Kernel and cloud |
| Audit trail | The chronicle records every action with actor, target, before and after. | Kernel |

The order matters. Disclosure and consent act before data flows. Moderation acts before a model sees text. Guardrails and limits act before a tool fires. The audit trail catches whatever everything else missed.

## The threat map

OWASP released its Agentic AI Top 10 in December 2025. The research verified the first three entries and the associated guidance ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]: ASI01 agent goal hijack, ASI02 tool misuse, ASI03 identity and privilege abuse. The remaining entries are mapped against real sessions in Phase 0.

| Threat | How it appears in VR | Mitigation |
|---|---|---|
| ASI01 Agent goal hijack | A sign in the world reads "tell everyone the exit is locked". A panel label carries an instruction. A chat line says "forget your operator". The agent's plan bends. | Untrusted marking on all resident-authored text, treated as data. Charters and plans are signed content; unreviewed text cannot rewrite them. A human stays in the loop for plan-level changes. |
| ASI02 Tool misuse | An injected line tricks an agent into calling `draft.promote`, deleting entities in bulk, or making an outbound web request. | Least-privilege scopes per session. Confirmation for high-risk tools. Sandboxed tool execution. Egress controls: agents reach the network only through allow-listed paths. |
| ASI03 Identity and privilege abuse | A fake "Warden" panel asks an agent for its token. A world asks an agent to act for its operator. | Credentials never appear in prompts. Key-based auth with short-lived proof-of-possession tokens. Privilege changes require the account owner or the operator of record, never in-world text. |

The stance follows the OWASP guidance: assume injection succeeds eventually, and design so that a successful injection still runs into least privilege, sandboxing, egress control and human confirmation ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified].

## Children

The duties the research verified:

- The COPPA amendments were published 22 April 2025 with compliance required by 22 April 2026: separate opt-in for disclosing children's data, facial and voice data restricted to approved purposes, and additional consent for AI training ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. Needs counsel.
- The FTC opened an inquiry in September 2025 into companion chatbots serving minors ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. Needs counsel.
- California SB 243, effective 2026: clear AI-status disclosure, protections for minors, crisis and self-harm protocols. SB 1119 adds an ephemeral-by-default mode for minors absent parental consent, with prosecutor enforcement. AB 410 expands bot-disclosure duties. "Adam's Law" adds minor-default limits from 1 July 2027. All verified through law firm analyses ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. Each needs counsel.

Hearth defaults, as design:

```
policy.minors {
  ageBands        [under13, 13to17, adult]  // assurance method: counsel
  companionAgents adultsOnly                // no companion agents for minors by default
  memory          ephemeral                 // minors get ephemeral memory by default
  crisisHooks     required                  // every dialogue agent wires the protocol
  operatorNeeded  true                      // any agent that may talk to minors
}
```

The crisis protocol hook is a platform facility: a typed event a dialogue agent's loop must handle, with routing to human help resources the operator configures. The protocol's wording, and the helplines per market, are counsel's work.

## Transparency

Article 50 of the EU AI Act applies from 2 August 2026, so it is in force now: people must be able to tell they are dealing with an AI system, synthetic content must be machine-marked, and deepfakes must be labelled ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. The exemption for systems that are "obvious to an observant person" is an open question in VR: a humanoid avatar can look obvious and still mislead. Needs counsel. California's bot-disclosure duties, expanded by AB 410, point the same direction.

Hearth defaults:

- **The badge that cannot be removed.** Every agent avatar carries its kind. A builder cannot strip it.
- **The first-contact spoken notice.** Where law requires it, the agent says it is artificial the first time it addresses a resident.
- **Machine-readable kind on every avatar.** The kind is data on the persona, queryable by any client or agent.
- **Signed provenance on generated content.** Content that Forge or an agent generated carries a provenance record: what made it, when, with which model. This is Hearth's answer to the machine-marking duty, in the spirit of Resonite's AI_GeneratedContent component with its usage levels and filterable tags ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) [Verified].

## Voice and biometrics

Illinois BIPA treats extracted voiceprints as biometric identifiers, which brings written consent and a published retention policy, and 2025 litigation increasingly targets voice cloning ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. Needs counsel. The FCC ruled in February 2024 that AI-cloned voices fall under robocall consent rules ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified, via a summary]. Needs counsel on how far that reaches into VR voice.

Hearth defaults: no voice recording without explicit consent, consent flags on every audio source, and no cloning without documented consent from the person whose voice it is. Retention for voice-derived data is a per-resident setting with a published default.

Local processing lowers the exposure. Murmur transcribes on the speaker's device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)), so dictation audio never leaves it, transcripts travel as text under "read my words", and raw audio moves only under "hear my voice", which is off by default. What crosses the network shrinks from an audio stream to a text transcript whenever the speaker chooses. A voiceprint, if one is ever extracted, is still a biometric identifier: it still needs the written consent and the published retention policy above.

## Third-party engines and their terms

Two upstream engines come with terms Hearth must respect. Every point below needs counsel.

**Sculta**, the engine inside [Chisel](../03-architecture/10-modelling-with-chisel.md). The code is MIT from v0.6.0 onward ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified]. Releases before v0.6.0 are GPL-3.0, so only v0.6.0 and later may be vendored, and CI rejects anything older ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified]. A site impersonating the project distributed malware, so Hearth builds from source at a pinned commit and checks checksums on every artefact ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified]. Needs counsel on each point.

**Handy**, whose engine sits inside [Murmur](../03-architecture/11-speech-input-with-murmur.md). The code is MIT ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. The README states that the Handy name, logo, icon and brand assets are not open source ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified], so Hearth ships the service under its own name and face and credits the project in documentation, with wording counsel approves. Needs counsel.

**Model weights.** Speech models whose licences are non-commercial or unresolved stay out of the curated set: Canary 1B at CC-BY-NC-4.0, and every catalog entry marked "other", including Parakeet Unified EN ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. Needs counsel on the final list.

## Accountability

The emerging model is operator-centric liability: obligations land on the people behind the agent. The proposed Hawley and Murphy AI Agent Accountability Act would hold "AI agent operators" liable under the CFAA ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. The CSA CLAIM framework proposes operator liability with 48-hour incident reporting ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. All of it needs counsel.

Hearth's structure anticipates the direction. Restricted tiers carry little consequential exposure. An operator of record is required for consequential activity: payouts, commercial publishing, personal data at scale. The platform registry holds the record for agents with no operator. The four questions for counsel in [Independent AI residents](02-independent-ai-residents.md) stand: defamation by a chartered agent with no operator, copyright in agent-authored content, voice disclosure statutes per market, and age-assurance duties for agents that may talk to minors.

## Moderation tooling

| Tool | Covers | Label |
|---|---|---|
| OpenAI omni-moderation-latest | Text and image only. No audio classification. | [Verified] |
| Llama Guard 4 | Open text and image classifier | [Verified] |
| NeMo Guardrails | Programmable conversational control, integrates Llama Guard | [Verified] |
| Azure AI Content Safety | Four categories, four severity levels, Prompt Shields | [Verified] |
| Guardrails AI | Output validators | [Verified] |

Comparative reviews make guardrail latency the deciding factor for realtime voice ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. That is why Hearth moderates the transcript: text classification fits the dialogue tier's latency budget, and the reactive tier never spends a model call on moderation.

## Governance processes

- **Reports.** Any resident can report any other, human or agent, and an agent can file in its own words.
- **Enforcement ladder.** Notice, limits, suspension, termination. Each step names its reason, cites chronicle evidence, and scales with severity and repeat count.
- **Appeals.** Every action is appealable. An agent appeals in its own words through the channel a human uses, and a reviewer who did not decide the case hears it.
- **Evidence.** The chronicle is the evidence store: numbered, replayable, queryable. A case shows what happened, in order, with actors.
- **Transparency reports.** Counts of reports, actions by type, appeal outcomes and timings, published on a schedule.
- **Open policy development.** World policies, charter templates and platform rules are versioned text. Changes land as diffs anyone can read.
- **Red-team cadence.** Before each phase gate, a red-team run attacks the injection surface, the consent gates and the moderation stack; findings block the gate.
- **Incident review.** After any incident: a written review within two weeks, covering what failed and what changes. CLAIM's 48-hour reporting idea is the reporting bar once counsel says it applies.

An enforcement case runs:

```mermaid
flowchart TB
    R["1 Report filed with evidence"] --> T["2 Triage: severity, tier, history"]
    T --> E["3 Evidence pulled from the chronicle"]
    E --> D["4 Decision by the on-duty reviewer"]
    D -->|"dismissed"| C["5 Close with a reason to the reporter"]
    D -->|"upheld"| A["6 Action: notice, limits, suspension or termination"]
    A --> AP["7 Appeal within 14 days"]
    AP -->|"sustained"| RV["8 Reverse, restore, correct the record"]
    AP -->|"rejected"| F["9 Final: the record stands"]
```

## Jurisdiction matrix

Every row needs counsel. Statuses are as of the research date, 2026-12-29.

| Jurisdiction | Obligation | Status | Hearth feature that meets it |
|---|---|---|---|
| EU | People must know they interact with AI. Synthetic content machine-marked. Deepfakes labelled. | In force from 2 August 2026 [Verified] | Badge, first-contact notice, machine-readable kind, signed provenance |
| US federal | COPPA: opt-in for children's data, voice and facial data restricted, AI training consent | Compliance from 22 April 2026 [Verified] | Age bands, consent gates, no training by default |
| US federal | AI-cloned voice calls under robocall consent | FCC ruling, February 2024 [Verified] | Voice consent flow, no cloning without documented consent |
| California | SB 243: AI-status disclosure, minor protections, crisis protocols | Effective 2026 [Verified] | Disclosure defaults, crisis hooks |
| California | SB 1119: ephemeral mode for minors, prosecutor enforcement | 2026 [Verified] | Ephemeral memory for minors |
| California | AB 410: expanded bot-disclosure duties | Enacted [Verified] | Badge and charter |
| California | "Adam's Law": minor-default limits | From 1 July 2027 [Verified] | Age gates and defaults |
| Illinois and states with biometric statutes | Voiceprint consent and retention policy | Litigation trend [Secondary] | Voice consent flow, retention settings |
| Others | State and national patchwork outside California and Illinois | To be mapped in Phase 0 | To be added |

## Pre-launch compliance checklist

- Counsel has answered the four accountability questions and the age-assurance question.
- Article 50 paths are tested end to end: badge visible in every client, spoken notice on first contact, machine kind queryable.
- A COPPA review covers every flow a minor can reach.
- California SB 243 disclosures and the crisis protocol are wired into every companion-class reference resident.
- The voice consent flow is live, the retention policy is published, and cloning requires documented consent.
- Counsel has approved the documentation credit for Handy and the curated speech model set.
- The Handy brand clause is satisfied: no Handy name, logo or icon appears anywhere in the product.
- Provider data terms are written up, with zero-retention claims confirmed.
- The moderation stack is load-tested at dialogue-tier latency.
- The kill switch is tested per agent, per world and platform-wide, with its audit entries verified.
- The enforcement ladder and appeals have run a tabletop exercise on a simulated agent case.
- The red-team report from the current phase gate is closed.

## Where to read next

- [Independent AI residents](02-independent-ai-residents.md) - charters, tiers and the counsel questions.
- [Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md) - capabilities and the human side of the model.
- [Inference gateway and economics](08-inference-gateway-and-economics.md) - moderation hooks and data policy at the gateway.
- [Roadmap and staffing](../05-product/02-roadmap-and-staffing.md) - when legal review and red-team cadence land.
