"""Build the documentation site of the C# samples.

Produces, in ``docs/output/`` (or ``--out DIR``):

  nur-sample-csharp.md  all articles in one Markdown file, for the viewer and for AI agents
  llms.txt              short manifest for LLM / agent discovery
  index.html            landing page, from docs/index.html (string.Template)
  viewer.html           Markdown viewer, copied from docs/viewer.html

Articles are docs/articles/guide/NN-name.md and docs/articles/samples/NN-name.md. To add one,
just add the file: it appears on the site in number order.

Usage:
  python scripts/build_docs.py            # check, then build
  python scripts/build_docs.py --check    # only check titles and links

Standard library only; needs Python 3.8+.
"""

import argparse
import hashlib
import html
import os
import posixpath
import re
import shutil
import string
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, "docs")
ARTICLES = os.path.join(DOCS, "articles")
GROUPS = (("guide", "Guide"), ("samples", "Samples"))
DOC_NAME = "nur-sample-csharp.md"
REPO = "https://github.com/NordicID/nur_sample_csharp"
PAGES = "https://nordicid.github.io/nur_sample_csharp"
API_DOCS = "https://nordicid.github.io/nurapi-md-docs"
INTRO = ("How to set up a development environment for NurApi, the Nordic ID .NET library for UHF RFID "
         "readers, and how the C# sample applications work.")

FENCE = re.compile(r"^\s*```")
HEADING = re.compile(r"^(#{1,6}) +(.+?)\s*$")
LINK = re.compile(r"\]\(([^)\s]+)\)")


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def slug(text):
    """GitHub-style heading anchor (also implemented in docs/viewer.html)."""
    return re.sub(r"[^\w\- ]", "", text.strip().lower().replace("`", "")).replace(" ", "-")


def prose(text):
    """Yield (line, is_prose); lines in fenced code blocks are not prose."""
    fenced = False
    for line in text.strip().split("\n"):
        fence = bool(FENCE.match(line))
        yield line, not (fenced or fence)
        fenced ^= fence


class Article:
    def __init__(self, path, text):
        self.path = path  # relative to docs/articles, with forward slashes
        self.text = text
        self.headings = [(len(m.group(1)), m.group(2)) for line, ok in prose(text) if ok
                         for m in [HEADING.match(line)] if m]
        self.title = self.headings[0][1] if self.headings else path
        self.anchors = [slug(title) for _, title in self.headings]
        body = re.split(r"\n\s*\n", text.strip())
        summary = " ".join(body[1].split()) if len(body) > 1 else ""
        self.summary = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", summary).replace("`", "")


def load_articles():
    groups = []
    for folder, title in GROUPS:
        path = os.path.join(ARTICLES, folder)
        names = sorted(n for n in os.listdir(path) if n.endswith(".md"))
        groups.append((title, [Article(folder + "/" + n, read(os.path.join(path, n))) for n in names]))
    return groups


def resolve(article, target, by_path):
    """Return (link in the combined document, problem) for a link of an article."""
    if re.match(r"[a-z]+:", target):
        source = re.match(re.escape(REPO) + r"/(?:blob|tree)/master/([^#?]+)", target)
        if source and not os.path.exists(os.path.join(ROOT, *source.group(1).split("/"))):
            return target, "file not in the repository"
        return target, None
    path, _, anchor = target.partition("#")
    path = posixpath.normpath(posixpath.join(posixpath.dirname(article.path), path)) if path else article.path
    if path not in by_path:
        return target, "no such article"
    found = by_path[path]
    if anchor and anchor not in found.anchors:
        return target, "no such heading"
    return "#" + (anchor or found.anchors[0]), None


def check(groups):
    problems, seen = [], {slug(title): "a section of the site" for title, _ in groups}
    by_path = {a.path: a for _, articles in groups for a in articles}
    for a in by_path.values():
        if not re.match(r"\w+/\d\d-[\w-]+\.md$", a.path):
            problems.append("%s: name must be like 01-name.md" % a.path)
        if not a.headings or a.headings[0][0] != 1 or [n for n, _ in a.headings].count(1) != 1:
            problems.append("%s: needs exactly one '# Title', as the first heading" % a.path)
        # The articles share one page of anchors, so a heading may be used only once.
        for anchor in a.anchors:
            if anchor in seen:
                problems.append("%s: heading #%s is already used in %s" % (a.path, anchor, seen[anchor]))
            seen[anchor] = a.path
        for line, ok in prose(a.text):
            for target in LINK.findall(line) if ok else ():
                problem = resolve(a, target, by_path)[1]
                if problem:
                    problems.append("%s: link %s: %s" % (a.path, target, problem))
    return problems


def render(article, by_path):
    """Article text for the combined document: headings two levels down, links as anchors."""
    out = []
    for line, ok in prose(article.text):
        if ok:
            if HEADING.match(line):
                line = "##" + line
            line = LINK.sub(lambda m: "](%s)" % resolve(article, m.group(1), by_path)[0], line)
        out.append(line)
    return "\n".join(out)


def build_doc(groups):
    by_path = {a.path: a for _, articles in groups for a in articles}
    parts = ["# NurApi C# Samples", INTRO,
             "Classes and methods are in the [NurApi C# API documentation](%s/). "
             "The source code is on [GitHub](%s)." % (API_DOCS, REPO)]
    for title, articles in groups:
        parts.append("## " + title)
        parts += [render(a, by_path) for a in articles]
    return "\n\n".join(parts) + "\n"


def build_llms(groups):
    lines = ["# NurApi C# Samples", "", "> " + INTRO, "", "## Docs", "",
             "- [All articles](%s/%s): %s" % (PAGES, DOC_NAME, ", ".join(
                 a.title for _, articles in groups for a in articles)),
             "- [NurApi C# API documentation](%s/llms.txt): classes, methods and guides" % API_DOCS,
             "- [Source code](%s)" % REPO]
    return "\n".join(lines) + "\n"


def build_index(groups, version):
    viewer = "viewer.html?v=" + version
    out = []
    for title, articles in groups:
        out.append('    <h2>%s</h2>\n    <div class="grid">' % html.escape(title))
        for a in articles:
            out.append('      <a class="card" href="%s#%s"><div class="card-title">%s</div>'
                       '<div class="card-text">%s</div></a>' % (
                           viewer, a.anchors[0], html.escape(a.title), html.escape(a.summary)))
        out.append("    </div>")
    return string.Template(read(os.path.join(DOCS, "index.html"))).substitute(
        articles="\n".join(out), viewer=viewer, doc=DOC_NAME, repo=REPO, pages=PAGES, api_docs=API_DOCS)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Build the documentation site of the C# samples.")
    parser.add_argument("--check", action="store_true", help="only check titles and links")
    parser.add_argument("--out", default=os.path.join(DOCS, "output"), help="output folder")
    args = parser.parse_args(argv)

    groups = load_articles()
    problems = check(groups)
    if problems:
        print("\n".join(problems), file=sys.stderr)
        return 1
    print("%d articles OK" % sum(len(articles) for _, articles in groups))
    if args.check:
        return 0

    os.makedirs(args.out, exist_ok=True)
    doc = build_doc(groups)
    write(os.path.join(args.out, DOC_NAME), doc)
    write(os.path.join(args.out, "llms.txt"), build_llms(groups))
    write(os.path.join(args.out, "index.html"),
          build_index(groups, hashlib.sha256(doc.encode("utf-8")).hexdigest()[:8]))
    shutil.copyfile(os.path.join(DOCS, "viewer.html"), os.path.join(args.out, "viewer.html"))
    print("Built " + args.out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
