---
title: "ADR 0002: Open kernel and IP posture"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0002: Open kernel and IP posture

**Status.** Proposed. Licence text needs legal review before the first public commit.

## Context

Three facts shape this decision.

**Neos lost its cloud.** On 20 August 2025 Solirax announced "Cloud Services Farewell." Every world stored on the company's servers became unreachable from the platform. Local and LAN play survive, and the volunteer Neos Archive project preserves content. One company's decision removed the home of a community [Verified].

**Resonite is mostly closed, and wants to open.** "Most of FrooxEngine itself is not open source yet." The team lists code review, design review, communication and forks as the blockers and calls legal "not the primary reason." Its renderer bridge, ProtoFlux core VM, Elements libraries and ResoniteLink are MIT [Verified].

**FrooxEngine is closed.** No source licence exists to build on. The modding community works from shipped binaries under the EULA. Redistribution of the binaries is prohibited [Verified].

You chose an open kernel with an official cloud.

## Decision

1. **The kernel and the wire protocols are open-source.** Entity model, schema meta-schema, replication, persistence format, Threshold protocol and the presentation contract ship under a licence to be fixed by counsel. Apache 2.0 is the working preference for its patent grant.
2. **The official cloud is one implementation among many.** Identity, records, assets, discovery, the inference gateway and memory services run against published interfaces. Anyone can run a headless host or a gateway.
3. **Hearth is an independent implementation.** We learn from FrooxEngine's ideas and copy none of its code. Where Resonite publishes MIT code (Renderite, the ProtoFlux VM, Elements.Core), we may study it and may depend on it with attribution, after a licence review.
4. **No trademarks, assets or names from either platform.** Hearth, Ember, Spark, Kindling, Threshold, Forge, Commons and Studio are working codenames pending clearance.
5. **Hearth's names and conventions are its own.** No Neos or Resonite name, and no naming convention of theirs, names a Hearth feature, role, mode, gesture or default. Hearth's role ladder is Owner, Keeper, Maker, Warden, Visitor and Observer. Its private layer is the private space. Its world entries are Doors. A Hearth choice is justified on its merits, never as kept because users of another platform know it. Resonite's names appear only where a document describes Resonite.
6. **Records carry provenance.** Human made, AI assisted and AI generated are signed fields on content, in the spirit of Resonite's AI_GeneratedContent component and its `@` tags, and stronger because they cannot be omitted.
7. **Third-party engines follow the same posture.** Sculta is vendored at a pinned commit under MIT, v0.6.0 or later, and built from source. Handy's engine is used through its MIT crates, and its name and marks are not used. Model weights ship only with a verified commercial licence.

## Consequences

- A community can outlive the company. That is the point.
- Open protocols let agent developers build with confidence. Nobody has to reverse-engineer a bridge.
- Open source raises Resonite's listed costs in reverse: contributions need review, design consistency and a governance model. Phase 1 adds a maintainer role for this.
- Permissive licensing permits proprietary forks, including a competitor's hosted service. The official cloud competes on reliability, moderation and inference, not on lock-in.
- Provenance fields create a public good that Resonite built first: filters for AI-generated and AI-interacted content.
- Nobody can find a Neos or Resonite name on a Hearth menu, role or mode. The comparison documents name both platforms freely, because describing them is not taking from them.

## Alternatives considered

- **Closed source with an open protocol.** Protects the implementation, loses the community guarantee.
- **Copyleft kernel (GPL family).** Keeps forks open, deters some hosted services and partners. Can be layered on later for some components if needed.
- **Source-available.** Builds little trust and blocks self-hosting.
- **Staying closed until the design settles, as Resonite did.** Defensible for a small team. It delays the community benefit that the Neos ending showed matters.

## References

- [Vision and principles](../02-vision/01-vision-and-principles.md), principle 9
- [History and timeline](../01-research/01-history-and-timeline.md)
- [Primary-source extracts](../07-appendix/research-reports/07-primary-source-extracts.md), sections on open source and on open sourcing Resonite
- [Resonite study](../07-appendix/research-reports/02-resonite-study-and-landscape.md), section D
