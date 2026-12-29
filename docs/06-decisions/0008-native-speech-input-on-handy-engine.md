---
title: "ADR 0008: native speech input on Handy's engine"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0008: native speech input on Handy's engine

**Status.** Proposed. Counsel reviews the brand clause and the credit wording before the first public build.

## Context

Talking to an agent in VR today means one of two things. You type into a panel with a pointer, which is slow and breaks presence. Or your voice goes to a cloud speech provider, is transcribed there, and the text reaches the agent. The second route costs money per minute, adds a network round trip, and sends your voice to a third party before any consent model gets a say.

You asked for [Handy](https://github.com/cjpais/Handy) to be part of the platform so that communicating with an AI is easy. Handy is "a free, open source, and extensible speech-to-text application that works completely offline," with 44.3k stars and MIT code ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. Under the application sits a separable engine: transcribe.cpp through the `transcribe-cpp` crate (MIT), voice activity detection through `earshot` and Silero (MIT), capture through `handy-recorder` (MIT), and a chunking design that produces partial text while you speak ([report 09]) [Verified]. Its most valuable idea is architectural: each model runs in its own worker process, so "a GPU driver fault, GGML_ASSERT abort, or hang then kills only the worker" ([report 09]) [Verified].

Two cautions came with the study. The README states that "the Handy name, logo, icon, and brand assets are not open-source," and forks must use their own branding ([report 09]) [Verified]. And several models in its catalog carry licences that either forbid commercial use or could not be resolved, including its default English pick ([report 09]) [Verified].

## Decision

1. **Speech-to-text is a kernel service**, named Murmur as a working codename, built on Handy's engine. It implements `ISpeechToText` in the audio subsystem.
2. **It runs on the speaker's device.** Dictation, talk and listening all transcribe locally. Audio leaves the device only under a separate consent.
3. **Three native modes.** Dictation into any field. Talk to the agent you look at. Listen for captions and for consented agents.
4. **Two consents.** "Read my words" sends transcripts. "Hear my voice" sends audio and is off by default.
5. **The worker-process pattern is adopted.** A child process owns the model, falls back to CPU after a crash, and unloads when idle. The kernel never links a model into its own process.
6. **A curated model set.** Whisper (MIT), Parakeet TDT v3 (CC-BY-4.0), Moonshine English (MIT), Silero VAD (MIT). Models with non-commercial or unresolved licences stay out until resolved.
7. **No Handy brand in the product.** Hearth's own name and interface. A credit in the documentation, with wording approved by counsel.
8. **Dependencies are pinned crates.** An engine upgrade is a reviewed change with an accuracy test.

## Consequences

- A conversation with an agent costs no speech tokens and waits on no network for the human's side. Latency targets become measurable on the client.
- "Consent at the source" gets stronger. A resident can talk to agents all evening without a byte of voice leaving their machine.
- Live captions come for deaf and hard-of-hearing residents from the same service.
- Speech models weigh from about 77 MB to a few gigabytes. First-run download and disk use need a policy.
- CPU load sits on the client. The worker runs at low priority, and Phase 0 measures frame time during a decode.
- Hearth does not become a system-wide dictation tool. That remains Handy's job.

## Alternatives considered

- **Run the Handy application beside Hearth.** Quick, and foreign by construction: another program's hotkey, overlay, clipboard paste and settings.
- **Cloud speech-to-text only.** Costs per minute, adds a round trip, and routes voice through a third party before consent.
- **A different engine**, such as sherpa-onnx with streaming models. A reasonable runner-up if Phase 0 finds the live partials insufficient. The interface `ISpeechToText` keeps the seat open.
- **Link the model into the kernel process.** Rejected for the reason Handy's own source gives: one GPU fault would take the session down.
- **Ship every model in the catalog.** Rejected on licence grounds until each entry is verified.

## References

- [Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)
- [Handy engineering study](../07-appendix/research-reports/09-handy-study.md)
- [Voice and AI avatars](../04-ai/06-voice-and-ai-avatars.md)
