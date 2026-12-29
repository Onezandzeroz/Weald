---
title: "Voice and AI avatars"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Voice and AI avatars

This document defines the speech path between a human and an agent, the latency budget that separates a living resident from a lagging one, and the way an agent's face follows its voice. You get the stage-by-stage budget with targets, the pipeline options the research verified with their caveats, turn-taking and barge-in rules, lip-sync from TTS timing, voice consent and disclosure, moderation placement, transport, and the cost figures with the levers that control them. All research figures come from ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)).

## The latency budget

The budget is Hearth design. Research anchors sit beside each stage where they exist.

| Stage | Target | Notes and research anchors |
|---|---|---|
| Endpointing and turn detection | 200 ms after the last word | VAD reacts fastest and misfires most; semantic end-of-turn trades a little latency for accuracy; model-native detection is most accurate and provider-specific [Verified] |
| Speech-to-text partial latency | 300 ms after each word | Partials feed the reflex pack early and let the model speculate before end-of-turn |
| Language model time to first token | 250 to 450 ms | A small model for chatter keeps this low, and a cache-stable persona prefix keeps it cheap |
| Text-to-speech time to first audio | 200 ms | Streaming synthesis starts on the first sentence, with word timings attached |
| Network | 40 to 120 ms per hop | WebRTC to the SFU, then the gateway and the model add their own hops |
| Speech-to-text, local Murmur path | First partial under 500 ms after you start, final text within 300 ms of end of speech on a CPU-only machine | Hearth design, to be measured. End of speech is detected 150 to 250 ms after you stop, and the microphone opens when the client starts, so no warm-up is paid per turn. This row replaces the cloud round trip in the default path |

The median target is under one second from the end of the visitor's speech to first audio, which is the MVP acceptance figure. Stages overlap: the pipeline speculates on partial transcripts, and a speculative turn is discarded when the final disagrees, so the wall clock lands under the sum. For calibration, the research brackets the whole field: Moshi reaches about 160 ms theoretical and 200 ms practical in full duplex [Verified], Amazon Nova Sonic reports under 700 ms from end of user speech to first audio [Verified], and users of one commercial NPC stack report 4 to 6 seconds [Verified]. The last figure is the failure this budget exists to prevent.

## Pipeline options

| Option | What it is | Caveats from the research |
|---|---|---|
| OpenAI Realtime API | Speech-to-speech, GA August 2025 with gpt-realtime; WebRTC, WebSocket or SIP; remote MCP servers callable as tools [Verified] | Closed model on provider terms; the transcript arrives from the provider, so moderation timing moves with it |
| Gemini Live | Native-audio models over WebRTC and WebSocket [Verified] | Feature coverage diverges between transports, video frames work on WebSocket and are rejected on WebRTC; a documented bug class sends `turnComplete` mid-generation without an interrupted flag [Verified] and [Secondary] |
| LiveKit Agents | Open-source server-side voice participants; pipeline mode swaps each provider independently, realtime mode wires one provider end to end [Verified] | Its turn-detection guide ranks VAD, then semantic end-of-turn, then model-native detection by the responsiveness and accuracy trade [Verified] |
| Pipecat | Open Python framework, transport-agnostic: Daily WebRTC, a small WebRTC transport for peer connections, SIP, WebSockets, with per-transport VAD controllers [Verified] | You operate the assembled pipeline yourself |
| Moshi and Kyutai | Full duplex: parallel user and model audio streams, about 160 ms theoretical, 200 ms practical, with Kyutai streaming STT and TTS alongside [Verified] | The model owns turn-taking, which complicates barge-in control and moderation timing |
| Amazon Nova Sonic | Speech-to-speech over a bidirectional stream in Bedrock, under 700 ms [Verified] | Bound to Bedrock and its terms |

Hearth design takes the cascade as the default: streaming speech-to-text, a language model, text-to-speech with word or phoneme timing. The reasons are practical. The transcript exists at every turn, so moderation and memory both work on text. Viseme timing comes from the TTS stage for free. Providers swap independently, which is the LiveKit pipeline mode argument. Costs stay on the cheap end with small models. Speech-to-speech remains an option for expressive residents, performers and emotive companions, where sub-second latency and emotional range justify giving up transcript-first control. The MVP ships the cascade and may offer one speech-to-speech model in preview through the gateway.

## The human's side is local

The cascade's speech-to-text stage has a native default. Murmur (codename), Hearth's speech-to-text service, transcribes the human on their own device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)). Hearth design: this replaces cloud speech-to-text as the default for the human-to-agent direction. Cloud speech-to-text remains an option for clients without a local model and for languages outside the curated set.

Murmur is built on the engine behind Handy ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]: the `transcribe-cpp` crate over transcribe.cpp on ggml (MIT), voice activity detection through `earshot` and Silero VAD (MIT), microphone capture through `handy-recorder` (MIT), and chunking ported under MIT that produces partial text while you speak. The model runs in a child worker process that owns it: a crash falls back to a CPU-only restart, and an idle worker unloads its model. The kernel never links a speech model into its own process.

Three modes cover the directions speech can flow. **Dictation** fills any focused field, and nothing leaves the device. **Talk** sends the transcript to the agent you are looking at, as a chat message. **Listen** puts live captions on your view and sends transcripts to agents you have consented to. Two consents carry the privacy load: "read my words" sends transcripts, text only, and "hear my voice" sends raw audio, off by default. An agent can hold a full conversation with someone whose voice never leaves their machine.

The curated model set, each licence checked at intake ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]:

| Model | Languages | Licence | Role |
|---|---|---|---|
| Moonshine base | English | MIT | First-run default, about 77 MB at Q8 |
| Parakeet TDT 0.6B v3 | 25 | CC-BY-4.0 | Fast CPU model for Talk |
| Whisper small and large-v3-turbo | About 100 | MIT | Multilingual, GPU preferred |
| Silero VAD | Speech detection | MIT | All modes |

Excluded: Canary 1B at CC-BY-NC-4.0, and every catalog entry whose licence reads "other", including Parakeet Unified EN ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. Models are content-addressed assets that the inference gateway's download service serves with SHA-256 checksums. There is no Handy name, logo or icon in the product; the project is credited in documentation.

## Turn-taking and barge-in

Turn detection uses the ladder the LiveKit guide ranks [Verified]: VAD for raw voice activity, semantic end-of-turn for deciding that a thought is finished, model-native detection where the provider supplies it. Provider quirks are handled client-side, in the SDK, not in your agent code: the Gemini `turnComplete` quirk is the named example [Verified] and [Secondary]. The reflex pack adds the layer no provider offers: back-channel. While you speak, the agent nods on your beats and the reactive tier may drop a "mm-hm" without a model call. When you interrupt, voice activity flips the dialogue state to interrupted, synthesis cancels within one frame, and the reflex pack closes the mouth and shifts to a listening posture. Barge-in is a first-class path in the cascade; with speech-to-speech it depends on the model's own duplex handling, which is one more reason the cascade is the default.

## Lip-sync and face

The default path maps TTS timing to visemes on the client. The research verifies the timing sources: Amazon Polly returns viseme speech marks directly, Cartesia Sonic-3 returns phoneme-level and word timestamps, and ElevenLabs returns character-level timestamps [Verified]. Hearth's baseline target is the VRChat-style convention of 15 viseme blendshapes, which remains the lingua franca for VR avatars and is what imported avatars already carry [Verified]. Word or phoneme timings map onto those 15 shapes in the client, so the animation cost stays off the network. The reflex pack fills everything between words: blinks, micro-saccades, brow, breathing, and a closed mouth at rest, with jaw-flap from audio amplitude as the fallback when no timing arrives. For premium rigs, NVIDIA's Audio2Face-3D streams 30 fps of ARKit-52 plus 3 tongue blendshapes from audio, and NVIDIA open-sourced the model on 24 September 2025 [Verified], so a flagship avatar can buy phoneme-quality lipsync without a per-seat licence.

## Voice identity, consent and disclosure

Hearth design: no agent speaks with a cloned voice unless the voice owner's consent is documented, checked at voice upload and referenced from the agent's charter. Voiceprints are biometric identifiers under Illinois' BIPA, which demands written consent and a retention policy and carries statutory damages, and 2025 litigation increasingly targets voice cloning [Secondary]. A voice is therefore treated as licensed content with a named owner, never as a style prompt.

Disclosure in voice is the first-contact notice. Where law requires it, the agent announces that it is artificial the first time it addresses a resident, spoken in its own voice, while the badge stays visible. EU AI Act Article 50 has applied since 2 August 2026, and California's SB 243 companion-chatbot law took effect in 2026 [Verified]. Worlds may require the notice everywhere. The SDK ships the notice as part of the reference residents, so a developer gets compliance without writing it.

## Moderation

Moderation runs on the transcript. OpenAI's omni-moderation classifies text and image only, audio is not classified [Verified], so every audio-first alternative would need transcription anyway. The cascade produces the transcript before the model sees it, which lets moderation and memory both act on text; speech-to-speech yields a transcript after the model has spoken, so its moderation is corrective. Either way the check is on text, which is cheap, lag-friendly and defensible.

## Transport

Remote agents connect over WebRTC through an SFU, the same fabric that carries human voice, because it matches what the realtime voice providers speak and it handles multi-party mixing. In-host agents, running inside a headless host with their residents, use the kernel audio bus directly: no network hop, local mixing, one consent gate. Avoid WebSocket-only transports for VR voice, since frame-loss behaviour differs across providers in ways that show up as stutters [Verified]. The agent's own audio output is a normal stream on the session's stream channel, spatialised by each listener like any other voice.

## Cost

The research figures are all [Secondary]: hosted voice agents run $0.07 to $0.31 per minute, about $4 to $19 per hour; a do-it-yourself stack lands around $2 to $6 per hour; one measured self-hosted production agent ran about $1.76 per hour. Components: speech-to-text around $0.004 to $0.01 per minute, text-to-speech around $0.02 to $0.05 per minute, and the language model the largest variable. With Murmur the speech-to-text line drops to zero for the human's side of a conversation: the speaker's client transcribes locally, so it costs zero tokens and no network, and the platform pays only client CPU or GPU time on the speaker's own machine. The per-minute figure applies only to the cloud fallback, for clients without a local model or a language outside the curated set. The levers, in order of value:

1. **Small models for chatter.** A small-model turn costs fractions of a cent, and most turns are chatter.
2. **Prompt caching on the stable persona prefix.** Cache hits need provider-sticky routing, and the persona prefix is the highest-value lever for an NPC [Verified].
3. **Idle sleep.** An idle resident makes zero model calls, which is charter commitment 12: idle near zero, active conversation under $2 per hour at platform rates.
4. **Stream early audio.** Starting synthesis on the first sentence hides model latency and keeps sessions short.

## Quality tiers

| Tier | Latency to first response | Cost | Use |
|---|---|---|---|
| Text chat only | 300 to 600 ms to first text, Hearth design | Fractions of a cent per turn with a small model [Secondary] | Quiet zones, accessibility, cheap companions |
| Voice cascade | Under 1,000 ms median, Hearth design | About $2 to $6 per hour do-it-yourself, $4 to $19 hosted [Secondary] | The default resident |
| Voice with speech-to-speech | 160 to 200 ms for Moshi-class full duplex [Verified], under 700 ms for Nova Sonic [Verified] | Inside the $0.07 to $0.31 per minute hosted band [Secondary] | Performers and emotive residents |

Both the text chat and the voice cascade tiers accept dictated input: Murmur turns held speech into text on the speaker's device, so a resident who never touches a keyboard can use either tier, and the dictated words enter the same path typed chat uses.

## A cascade turn with barge-in

```mermaid
sequenceDiagram
    participant H as Human
    participant S as SFU
    participant V as Voice pipeline
    participant M as Language model
    participant T as Text to speech
    H->>S: speaks
    S->>V: audio frames
    V->>V: partial transcript and voice activity
    V->>M: speculative turn on the partial
    H->>S: stops speaking
    V->>V: semantic end of turn
    V->>M: final transcript
    M-->>V: tokens stream
    V->>T: sentence one
    T-->>V: audio with word timings
    V->>S: play audio and visemes
    S-->>H: the avatar speaks
    H->>S: interrupts
    S->>V: new voice activity
    V->>T: cancel synthesis
    V->>M: cancel the turn
    V->>M: new partial transcript
```

## Where to read next

- [Perception and action](04-perception-and-action.md) - transcripts, speaking state and the consent flags that decide who appears.
- [Agent runtime and memory](05-agent-runtime-and-memory.md) - the dialogue tier and its state machine inside the loop.
- [Avatar and embodiment](../03-architecture/07-avatar-and-embodiment.md) - the rig, visemes and expressions the reflex pack drives.
- [Research report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md) - the verified source behind every figure in this page.
