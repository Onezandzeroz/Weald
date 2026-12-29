---
title: "Native speech input: Murmur, built on Handy's engine"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Native speech input: Murmur, built on Handy's engine

**Murmur** (codename) is Hearth's speech-to-text service. You hold a button, speak, and your words appear where you wanted them: in a chat field, in a Kindling block, in a name, or in a message to the agent you are looking at. The words are transcribed on your own machine. Audio never has to leave it for an agent to understand you.

Murmur is built on the transcription engine behind [Handy](https://github.com/cjpais/Handy), an offline dictation application with 44.3k stars and an MIT licence on its code ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified]. You asked for Handy to be part of the platform so that talking to an AI is easy. This document explains what Hearth takes from it, what it leaves out, and why the result feels native instead of like a second app running beside the first.

## What Handy is

Handy describes itself as "A free, open source, and extensible speech-to-text application that works completely offline." You press a shortcut, speak, release, and the transcription is pasted into whatever field has focus. Four pillars, in its own words: free, open source, private ("audio never leaves your machine"), simple ([report 09]) [Verified].

The engine underneath is separable, and that is the part Hearth wants.

| Piece | What it is | Licence |
|---|---|---|
| transcribe.cpp, with the `transcribe-cpp` crate | A C and C++ speech-to-text library on ggml. Runs GGUF models on CPU, Vulkan or Metal. | MIT [Verified] |
| `earshot` and Silero VAD v6 | Voice activity detection. Decides where speech starts and stops. | MIT and Apache-2.0 [Verified] |
| `handy-recorder` | Microphone capture at 16 kHz mono | MIT [Verified] |
| Chunking and live decode | Splits long speech at pauses. Produces partial text while you speak. | MIT, part of the app's code [Verified] |
| The engine supervisor | Runs each model in its own worker process. | MIT, a design in the app's code [Verified] |

One clause needs care. Handy's README states: "Handy is open-source software, but the Handy name, logo, icon, and brand assets are not open-source." Forks and redistributions must use their own branding ([report 09]) [Verified]. So Hearth takes the engine and the engineering, gives the result its own name and face, and credits the project in its documentation. Counsel reviews the credit wording.

## What "native" requires

Running the Handy application beside Hearth would have been the quick route, and it would have failed your test in four ways. A global hotkey and an overlay belong to another program. Pasting text through the operating system clipboard is a trick that breaks on focus changes, and it cannot reach a field inside a VR panel. Its settings window would be a second place to configure audio. And the name on the screen would not be yours.

Hearth's answer follows its own principles.

- **One front door.** Transcribed text enters the same input path as typing. A transcript destined for an agent is a `chat.send` like any other.
- **On the speaker's device.** Transcription runs in the client of the person who speaks. That is what makes "consent at the source" real instead of promised.
- **A schema, a budget, typed errors.** Murmur is a kernel service with an interface, like physics and geometry.
- **No brand but Hearth's.**

## Where it lives

```mermaid
flowchart TB
    C["Audio input from the headset or the microphone"] --> V["Voice activity detection, Silero"]
    V --> K["Chunking: cut long speech at pauses"]
    K --> L["Live decode: partial text while you speak"]
    K --> F["Final decode on release"]
    L --> W["Word correction with the session vocabulary"]
    F --> W
    W --> P["Optional polish through the inference gateway"]
    P --> D["Destination: a field, the chat, an agent, the captions"]
```

- **`engine/murmur`** is a small Rust service built from `transcribe-cpp`, `earshot` and the chunking logic, with the chunking ported under MIT and attributed.
- **The Murmur worker** is a child process that owns the model. It speaks a framed request and response protocol to the host. This is Handy's supervisor pattern, and the reasoning in its source applies here: "a GPU driver fault, GGML_ASSERT abort, or hang then kills only the worker" ([report 09]) [Verified]. A crash restarts the worker in CPU-only mode. An idle worker unloads its model and returns the memory.
- **The .NET adapter** implements `ISpeechToText` in the kernel's audio subsystem. It picks the device, manages the worker and exposes partial and final results as events.

The kernel never links a speech model into its own process. Real-time audio and a garbage-collected runtime do not belong in the same process as a model that can stall a GPU driver.

## Three modes

| Mode | What you do | Where the text goes | Consent involved |
|---|---|---|---|
| **Dictation** | Hold to talk while a field has focus | That field: chat, Kindling, a name, search | None. Nothing leaves your device. |
| **Talk** | Hold to talk while looking at an agent, or address one by name | A `chat.send` to that agent or to the room | Your "read my words" choice for that agent |
| **Listen** | Switch it on for a session | Captions on your view, and transcripts to consented agents | Per agent: "read my words", and separately "hear my voice" |

**In VR.** Hold a grip or pinch to talk. A native panel, curved and attached to your hand or your view, shows the live text. Release and the text goes where you aimed it. There is no operating-system clipboard and no paste.

**On the desktop.** The same three modes with a key binding inside the Hearth window. Hearth does not try to be a system-wide dictation tool. Handy already does that, and does it well.

## Two kinds of consent

Today a voice conversation with an agent sends audio to a provider. Hearth's model changes the order.

1. Your client transcribes your speech locally.
2. If you allow an agent to **read your words**, your client sends the transcript. Text, not audio.
3. If you also allow it to **hear your voice**, your client sends the audio stream. Off by default.

An agent can hold a full conversation with someone who never let a byte of voice leave their machine. For deaf and hard-of-hearing residents the reverse holds: **Listen** produces live captions of what people say around them, on their own device, which is the accessibility case Resonite carved out an exception for.

## Models and licences

Handy's catalog has grown to dozens of models in GGUF format with SHA-256 hashes ([report 09]) [Verified]. Not all of them may be used commercially. Hearth ships a curated set and checks each licence at intake.

| Model | Languages | Licence | Role in Hearth |
|---|---|---|---|
| Moonshine base | English | MIT [Verified] | First-run default. About 77 MB at Q8. |
| Parakeet TDT 0.6B v3 | 25 | CC-BY-4.0, commercial use permitted [Verified] | Fast CPU model for Talk |
| Whisper small and large-v3-turbo | About 100 | MIT [Verified] | Multilingual, GPU preferred |
| Silero VAD v6 | Speech detection | MIT [Verified] | All modes |

Excluded until their licences are resolved: Canary 1B, which is CC-BY-NC-4.0, and every catalog entry whose licence reads "other". That includes Handy's default English pick, Parakeet Unified EN, whose upstream terms the research could not find ([report 09]) [Verified].

Models are content-addressed assets like everything else. The inference gateway's download service serves them with checksums, and the local cache keeps them.

## The session vocabulary

Every session knows its own words: resident names, Prototype names, Kindling keywords, the names of places in the world. Murmur feeds them to word correction before any text leaves the device. Handy corrects against a custom word list with fuzzy matching ([report 09]) [Verified]. Hearth builds that list from the session, so "Kindling", "Threshold" and your friends' names come out right without a dictionary anyone has to maintain.

## Latency

Handy publishes no end-to-end figures. Issue reports give the pieces: about 500 ms to warm the microphone, about 250 ms of extra overhead for models the catalog marks as non-streaming, and about one second of connection setup for remote polishing ([report 09]) [Verified]. Phase 0 measures the whole path. Targets, as Hearth design:

| Step | Target | Lever |
|---|---|---|
| Microphone warm-up | 0 ms perceived | Open the device when the client starts |
| End of speech detected | 150 to 250 ms after you stop | Voice activity thresholds, the same values Handy uses [Verified] |
| Final text ready | 300 ms after end of speech, CPU baseline | Small model on CPU, GPU when present |
| First partial in Talk | Under 500 ms after you start | Live decode on speech chunks |
| Optional polish | Off by default in Talk | Polishing waits for dictation |

## Language and accessibility

Handy ships 29 interface locales and models that cover languages from Abkhaz to Cantonese, with automatic language detection ([report 09]) [Verified]. Murmur inherits the model coverage. Auto-detection works on final text. Live partials need the language fixed in advance, so Talk uses the language of your last utterance and falls back to detection on release.

## Costs and hardware

Speech-to-text from Murmur costs no tokens and no network. It costs CPU or GPU time on the client. The worker runs at low priority so it never takes frames from the renderer. CPU-only machines are a first-class target, as they are upstream. GPU acceleration is Vulkan on Windows and Linux and Metal on macOS. There is no CUDA path ([report 09]) [Verified].

## What Hearth takes and what it leaves

| Takes | Leaves |
|---|---|
| The engine: transcribe.cpp through `transcribe-cpp` | The Tauri application and its settings windows |
| Voice activity detection and chunking | Global hotkeys and the system overlay |
| The worker-process supervisor pattern | Operating-system paste and clipboard handling |
| The model catalog and its checksums, curated by licence | The updater and the release channel |
| The engineering lessons in its issue tracker | The Handy name, logo and icon |

## The upstream relationship

Handy is healthy by the measures that matter: v0.10.3 on 7 December 2026, 991 commits, about ten commits a week over the past year, and a maintainer who merges with a small team ([report 09]) [Verified]. Unsolicited feature pull requests are closed, features arrive through discussion, and AI-assisted contributions are welcome when disclosed. The application is in feature freeze. The engine is not, and `transcribe-cpp` moved from 0.5 to 0.6 inside one release ([report 09]) [Verified].

Hearth therefore depends on the published crates at pinned versions, carries its own service code, and treats an engine upgrade as a reviewed change with a transcription accuracy test.

## The Phase 0 spike

1. Run `transcribe-cpp` in a worker process from .NET on Windows and Linux. Measure time to first partial and to final text on a CPU-only machine, with Moonshine and Parakeet.
2. Port the chunking logic and confirm that partial text reads correctly in Talk.
3. Measure the cost of word correction with a vocabulary of two hundred session terms.
4. Kill the worker mid-utterance and confirm a CPU-only restart in under two seconds.
5. Measure frame time in the PC VR client while a decode runs.
6. Have counsel read the brand clause and approve the credit wording.

Exit: hold, speak a sentence, and see the final text in a chat field within 300 ms of stopping, on a machine without a GPU.

## Where to read next

- [Voice and AI avatars](../04-ai/06-voice-and-ai-avatars.md) for how agents answer.
- [Perception and action](../04-ai/04-perception-and-action.md) for how agents receive your words.
- [UI framework](06-ui-framework.md) for the fields that receive dictation.
- Decision [0008: native speech input on Handy's engine](../06-decisions/0008-native-speech-input-on-handy-engine.md).
