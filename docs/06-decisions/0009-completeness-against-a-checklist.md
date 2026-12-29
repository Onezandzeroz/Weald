---
title: "ADR 0009: Completeness against a checklist"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0009: Completeness against a checklist

**Status.** Proposed. Confirmed at gate G3, when the parity matrix has been re-read against the wiki and every row has a shipped phase or a stated reason.

## Context

You asked for two things on 2026-12-29. Hearth must be fully feature complete. And whenever a question arises about which features Hearth needs, the answer comes from comparison with the "Creation & technical" list of the Resonite wiki (https://wiki.resonite.com/Main_Page#Creation_&_technical).

Before this decision the plan proved depth, not breadth. It was strong on the kernel, behaviour, replication and agents, and silent on much of the surface Resonite documents: Resonite's dynamic and cloud variables, its collections, its bridges to other software, its plugins, its lack of custom shaders, video, its dash, homes, groups, storage tiers and a public API.

An inventory of the wiki settled how wide the gap was. Four readers pulled about 85 pages and 117 component pages through the wiki's API and wrote about 1,600 rows ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Grouped into 107 features, 25 were already covered, 15 were mentioned without a design, 48 were missing, 18 are answered with a different design and one is not carried ([parity matrix](../07-appendix/05-resonite-feature-parity.md)).

Without a checklist, completeness depends on who is in the room.

## Decision

1. **The parity matrix is the authority on scope.** Every feature the Resonite wiki documents has one row with a Hearth answer, a status and a phase. A row may say "different by design" or "not carried", and then gives the reason.
2. **The wiki is re-read through its API at every gate.** Someone diffs the page and category lists against report 10 and gives every new feature a row before the gate closes. Scripts fetch raw wikitext. Nobody scrapes the rendered pages.
3. **"Creation & technical" comes first.** The other sections of the Main Page follow it.
4. **Completeness is reported, not assumed, and it never delays the commitments.** Every row is core or tail. Core rows are the rows the MVP names, a commitment or an engine promise needs, or a journey passes through, and they hold the gates. The share of due core rows shipped is a published number in [Success metrics](../05-product/03-success-metrics.md). Tail rows may slip a phase and never hold a gate.
5. **Parity never overrides the principles.** A Resonite feature that conflicts with the eleven principles receives a Hearth design instead of a copy: typed context values for dynamic variables, resident-owned variables for cloud variables, sandboxed extensions for plugins, bridges with credentials and consent for three unauthenticated protocols.

## Consequences

- The plan grows by three documents and about sixty features. Most land in Phases 2 and 3, and forty-eight of the sixty-two rows in those phases are tail. Tail rows are scheduled but may slip, so Phases 2 and 3 close on their commitments even when the tail runs late. Organisations, splats, volumetric fog and the Linux client wait for Phase 4. Hearth is complete by the end of Phase 4, not at the MVP.
- A newcomer can answer "does Hearth have X" from one table, and can see when it lands.
- The matrix goes stale whenever the wiki changes and nobody re-reads it. The gate review is the guard, and the metric makes a stale matrix visible.
- Three designs in this round are larger than the paragraphs that introduced them: context values, resident variables and bridges. Each gets normative specifications in the phase named in its document.

## Alternatives considered

- **Build first, compare later.** Rejected. It is how the gap arose: the plan answered the questions that were asked and the rest stayed invisible.
- **Copy Resonite feature for feature.** Rejected. It copies the flaws the wiki documents itself: unauthenticated network nodes, raw DLL plugins that lock sessions, binding races in dynamic variables, a paywall on the headless host.
- **A checklist without phases.** Rejected. A row that nobody owns never ships.

## References

- [Feature parity matrix](../07-appendix/05-resonite-feature-parity.md)
- [Resonite feature inventory](../07-appendix/research-reports/10-resonite-feature-inventory.md), research report 10
- [Values, bridges and extensions](../03-architecture/12-values-bridges-and-extensions.md), [Materials, media and capture](../03-architecture/13-materials-media-and-capture.md), [The resident experience and platform services](../05-product/05-resident-experience-and-platform-services.md)
- [Roadmap and staffing](../05-product/02-roadmap-and-staffing.md)
