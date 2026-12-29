#!/usr/bin/env python3
"""Check the Hearth documentation set for structural problems.

    py -3.10 docs/tools/check_docs.py           # report, exit 1 on errors
    py -3.10 docs/tools/check_docs.py --words   # also list word counts

Checks:
  - every document has YAML front matter with the required keys
  - every relative Markdown link resolves to a file or folder
  - every document is listed in docs/README.md
  - every document (other than the index) is linked from at least one other document
  - no em dash character outside the verbatim research reports
  - diagrams use only flowchart, sequenceDiagram or gantt
"""

import argparse
import re
import sys
from pathlib import Path

DOCS = Path(__file__).resolve().parents[1]
REPORTS = DOCS / "07-appendix" / "research-reports"
VOLUMES = {"executive", "research", "vision", "architecture", "ai", "product", "decisions", "appendix"}
REQUIRED = ("title", "volume", "status", "version", "updated")
RELAXED = ("title", "status")
LINK = re.compile(r"\[[^\]]*\]\(([^)\s]+)\)")
FRONT_MATTER = re.compile(r"\A---\s*\n(.*?)\n---\s*\n", re.S)
FENCE = re.compile(r"```(\w+)")

errors, warnings, stats = [], [], {}


def front_matter(text):
    match = FRONT_MATTER.match(text)
    if not match:
        return None
    meta = {}
    for line in match.group(1).splitlines():
        if ":" in line and not line.lstrip().startswith("#"):
            key, value = line.split(":", 1)
            meta[key.strip()] = value.strip().strip('"').strip("'")
    return meta


def is_report(path):
    return REPORTS in path.parents


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--words", action="store_true", help="list word counts")
    args = parser.parse_args()

    files = sorted(p for p in DOCS.rglob("*.md") if "pdf" not in p.relative_to(DOCS).parts[:1] and ".build" not in p.parts)
    inbound = {p: 0 for p in files}

    for path in files:
        rel = path.relative_to(DOCS).as_posix()
        text = path.read_text(encoding="utf-8")
        meta = front_matter(text)

        needed = RELAXED if is_report(path) or path.name == "README.md" else REQUIRED
        if meta is None:
            errors.append(f"{rel}: no front matter")
        else:
            for key in needed:
                if key not in meta:
                    errors.append(f"{rel}: front matter missing '{key}'")
            if "volume" in meta and meta["volume"] not in VOLUMES:
                errors.append(f"{rel}: unknown volume '{meta['volume']}'")

        body = text[FRONT_MATTER.match(text).end():] if meta is not None else text
        words = len(re.findall(r"\w+", re.sub(r"```.*?```", "", body, flags=re.S)))
        stats[rel] = words

        for block in re.findall(r"```mermaid\n(.*?)```", text, flags=re.S):
            first = block.strip().splitlines()[0] if block.strip() else ""
            if not first.startswith(("flowchart", "sequenceDiagram", "gantt")):
                errors.append(f"{rel}: diagram type not in the allowed set: {first[:40]}")

        if not is_report(path) and "\u2014" in text:
            warnings.append(f"{rel}: {text.count(chr(0x2014))} em dash characters")

        for target in LINK.findall(text):
            if "://" in target or target.startswith(("mailto:", "#")):
                continue
            clean = target.split("#")[0]
            if not clean:
                continue
            resolved = (path.parent / clean).resolve()
            if not resolved.exists():
                errors.append(f"{rel}: broken link to {target}")
            elif resolved.suffix == ".md":
                inbound[resolved] = inbound.get(resolved, 0) + 1

    index = (DOCS / "README.md").read_text(encoding="utf-8") if (DOCS / "README.md").exists() else ""
    for path in files:
        rel = path.relative_to(DOCS).as_posix()
        if path.name == "README.md" and path.parent == DOCS:
            continue
        if rel not in index and rel.removesuffix("README.md").rstrip("/") not in index:
            warnings.append(f"{rel}: not listed in docs/README.md")
        if inbound.get(path, 0) == 0 and path.parent != DOCS:
            warnings.append(f"{rel}: no other document links to it")

    total = sum(stats.values())
    print(f"{len(files)} documents, about {total:,} words")
    for message in errors:
        print(f"ERROR   {message}")
    for message in warnings:
        print(f"warning {message}")
    if args.words:
        for rel, count in sorted(stats.items()):
            print(f"{count:6}  {rel}")
    print(f"{len(errors)} errors, {len(warnings)} warnings")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
