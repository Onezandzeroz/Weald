---
title: "History and timeline: Neos VR and Resonite"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# History and timeline: Neos VR and Resonite

This document tells the story of the two platforms Hearth descends from: why they were built, who owned them, how they split, and how one of them shut its cloud down. You get every date with a source label, a comparison of the two business models, the governance record, and a short list of what the history teaches a successor. The deep detail lives in the research reports this document cites; labels follow their convention: [Verified] means the cited page was read, [Secondary] means community or press sources, [Inferred] means synthesis.

## Why the platforms exist

Neos VR came out of Tomáš "Frooxius" Mariančík's VR experiments, covered in tech press from 2016 [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). Solirax Ltd, a UK company with registration 09279564, released the game free on Steam on 4 May 2018 for Windows and later Linux, with a desktop mode included [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). Karel Hulec is Solirax's co-founder, CEO and person with significant control, notified in April 2016; Mariančík was the technical co-founder [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

The product thesis was creation. Neos called itself "the first metaverse built from within", and every part of the world was editable inside a headset by anyone present. Ryan Schultz's verdict, widely quoted, is that Neos is best thought of as "a creation engine first and foremost" [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). That thesis produced the engine and the community. It also produced a company structure in which the person who owned the company and the people who built the technology answered to different incentives. Resonite exists because that structure broke.

## Timeline

| Date | Event | Why it matters | Label |
|---|---|---|---|
| 2016 | Frooxius's early VR experiments are covered by Tom's Hardware | Shows Neos grew from years of engine work before the metaverse fad | [Secondary] |
| 4 May 2018 | Neos VR releases free on Steam, published by Solirax (UK company 09279564, CEO Karel Hulec, technical co-founder Frooxius) | The creation-first platform ships and starts collecting a builder community | [Verified] |
| 2019 to 2021 | Patreon funding whose supporters receive monthly NCR tokens plus cloud storage perks; about $1,600 per month in 2019, peaking near $18k per month; the whitepaper states "all earnings from the ICO and Patreon fund development of Neos and its community" | Funding is real but binds the platform to a token, which becomes the fault line | Whitepaper [Verified]; amounts [Secondary] |
| Late October 2021 | Valve forces removal of NCR token functionality from the Steam build (patch 2021.10.30.625, "Token removal ... at Valve's request") after the game is temporarily delisted | A funding choice made by the CEO collides with the store and with a community hostile to crypto | Patch note [Verified]; delisting and dispute [Secondary] |
| 10 November 2021 | Last Neos client patch, 2021.11.10.1253, a physics race-condition fix | Starts a feature freeze that lasts about eighteen months | [Verified] |
| About 2022 | The team founds Yellow Dog Man Studios s.r.o. while still employed at Solirax | The exit vehicle exists a year before the split becomes public | [Secondary] |
| 24 April 2023 | Frooxius resigns from Solirax and most of the team departs | The people who understood the engine leave it behind | [Secondary] |
| 13 July 2023 | Yellow Dog Man opens its Patreon under the Resonite name (development codenames "Solvent" and "Spaghett") | The successor starts funded by its future users | [Verified] |
| 22 September 2023 | The ex-team states it "no longer see[s] a path to successful reconciliation" | Confirms the split is permanent and about governance | [Verified] |
| 23 September 2023 | Resonite Steam page and website go live | Marketing begins | [Verified] |
| 6 October 2023 | Resonite launches in Steam Early Access with a Twitch stream, promising "No cryptocurrency. Ever." | Same engine lineage, new owner, explicit break with the old funding model | [Verified] |
| 7 October 2023 | The Neos Discord server is closed | The community's main meeting place disappears one day after the successor launches | [Secondary] |
| 8 November 2024 | Neos account migration closes | Resonite cuts off the bridge from the dead platform's accounts | [Verified] |
| 20 August 2025 | Solirax posts "Cloud Services Farewell": cloud services shut down and the game is delisted; "local play, LAN play, and VLAN play remain" | One company's decision switches off records and assets for everyone; a successor platform must survive it | [Verified] |
| 20 August 2025 | Resonite beta 2025.8.20.1298, the Splittening, moves FrooxEngine out of Unity onto its own .NET process | The same day shows one platform ending while the other re-architects | [Verified] |
| 11 and 24 December 2025 | Headless ARM support (2025-12-11), then a "massive RAM usage reduction" (2025-12-24) | Resonite keeps shipping; smaller and cheaper hosts follow the split | [Verified] |
| December 2026 | The Resonite wiki is active (main page edited 2026-12-04, MMC 2026 entries listed); no verified 2026 version numbers were retrieved | The successor is alive and working in 2026, though its release cadence is not documented in the sources found | Wiki activity [Verified]; versions not found |

Two events share 20 August 2025 by coincidence, and the coincidence is the whole story in one day: Neos's cloud dies while Resonite ships its biggest technical change in years.

```mermaid
flowchart TB
    A["Frooxius VR experiments 2016"] --> B["Neos VR release by Solirax 2018"]
    B --> C["Token removal and feature freeze 2021"]
    C --> D["Frooxius and team resign 2023"]
    D --> E["Resonite Early Access by Yellow Dog Man Studios 2023"]
    B --> F["Cloud shutdown with local play 2025"]
    E --> G["Splittening renderer split 2025"]
```

## Business models compared

| | Neos VR | Resonite |
|---|---|---|
| Revenue sources | Patreon whose supporters received monthly NCR tokens and storage perks; an ongoing Ethereum token mint described in the official whitepaper | Crowd funding tiers on Patreon and similar platforms |
| Outside capital | None documented. No VC round is recorded. A paid "Neos+" subscription: not found | None documented |
| Transparency | No public financials found | Quarterly financials published in "Resonite Recap" streams [Secondary]; Q3 2024 gross revenue $101,728 [Secondary]; Road to VR reported "over $25,000 per month" in August 2025 [Verified] |
| Coupling | Token investors and store policy pulled against users and developers | Storage quota ties income to the cloud, the service users actually depend on |
| Outcome | Freeze, split, cloud shutdown | Alive, shipping, smaller than the community that built Neos |

Sources: ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)), ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

Resonite's storage tiers are the pricing backbone [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)):

| Tier | Monthly | Storage | Extra |
|---|---|---|---|
| Base (free) | 0 | 1 GB | |
| Wanderer | $1, or $10 yearly | 5 GB | |
| Explorer | $5 | 25 GB | |
| Discoverer | $10 | 50 GB | Headless access |
| Pathfinder | $15 | 75 GB | |
| Trailblazer | $20 | 100 GB | Groups |
| Pioneer | $40 | 200 GB | |
| Builder | $75 | 500 GB | 2 headless |
| Crafter | $150 | 1 TB | |
| Artisan | $300 | 2 TB | |

The lesson inside the table: storage income is good income, and it is also the coupling that made the Neos shutdown lethal. A successor should sell storage and hosting, and should make records portable enough that a paying customer can leave with their content intact.

## Companies and people

| Name | Role | What the record shows | Label |
|---|---|---|---|
| Solirax Ltd | Operator of Neos VR | UK company 09279564; retained ownership of Neos after the split; posted the Cloud Services Farewell notice | Companies House [Verified]; retention [Verified] |
| Karel Hulec | Co-founder, CEO, person with significant control (notified April 2016) | Pinned the funding defence during the token dispute; still controls Neos | [Verified] |
| Tomáš "Frooxius" Mariančík | Creator and technical co-founder of Neos; lead of Resonite | Resigned 24 April 2023; built the Splittening architecture | [Verified] |
| Yellow Dog Man Studios s.r.o. | Developer of Resonite | Czech studio founded about 2022 by the departing team | Founding [Secondary]; operation [Verified] |
| Ryan Schultz | Independent chronicler | His posts documented the token dispute, the resignations and the Discord closure | [Secondary] |

## Governance lessons

**A funding token puts investors and users on opposite sides.** The NCR mint gave the CEO an income stream that depended on continued token promotion, and the community read the platform's direction through that lens. When Valve forced the token out of the Steam build, the CEO defended the funding model in a pinned post and the developer community hardened against it. The dispute never found a governance mechanism and ended in resignation. ([report 01](../07-appendix/research-reports/01-neos-vr-study.md))

**A creator and company split with no governance answer loses the platform.** For about eighteen months the codebase froze while the dispute ran. Nothing in the corporate structure bound Solirax to its own technical team or its community. The team could leave because nothing held them, and the platform could not follow them because the company owned everything: the name, the cloud, the accounts and the asset store. The community's only option was to start over, which cost them their inventory, their social graph and half their content.

**One company's cloud is a single point of failure.** On 20 August 2025 one company's decision removed records, assets and session listing for every Neos user at once. Local, LAN and VLAN play survived because the engine ran them. The volunteer Neos Archive project now preserves what the cloud dropped [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). The architecture was sound; the operations were not, and the architecture could not tell the difference.

**Community events are the durable asset.** Creator Jam, the Metaverse Maker Competition and UniFesta produced over a thousand worlds through what participants describe as a gifting economy, and Resonite carried "the same community or large core" forward [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). Worlds and code lived on servers; the community lived in events and habits, and that is what migrated intact.

## What Hearth takes from the history

- **Keep the creation-first premise.** The live, shared, editable world is what made these platforms matter. [Vision and principles](../02-vision/01-vision-and-principles.md) commits to it in the first section.
- **Open the kernel and the protocol.** The Neos shutdown succeeded because a closed stack met a single operator. Decision 0002, [Open kernel and IP posture](../06-decisions/0002-open-kernel-and-ip-posture.md), fixes the opposite posture before any code exists: open-source kernel and protocol, an official cloud that competes on service, self-hosted hosts as a first-class path.
- **No cryptocurrency, in any form.** This is a fixed decision, and the history is the reason. The token funded real work and still broke the platform.
- **Make content and hosts portable.** Records must be exportable, hosts must be runnable by anyone, and the cloud must be optional, so that no farewell notice can end a world.
- **Fund events like infrastructure.** Creator Jam and MMC built the corpus that made the platforms worth joining. Hearth budgets community events from the first year.
- **Build independently and legally.** FrooxEngine is closed source. Hearth is an independent implementation that copies no code and learns formats from public documentation and shipped metadata, as the [engine study](02-how-frooxengine-works.md) records.

## Where to read next

- [How FrooxEngine works](02-how-frooxengine-works.md) - the engine anatomy behind both platforms, from the data tree to the renderer split.
- [Vision and principles](../02-vision/01-vision-and-principles.md) - the commitments Hearth draws from this history.
- [Lessons learned](04-lessons-learned.md) - the Keep, Fix and Avoid tables with evidence labels.
