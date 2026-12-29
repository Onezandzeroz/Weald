#!/usr/bin/env python3
"""Build the Hearth planning PDFs from the Markdown sources.

Each volume in assets/volumes.json is a list of Markdown documents. This script
joins them into one Pandoc input, renders HTML through assets/template.html,
prints it to PDF with a headless Chromium browser (Edge or Chrome), stamps page
numbers, and runs a few checks on the result.

Run with an interpreter that has reportlab and pypdf for the page stamps.
On this machine that is Python 3.10:

    py -3.10 docs/tools/build_pdfs.py                 # every volume
    py -3.10 docs/tools/build_pdfs.py 03-ai-residents # one volume
    py -3.10 docs/tools/build_pdfs.py --list          # show volumes
    py -3.10 docs/tools/build_pdfs.py --no-stamp      # skip page numbers

Requirements: pandoc 3.x, Edge or Chrome, poppler (pdfinfo, pdftotext).
"""

import argparse
import datetime
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

DOCS = Path(__file__).resolve().parents[1]
ASSETS = DOCS / "assets"
BUILD = DOCS / "pdf" / ".build"
OUT = DOCS / "pdf"
VOLUMES = ASSETS / "volumes.json"

BROWSERS = [
    Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe"),
    Path(r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"),
]

PANDOC_FROM = "markdown-yaml_metadata_block-implicit_figures-smart-subscript-superscript-raw_tex+raw_html"

FRONT_MATTER = re.compile(r"\A---\s*\n(.*?)\n---\s*\n", re.S)


def read_front_matter(text):
    """Return (metadata dict, body) for a Markdown file with YAML front matter."""
    match = FRONT_MATTER.match(text)
    if not match:
        return {}, text
    meta = {}
    for line in match.group(1).splitlines():
        if ":" not in line or line.lstrip().startswith("#"):
            continue
        key, value = line.split(":", 1)
        meta[key.strip()] = value.strip().strip('"').strip("'")
    return meta, text[match.end():]


def slugify(title):
    slug = re.sub(r"[^a-z0-9]+", "-", title.lower()).strip("-")
    return slug[:60] or "doc"


def document_markdown(path, first):
    """One document as a fenced Div with a visible title and metadata line."""
    meta, body = read_front_matter(path.read_text(encoding="utf-8"))
    title = meta.get("title") or path.stem
    # The source repeats the title as its first heading. Drop it; the div supplies the heading.
    body = re.sub(r"\A\s*#\s+" + re.escape(title) + r"\s*\n", "", body, count=1)
    classes = ".doc .first" if first else ".doc"
    status = meta.get("status", "draft")
    version = meta.get("version", "0.1")
    updated = meta.get("updated", "")
    note = f"Status: {status}. Version: {version}. Updated: {updated}." if updated else f"Status: {status}."
    return (
        f"::: {{{classes}}}\n"
        f"# {title} {{#{slugify(title)} .doc-title}}\n"
        f"::: {{.docmeta}}\n{note}\n:::\n\n"
        f"{body.strip()}\n"
        f":::\n"
    )


def find_browser():
    for candidate in BROWSERS:
        if candidate.exists():
            return candidate
    for name in ("msedge", "chrome", "chromium", "chromium-browser"):
        found = shutil.which(name)
        if found:
            return Path(found)
    return None


def run(cmd, **kwargs):
    result = subprocess.run(cmd, capture_output=True, text=True, **kwargs)
    if result.returncode != 0:
        raise RuntimeError(f"Command failed ({result.returncode}): {' '.join(map(str, cmd))}\n{result.stderr[-2000:]}")
    return result.stdout


def stamp_pages(raw_pdf, out_pdf, footer_left, title):
    """Add a footer and PDF metadata. Requires reportlab and pypdf."""
    try:
        from io import BytesIO

        from pypdf import PdfReader, PdfWriter
        from reportlab.lib.pagesizes import A4
        from reportlab.pdfgen.canvas import Canvas
    except ImportError as exc:
        return False, f"page stamps skipped, missing {exc.name}"
    reader = PdfReader(str(raw_pdf))
    total = len(reader.pages)
    writer = PdfWriter()
    for number, page in enumerate(reader.pages, start=1):
        if number > 1:
            buffer = BytesIO()
            canvas = Canvas(buffer, pagesize=A4)
            canvas.setFont("Helvetica", 8)
            canvas.setFillColorRGB(0.45, 0.42, 0.40)
            canvas.drawString(48, 28, footer_left)
            canvas.drawRightString(A4[0] - 48, 28, f"Page {number} of {total}")
            canvas.save()
            buffer.seek(0)
            page.merge_page(PdfReader(buffer).pages[0])
        writer.add_page(page)
    writer.add_metadata({"/Title": title, "/Author": "Hearth planning documents", "/Creator": "pandoc, headless Chromium, build_pdfs.py"})
    with open(out_pdf, "wb") as handle:
        writer.write(handle)
    return True, f"{total} pages, stamped"


def build_volume(volume, stamp=True):
    missing = [name for name in volume["files"] if not (DOCS / name).exists()]
    files = [DOCS / name for name in volume["files"] if (DOCS / name).exists()]
    if not files:
        print(f"[{volume['id']}] no source files yet, skipped")
        return True
    for name in missing:
        print(f"[{volume['id']}] not written yet: {name}")

    BUILD.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    stem = BUILD / volume["id"]
    today = datetime.date.today()

    source = "\n\n".join(document_markdown(path, index == 0) for index, path in enumerate(files))
    stem.with_suffix(".md").write_text(source, encoding="utf-8", newline="\n")

    meta = {
        "title": volume["title"],
        "subtitle": volume["subtitle"],
        "date": today.strftime("%d %B %Y"),
        "version": "0.1",
        "status": "Draft",
        "covernote": volume["covernote"],
    }
    stem.with_suffix(".meta.json").write_text(json.dumps(meta, indent=2), encoding="utf-8")

    html = stem.with_suffix(".html")
    run([
        "pandoc", str(stem.with_suffix(".md")),
        "-f", PANDOC_FROM, "-t", "html5",
        "--standalone", "--template", str(ASSETS / "template.html"),
        "--columns", "1000",
        "--toc", "--toc-depth", "2",
        "--lua-filter", str(ASSETS / "mermaid.lua"),
        "--lua-filter", str(ASSETS / "links.lua"),
        "--metadata-file", str(stem.with_suffix(".meta.json")),
        "-o", str(html),
    ])

    browser = find_browser()
    if not browser:
        raise SystemExit("No Edge or Chrome found. Set a browser path in BROWSERS.")
    raw_pdf = stem.with_suffix(".raw.pdf")
    if raw_pdf.exists():
        raw_pdf.unlink()
    with tempfile.TemporaryDirectory(prefix="hearth-pdf-") as profile:
        run([
            str(browser),
            "--headless=new",
            "--disable-gpu",
            "--no-first-run",
            "--no-default-browser-check",
            "--disable-extensions",
            "--disable-background-networking",
            "--run-all-compositor-stages-before-draw",
            "--virtual-time-budget=20000",
            "--no-pdf-header-footer",
            f"--user-data-dir={profile}",
            f"--print-to-pdf={raw_pdf}",
            html.resolve().as_uri(),
        ], timeout=180)
    if not raw_pdf.exists():
        raise RuntimeError(f"Browser produced no PDF for {volume['id']}")

    out_pdf = OUT / f"{volume['output']}.pdf"
    try:
        if stamp:
            ok, message = stamp_pages(raw_pdf, out_pdf, f"Hearth  |  {volume['title']}  |  v0.1 draft", volume["title"])
            if not ok:
                shutil.copyfile(raw_pdf, out_pdf)
        else:
            shutil.copyfile(raw_pdf, out_pdf)
            message = "unstamped"
    except PermissionError:
        # A PDF open in a viewer refuses to be written on Windows.
        print(f"[{volume['id']}] LOCKED: {out_pdf.name} is open in another program. Close it and build this volume again.")
        return False

    # Checks
    info = run(["pdfinfo", str(out_pdf)])
    pages = re.search(r"Pages:\s+(\d+)", info)
    text = run(["pdftotext", "-layout", str(out_pdf), "-"])
    diagrams = source.count("```mermaid")
    problems = []
    if "Syntax error in text" in text:
        problems.append("a Mermaid diagram failed to parse")
    if "$if(" in text or "$body$" in text or "$endfor$" in text:
        problems.append("unrendered template variable")
    for path in files:
        meta_doc, _ = read_front_matter(path.read_text(encoding="utf-8"))
        title = meta_doc.get("title", path.stem)
        if title not in text:
            problems.append(f"title missing from PDF text: {title}")
    status = "OK" if not problems else "CHECK"
    print(f"[{volume['id']}] {status}: {pages.group(1) if pages else '?'} pages, {len(files)} documents, {diagrams} diagrams, {message}")
    for problem in problems:
        print(f"    - {problem}")
    return True


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("volumes", nargs="*", help="volume ids to build; default all")
    parser.add_argument("--no-stamp", action="store_true", help="skip page numbers")
    parser.add_argument("--list", action="store_true", help="list volumes and exit")
    args = parser.parse_args()

    volumes = json.loads(VOLUMES.read_text(encoding="utf-8"))
    if args.list:
        for volume in volumes:
            print(f"{volume['id']:28} {volume['output']}.pdf  ({len(volume['files'])} documents)")
        return
    chosen = [v for v in volumes if not args.volumes or v["id"] in args.volumes]
    unknown = set(args.volumes) - {v["id"] for v in volumes}
    if unknown:
        raise SystemExit(f"Unknown volume id(s): {', '.join(sorted(unknown))}. Use --list.")
    locked = [volume["id"] for volume in chosen if not build_volume(volume, stamp=not args.no_stamp)]
    if locked:
        raise SystemExit(f"Not written, output open in another program: {', '.join(locked)}")


if __name__ == "__main__":
    sys.exit(main())
