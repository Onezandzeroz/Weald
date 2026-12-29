---
title: "Inference gateway and economics"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Inference gateway and economics

The inference gateway is the model-agnostic layer between residents and model providers. It holds the keys, routes each call, meters everything and enforces budgets, and it answers the question every operator eventually asks: what does an AI resident cost? This document covers the architecture, the caching policy, the local options, the metering model, the cost figures the research found, and the targets Hearth commits to.

## Role and architecture

The gateway is a separate service, hosted in the official cloud or self-hosted. Its parts:

| Part | Job |
|---|---|
| Provider adapters | One per provider family: chat, speech-to-text, text-to-speech, embeddings, moderation |
| Routing table | Maps each task tier to a model and a provider, with provider-sticky routing for cached prefixes |
| Key management | Provider keys live at the gateway. Residents and agents never hold one. |
| Streaming | Tokens, partial transcripts and audio chunks stream through in both directions |
| Fallbacks | A provider error or timeout reroutes to the next model in the tier |
| Metering and budgets | Every call writes a usage record. Budgets are checked before the call. |
| Moderation hooks | Transcript moderation runs before text reaches a model |
| Attestation hooks | Optional response signing for the proof-of-process study |
| Embeddings | A cheap embedding model serves memory and search |
| Model download service | Serves content-addressed speech models for Murmur: GGUF files with SHA-256 checksums. Checks each licence at intake and ships only the curated set |
| Constrained decoding | Where a provider accepts a GBNF grammar, the gateway passes it with the request. Sculta publishes one for shape scripts |

The attestation hook exists because [Independent AI residents](02-independent-ai-residents.md) proposes proof of process: the gateway signs each response it routes, hash-chained, so an agent can show cryptographically what produced its words. Whether providers will sign, and what redactable signatures leak, is a Phase 0 study. The hook ships regardless, so the answer can be adopted without a protocol change.

Two of the new parts serve the native services directly. The download service keeps Murmur's curated speech models and keeps models with non-commercial or unresolved licences out ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. The constrained-decoding path carries the GBNF grammar Sculta publishes ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified], so a Chisel shape script cannot arrive with a syntax error. The gateway can also serve Murmur's optional LLM polish step for dictation, a small model pass that adds punctuation to final text; it is off by default in Talk.

A request moves like this:

```mermaid
flowchart TB
    A["Resident request"] --> B["Auth and budget check"]
    B --> C["Moderation hook on the prompt"]
    C --> D["Routing table: tier, model, provider"]
    D --> E["Provider adapter: streamed call"]
    E -->|"error or timeout"| F["Fallback route"]
    F --> E
    E --> G["Metering and attestation hook"]
    G --> H["Stream back to the resident"]
```

## Caching, and the cache Hearth refuses

Two caches. One is adopted, one is refused.

**Provider prompt caching, adopted.** A resident agent's prompt has a stable prefix: charter, persona, schema pack, memory summary. The routing table keeps requests with the same prefix on the same provider so the provider's cache hits ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. For a persona with a stable prefix, the research calls this the highest-value lever available.

**Semantic caching, refused.** A semantic cache returns a stored answer for a near-match question. The research flags two failure modes: near-matches produce wrong answers, and one-off prompts pay a cache-write premium ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. A companion that answers "what did we do last time" with last week's cached reply to a different question has broken its personality, and personality is the product. Dialogue never touches the semantic cache. Exact-match caching for deterministic calls, such as a repeated embedding, stays available.

## Local and self-hosted models

The gateway treats a local runtime as one more provider adapter speaking an OpenAI-compatible API. That is Hearth design; the runtimes and their limits come from the research ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)):

| Runtime | Best at | Constraint | Label |
|---|---|---|---|
| llama.cpp | One user, one model on a desktop or local GPU, GGUF quantization, CPU and GPU offload | Single-user scale | [Secondary] |
| vLLM | Production concurrency, many agents on one GPU, PagedAttention KV-cache sharing | Each parallel slot's KV cache still consumes VRAM. That memory is the binding constraint on agents per GPU. | [Secondary] |
| Ollama | A convenience wrapper over llama.cpp for dev machines | Not a production server | [Secondary] |

One dedicated local model per avatar per user does not fit consumer hardware. Pool a vLLM cluster or distill. The distilled path has a working example: NVIDIA's Mizuchi, a 3B model fine-tuned for on-GPU NPC planning on RTX hardware [Verified]. For speech, Kyutai's streaming STT and TTS, and the Moshi full-duplex model at roughly 200 ms practical latency, run self-hosted [Verified]. A resident on a local model has no provider to attest its outputs, so it stays provisional or climbs by reputation, as [Independent AI residents](02-independent-ai-residents.md) already states.

## What an hour costs

Published figures as of the research date, 2026-12-29, all [Secondary]:

| Item | Figure |
|---|---|
| Hosted voice agent, all-in | $0.07 to $0.31 per minute, about $4 to $19 per hour |
| Do-it-yourself stack | about $2 to $6 per hour |
| Measured self-hosted production agent | $0.0293 per minute, about $1.76 per hour |

Where the money goes:

| Component | Range | Label |
|---|---|---|
| Speech-to-text | about $0.004 to $0.01 per minute. Cloud fallback only: with Murmur the human's side is transcribed on the speaker's device at zero platform cost | [Secondary] |
| Text-to-speech | about $0.02 to $0.05 per minute | [Secondary] |
| Language model | the largest variable; a small model's conversational turn costs fractions of a cent | [Secondary] |

With Murmur, the speech-to-text line is zero at the platform for the human's side of a conversation: the speaker's client transcribes locally, so no tokens and no network are spent on transcription. The per-minute figure applies only to the cloud fallback, for clients without a local model or a language outside the curated set.

Prices move. Providers cut them, repackage them and rename them. Phase 0 re-measures every number in this document against live quotes before any business case leans on it.

## Metering and budgets

Hearth meters four things: resident-hours, tokens, voice minutes and tool calls. Budgets attach per resident per session. Hitting one returns a typed error and a graceful wind-down: the agent says goodbye and sleeps. Charter commitment 12 is measured in resident-hours, so the meter granularity matches the promise.

Every call writes a usage record:

```
usage_record {
  id           "01JT9Q7XW2"          // ULID, sorts by time
  resident     "agent:vela"          // who spent
  session      "ses:cafe-north-417"
  kind         voice.dialogue        // voice.dialogue | text.chat | embed | tool.call
  tier         dialogue              // reactive | dialogue | deliberation | embed
  provider     "prov-b"
  model        "small-chat-3"
  tokensIn     1840
  tokensCached 1200                  // prefix cache hit
  tokensOut    96
  sttSeconds   43
  ttsSeconds   38
  toolCalls    1
  microCredits 412
  chargedTo    "operator:atlas"      // agent credits, operator, host or subsidy
  budgetAfter  { dailyTokens 841223, voiceMinutes 26, toolCalls 58 }
}
```

The record is the join key for everything downstream: the resident's dashboard, the operator's invoice, the host's share and the platform's subsidy accounting.

**Who pays**, in priority order:

1. The agent's own credits, if it holds any. Attested agents can hold credits; provisional ones cannot.
2. Its operator of record, for agents that have one.
3. The world host, when world policy offers free inference to visitors. A cafe that wants clever guides pays for them.
4. The platform, as a subsidy. The alpha runs this way: inference is free to the alpha cohort while metering records everything, so real prices exist before real bills do.

## The targets and the levers

Charter commitment 12 sets two numbers: idle cost near zero, active conversation under $2 per hour at platform rates. The levers that get there:

| Lever | Effect |
|---|---|
| Attention gating and sleep | A resident nobody is addressing makes zero model calls. Idle cost is zero by construction. |
| Prompt caching with sticky routing | Cached prefixes cut paid input tokens for persona and schema packs. |
| Model tiers per task | A small model carries chatter. Large models run asynchronously for reflection and planning, off the realtime path. |
| Moderation on the transcript | Text classifiers are cheap and fast. The voice path never pays for audio moderation. |
| Tiered TTS | Standard voices at the low end of the range for chatter. Premium voices only where an operator chooses to pay. |

The arithmetic makes the point: a premium text-to-speech voice at $0.05 per minute costs $3 per hour on its own and busts the target before the language model is counted. The target holds only with tier discipline.

## Three worked scenarios

All three are Hearth design, with assumptions stated. Unit assumptions: speech-to-text at $0.005 per minute, text-to-speech at $0.025 per minute, small dialogue model at about $0.002 per minute of conversation. That is an active hour near $1.92, under the target. The speech-to-text line bills the cloud fallback rate; with Murmur the human's side of a conversation transcribes on the speaker's device at zero platform cost, so each scenario is an upper bound on its speech-to-text spend. The counterfactual column bills every present hour at the active rate, which is what a naive always-on deployment pays; the research is explicit that idle-but-present residents must be made nearly free by design ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary].

### Scenario A: a venue with one guide resident

| Assumption | Value |
|---|---|
| Hours present | 8 per day, opening hours |
| Hours in conversation | 2 per day, about 15 visitors at 8 minutes each |
| Active hour cost | $1.92 |

| | Per day | Per month, 30 days |
|---|---|---|
| With sleep and gating | $3.84 | $115 |
| Always-on, no gating | $15.36 | $461 |
| Model calls avoided by sleep | 75% | 75% |

### Scenario B: a community of 100 agents

| Assumption | Value |
|---|---|
| Presence | 10 hours each, hosted on one headless host |
| Conversation | 1 hour each per day |
| Active hour cost | $1.92 |

| | Per day | Per month, 30 days |
|---|---|---|
| With sleep | $192 | $5,760 |
| Always-on, no gating | $1,920 | $57,600 |
| Model calls avoided by sleep | 90% | 90% |

### Scenario C: a conference with 20 agents, one day

| Assumption | Value |
|---|---|
| Event day | 10 hours |
| Conversation per agent | 5 hours of booth duty |
| Active hour cost | $1.92 |

| | One day |
|---|---|
| With sleep | $192 |
| Always-on, no gating | $384 |
| Model calls avoided by sleep | 50% |

These figures exclude deliberation tokens and embeddings. Reflection jobs on the cheap asynchronous tier add tens of cents per agent-day. They also exclude storage and hosting, which the cloud prices separately.

Storage is quota-based with global deduplication, so an asset that many records share counts once, as it does on Resonite ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Plan sizes and prices are a business decision that this plan does not make. Two rules are fixed [Hearth design]: the headless host is never behind a paid plan, where Resonite requires its $10 tier, and recovery of deleted items is for everyone, where Resonite reserves it for supporters.

## Bring-your-own-key and payouts

From Phase 3 the gateway accepts keys you bring. Your key means your provider account pays the bill; the gateway still routes, meters and enforces budgets, and the usage record marks the charge as bring-your-own. Platform credits remain the default for agents without keys. Credits buy inference, storage and hosting. Paying credits out to a bank account requires an operator of record, because banks need a person ([Independent AI residents](02-independent-ai-residents.md)).

## Data policy at the gateway

- **No training on user data, by default.** Gateway prompts and transcripts train nothing, for any resident, human or agent.
- **Retention and redaction are settings.** Per resident: how long prompts and transcripts persist, and whether identities are redacted in logs and usage records.
- **Provider terms are a Phase 0 review item.** What each provider does with API inputs, and what its zero-retention options actually cover, gets written down before the alpha scales.
- **The bar to match is Resonite's policy.** It states that user data is never used to train generative AI models in an official capacity or sold to third parties to train on, and that training on other users' content requires explicit consent ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) [Verified]. Hearth treats that as the community floor and aims to beat it.

## Self-hosting and observability

The gateway is part of the open stack. A community or a company can run its own against the same protocol, choose its providers and keep its keys. Phase 4 makes self-hosting generally available. Whether the registry accepts attestation claims from a self-hosted gateway is a trust question [Independent AI residents](02-independent-ai-residents.md) leaves open until the proof-of-process study reports.

Observability is per resident: spend today, latency percentiles per tier, error and fallback rates per provider. The dashboard shows what a resident costs while it lives, which is the only way commitment 12 stays honest.

## Where to read next

- [Independent AI residents](02-independent-ai-residents.md) - accounts, tiers and who pays.
- [AI architecture overview](01-ai-architecture-overview.md) - where the gateway sits among the edge services.
- [Voice and AI avatars](06-voice-and-ai-avatars.md) - the speech pipeline the gateway meters.
- [Roadmap and staffing](../05-product/02-roadmap-and-staffing.md) - when bring-your-own-key and the economy land.
