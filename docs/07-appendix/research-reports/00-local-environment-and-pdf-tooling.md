---
title: "Local environment and PDF tooling scan"
description: "Workspace contents, installed Neos VR, and Markdown-to-PDF tooling on the build machine"
type: research-report
status: verbatim
research_date: 2026-12-29
---

All investigation complete. Here is the structured report.

---

# PART A — Workspace and Context

## A1. Workspace tree: `C:\Users\Jesst\AIALL\RND\NeosVR\FightDeck`
**Completely EMPTY.** Zero files, zero subdirectories (verified with recursive `find` including hidden files). The planning docs would be started from scratch.

## A2. Sibling directories (one level, names only)
- `C:\Users\Jesst\AIALL\RND\NeosVR` → contains only `FightDeck` (the empty workspace).
- `C:\Users\Jesst\AIALL\RND` → Accounting, `Ai - Traning`, Cam Scanner, DevToolsAI, Fuck-Data-Brokers, House Family Trust, LeadGen, Marketplace, `NeosVR`, New folder, PID-Reg, PenTools, TokenPay, TrykhedForPårørende, XRPL-Wallet-Monitor, documents, `requirements.txt`, `upLook.py`
- `C:\Users\Jesst\AIALL` → AI-RAGs, Ai-Repositories, DataBase, DirCrawler, Directives, EnvioFiles, GPU-Unlock, Handy (WisperFlow alike), Herectic, KnowlageCollector, Labeling, LlamaGUFF, MaderiX (##Exciting##), Models, RND, SpiderAIBackend.tar, SpiderRnD, SpiderWebAI-BackUpdated, SpiderWebAI-Backend, Temp, WebApp's, WebTools, Websites, local-ai-packaged, n8n-stuff

Verdict: no sibling folder relates to Neos/Resonite/VR besides `NeosVR` itself. The surrounding workspace is heavily AI/agent-oriented (RAG, n8n, local-ai-packaged, LLM tooling) — consistent context for an AI-agent-driven social-VR project, but no prior Neos planning notes exist on disk here.

## A3. README/notes inside the workspace
None — the workspace is empty, so there is nothing describing a prior FightDeck concept.

## A4. Neos VR / Resonite installation status
- **Neos VR: INSTALLED** at `C:\Program Files (x86)\Steam\steamapps\common\NeosVR` (real install: DLLs, `Config.json`, `Libraries`, etc.).
- Steam library list (`steamapps\libraryfolders.vdf`) shows only ONE library: `C:\Program Files (x86)\Steam`. Drives D:, E:, F: do not exist, so no other SteamLibrary.
- Other VR titles present: Half-Life Alyx, SteamVR, The Lab, Dinosaur Safari VR.
- **Resonite: NOT found** anywhere (no folder in any steamapps\common).
- `%USERPROFILE%\AppData\LocalLow\Solirax\` → **EXISTS**, contains `NeosVR` (Neos has been launched; user data present).
- `%USERPROFILE%\AppData\LocalLow\Yellow Digit Media\` → **not found** (consistent with no Resonite).

---

# PART B — Markdown→PDF Tooling Table

Note: plan mode blocked direct execution of most binaries, so versions were derived from filesystem artifacts (install folders, `.shim` manifests, `dist-info` dirs) — all reliable, execution-free evidence.

| Tool | Available? | Version / Path |
|---|---|---|
| `python` | YES (3 interpreters) | PATH-first: `C:\Python313\python` — 3.13, **only pip installed**. Also `...\Programs\Python\Python310` and `Python311` |
| `py` | YES | `C:\WINDOWS\py` |
| pip pkgs | partial | Py310: **reportlab 4.4.2**, **pypdf 5.8.0**, pypdfium2 4.30.0, **markdown-it-py 3.0.0**. Py311: **Markdown 3.4.1**. Managed zcode-python 3.12.16: **pymupdf 2.2**, pymupdf4llm. Missing everywhere: mistune, weasyprint, md2pdf, playwright (py), pypandoc, fpdf, xhtml2pdf, pdfkit |
| `node` / `npm` | YES | `C:\Program Files\nodejs`; npm **10.9.2**. Global pkgs: only `@anthropic-ai`, `@musistudio/claude-code-router`, npm — **no md-to-pdf, mermaid-cli, puppeteer, playwright, markdown-pdf** |
| `pandoc` | YES — **3.13** | `C:\Users\Jesst\.zcode\preinstalled-tools\production\bin\pandoc.exe` (on PATH, shim → `tools\pandoc\versions\pandoc-3.13-win32-x64-r1`) |
| `dotnet` | runtime only | `C:\Program Files\dotnet\dotnet.exe` exists but **no `sdk\` folder** → zero SDKs |
| `rustc` / `cargo` | NO | not on PATH, no `~\.cargo`, no `~\.rustup` |
| `git` | YES | **2.50.1.windows.1** (`/mingw64/bin/git`) |
| `pdflatex` / `xelatex` / `tectonic` | NO | none on PATH; no MiKTeX or TeX Live folders anywhere → **pandoc's native LaTeX PDF route is unavailable** |
| LibreOffice | YES (2 copies) | System: `C:\Program Files\LibreOffice` — 25.x series, `soffice.exe` present (not on PATH). Managed: zcode **libreoffice-26.8.1** via `...\production\bin\zcode-soffice.exe` |
| `wkhtmltopdf` | NO | not found |
| Edge | YES | `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` — versions **159.0.4402.72 / 159.0.4402.78** present |
| Chrome | YES | `C:\Program Files\Google\Chrome\Application\chrome.exe` — **159.0.8154.113** |
| Playwright browsers | cached | `C:\Users\Jesst\AppData\Local\ms-playwright` has `chromium-1255` + `chromium_headless_shell-1255`, but the `playwright` npm module itself is NOT installed |
| Unity Hub / Editors | NO | no `C:\Program Files\Unity` |
| `code` (VS Code) | NO | not on PATH or standard dirs (Cursor editor exists instead: `...\Programs\cursor`) |
| `blender` | YES (not on PATH) | `C:\Program Files\Blender Foundation\Blender 3.0` |
| Fonts | rich | 933 fonts in `C:\Windows\Fonts` incl. CJK: `msyh.ttc` (Microsoft YaHei), `simsun.ttc`, `malgun.ttf`, `msgothic.ttc`, `mingliub.ttc`, `YuGoth*.ttc`, NotoSans family |
| Managed extras | YES | zcode preinstalled: **pandoc 3.13, poppler 26.10.0** (pdftotext/pdftoppm/pdfinfo/pdfimages), **qpdf 12.4.2**, LibreOffice 26.8.1, python 3.12.16 |

## PDF skill — `C:\Users\Jesst\.zcode\cli\plugins\cache\zcode-plugins-official\pdf\0.2.11\skills\pdf\`
`SKILL.md` (76.5 KB) routes four workflows: **Report** (ReportLab, structured docs), **Creative/Poster** (Playwright + Chromium HTML→PDF), **Academic** (Tectonic/LaTeX), **Process** (existing PDFs via pypdf/pikepdf/PyMuPDF/pdfplumber; Office→PDF via LibreOffice). Core deps: Python + reportlab, pypdf, PyMuPDF, pikepdf, pdfplumber + a CJK TrueType font; Playwright/Chromium and Tectonic are optional on-demand installs. Key rules: emoji content forces the HTML/Playwright route; CJK handled with registered fonts (Report) or Noto Sans SC (HTML); "local-font-first". Mermaid support: `html2pdf-next.js` has pre-render hooks that wait for/render **Mermaid and KaTeX** before printing. Other files: `scripts/` (html2pdf-next.js, html2poster.js, pdf.py CLI, cover_render.py, design_engine.py, pdf_qa.py, toc_validate.py, poster_validate.py, cover_validate.js, setup.sh), `briefs/` (report, creative, creative-flow, creative-fixed-canvas, poster, academic, process, process-advanced, resume), `configs/` (fonts, visual_framework, components), `typesetting/` (palette, typography, cover, charts, overflow, pagination, fill-engine, geometry, cover-backgrounds), `references/` (LaTeX resume templates), `env_setup/`.

## DOCX skill — `C:\Users\Jesst\.zcode\cli\plugins\cache\zcode-plugins-official\documents\0.2.10\skills\docx\`
Creates/edits Word docs via **docx-js** with 7 mandatory cover recipes (R1–R7), route files (create/edit/format/comment/read) and scene files (report, academic, contract, resume, exam, official, copywriting); QA via `postcheck.py`, TOC via `add_toc_placeholders.py`. **DOCX→PDF conversion runs through LibreOffice** using the unified launcher `zcode_libreoffice.py` (managed `zcode-soffice` 26.8.1 first, system `C:\Program Files\LibreOffice` fallback). Other files: `scripts/` (document.py, utilities.py, fix_footer_fields.py, postcheck.py, add_toc_placeholders.py, templates/), `routes/`, `scenes/`, `references/` (design-system, docx-js-core/advanced, ooxml, toc, math-formulas, chart-templates, common-rules, faq), `env_setup/`, `setup.sh`.

---

# Recommendation: 2 most viable Markdown→PDF pipelines

## 1. Zero-install: pandoc 3.13 → HTML → headless Chrome/Edge print (RECOMMENDED)
`pandoc` (already on PATH) converts MD→standalone HTML with a custom CSS file; then `chrome.exe --headless=new --print-to-pdf=out.pdf file.html` (or `msedge.exe`, same engine).
- Offline: fully offline, nothing to install (store `mermaid.min.js` locally once for diagrams).
- Styling: excellent — full CSS, `@page` rules, page headers/footers via Chrome print engine.
- Mermaid: works by inlining the mermaid JS bundle in the HTML (no mermaid-cli on machine; CDN use would need network).
- CJK/Unicode: best possible — Chrome uses Windows font fallback; YaHei/SimSun/Malgun/Yu Gothic/Noto all installed.

## 2. Best quality (one small install): the PDF skill's Playwright pipeline
Run the pdf skill's `html2pdf-next.js` (Playwright + pdf-lib) — it has built-in Mermaid/KaTeX rendering, overflow detection, font waiting, @page injection, PDF metadata/merge. Browsers are already downloaded (`ms-playwright\chromium-1255`); only `npm install -g playwright pdf-lib` is missing (one-time, modest download; can fall back to system Chrome via `PLAYWRIGHT_CHROMIUM_PATH`). Styling and CJK quality equal to pipeline 1, with stronger automation (QA via `pdf_qa.py`, covers via `cover_render.py`). Trade-off: requires a network install and skill setup (`env.check`/`env.fix` for reportlab/pypdf/pikepdf into managed zcode-python).

Also viable offline fallback: `pandoc MD→DOCX` + LibreOffice 26.8.1 (managed) `DOCX→PDF` — zero installs, but weaker CSS/typography control. Pandoc's direct `--pdf-engine` routes are all dead on this machine (no LaTeX, no weasyprint, no wkhtmltopdf).
