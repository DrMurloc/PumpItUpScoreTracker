"""Find and remove code comments in a scope of the repo (the owner's 2026-11-23 ruling: the code carries no
comments; the specs and the Verifies traits are the record).

usage: python -I comments.py list  <repo> <scope file> <out.md>   every comment in scope, by file and line
       python -I comments.py strip <repo> <scope file>            remove them; prints what needs a second look
       python -I comments.py check <repo> <scope file>            exit 1 while a comment is left in scope

The scope file names repo-relative files or folders (a folder ends with /), one per line; # starts a note. Always
outside the scope: EF migrations (never edited), *.Designer.cs and *.g.cs, wwwroot/lib/, bin/ and obj/.

Kept everywhere: the /// docs that Swagger prints (ScoreTracker.Web's Controllers/, Dtos/ and Swagger/) and the ///
docs of the architecture tests, whose class docs are the ratchet map (CLAUDE.md). Everything else that the lexers
read as a comment goes: // and /// lines, /* */ blocks, Razor @* *@ and <!-- -->, in .cs, .razor, .cshtml, .css,
.scss and .js. C# and JS are lexed for strings, verbatim, raw and interpolated strings, char literals, template
literals and regex literals, so a "//" inside a string is never a comment. Razor: @code, @functions and @{ } blocks
are lexed as C#, <script> as JS, <style> as CSS, a Razor @* *@ counts inside each of those too (Razor reads one
anywhere in the file), and in markup a line whose text starts with // is a C# comment in a control block. The C# ratchet (CodeCarriesNoCommentsTests) reads with the same rules; keep the two in step.

A whole-line comment takes its line with it, and the blank line it leaves beside another blank line, an opening
brace, a closing brace or the file's edge goes too. A trailing comment takes the spaces before it. BOMs and line
endings are kept.
"""
import os
import re
import subprocess
import sys

KEEP_XMLDOC = ("ScoreTracker/ScoreTracker/Controllers/", "ScoreTracker/ScoreTracker/Dtos/",
               "ScoreTracker/ScoreTracker/Swagger/", "ScoreTracker/ScoreTracker.Tests/ArchitectureTests/")
EXTENSIONS = (".cs", ".razor", ".cshtml", ".css", ".scss", ".js")


def excluded(path):
    p = "/" + path.replace("\\", "/")
    return ("/Migrations/" in p or p.endswith((".Designer.cs", ".g.cs")) or "/wwwroot/lib/" in p
            or "/bin/" in p or "/obj/" in p)


def eol(text, i):
    j = text.find("\n", i)
    return len(text) if j < 0 else j


# ---------- C# ----------

def skip_cs_string(text, i):
    """i sits on a string's first character ($, @ or "); returns the index after the string, or None."""
    n = len(text)
    j = i
    dollars = 0
    while j < n and text[j] == "$":
        dollars += 1
        j += 1
    verbatim = False
    if j < n and text[j] == "@":
        verbatim = True
        j += 1
        while j < n and text[j] == "$":
            dollars += 1
            j += 1
    if j >= n or text[j] != '"':
        return None
    q = j
    while q < n and text[q] == '"':
        q += 1
    run = q - j
    if run >= 3 and not verbatim:
        fence = '"' * run
        end = text.find(fence, q)
        return n if end < 0 else end + run
    k = j + 1
    depth = 0
    interp = dollars > 0
    while k < n:
        ch = text[k]
        if verbatim:
            if ch == '"':
                if k + 1 < n and text[k + 1] == '"':
                    k += 2
                    continue
                if depth == 0:
                    return k + 1
        else:
            if ch == "\n" and depth == 0:
                return k
            if ch == "\\":
                k += 2
                continue
            if ch == '"' and depth == 0:
                return k + 1
        if interp:
            if ch == "{":
                if depth == 0 and k + 1 < n and text[k + 1] == "{":
                    k += 2
                    continue
                depth += 1
            elif ch == "}" and depth:
                depth -= 1
            elif ch == '"' and depth:
                inner = skip_cs_string(text, k)
                if inner:
                    k = inner
                    continue
        k += 1
    return n


def skip_char(text, i):
    end = text.find("'", i + 1, min(len(text), i + 10))
    if end < 0 or "\n" in text[i:end]:
        return i + 1
    if text[i + 1] == "\\" and end == i + 2:
        end = text.find("'", i + 3, min(len(text), i + 10))
        if end < 0:
            return i + 1
    return end + 1


def cs_scan(text, i=0, close_brace=False, razor=False):
    """Comment spans (start, end, kind) in C# from i. With close_brace, stops at the '}' that closes the brace
    already open before i and returns its index as the end. With razor (a code block inside a Razor file), a Razor
    comment @* *@ counts too, since Razor reads one anywhere in the file."""
    n = len(text)
    spans = []
    depth = 0
    while i < n:
        c = text[i]
        if razor and c == "@" and razor_comment_at(text, i, n):
            j = razor_comment_at(text, i, n)
            spans.append((i, j, "razor"))
            i = j
            continue
        if c == "/" and text.startswith("///", i) and not text.startswith("////", i):
            j = eol(text, i)
            spans.append((i, j, "xmldoc"))
            i = j
            continue
        if c == "/" and text.startswith("//", i):
            j = eol(text, i)
            spans.append((i, j, "line"))
            i = j
            continue
        if c == "/" and text.startswith("/*", i):
            j = text.find("*/", i + 2)
            j = n if j < 0 else j + 2
            spans.append((i, j, "block"))
            i = j
            continue
        if c in '"$@':
            end = skip_cs_string(text, i)
            if end:
                i = end
                continue
        if c == "'":
            i = skip_char(text, i)
            continue
        if close_brace:
            if c == "{":
                depth += 1
            elif c == "}":
                if depth == 0:
                    return spans, i
                depth -= 1
        i += 1
    return spans, n


# ---------- JS and CSS ----------

REGEX_BEFORE = set("(,=:[!&|?{};+-*%<>~^")
REGEX_KEYWORDS = ("return", "typeof", "case", "do", "else", "in", "of", "void", "yield", "await")


def js_regex_allowed(text, i):
    j = i - 1
    while j >= 0 and text[j] in " \t\r\n":
        j -= 1
    if j < 0:
        return True
    if text[j] in REGEX_BEFORE:
        return True
    m = re.search(r"([A-Za-z_$][\w$]*)$", text[:j + 1])
    return bool(m and m.group(1) in REGEX_KEYWORDS)


def razor_comment_at(text, i, n):
    """The end of a Razor comment @* *@ that starts at i, or None; it never runs past n."""
    if not text.startswith("@*", i):
        return None
    j = text.find("*@", i + 2, n)
    return n if j < 0 else j + 2


def js_scan(text, i=0, close_brace=False, razor=False):
    n = len(text)
    spans = []
    depth = 0
    while i < n:
        c = text[i]
        if razor and c == "@" and razor_comment_at(text, i, n):
            j = razor_comment_at(text, i, n)
            spans.append((i, j, "razor"))
            i = j
            continue
        if text.startswith("//", i):
            j = eol(text, i)
            spans.append((i, j, "line"))
            i = j
            continue
        if text.startswith("/*", i):
            j = text.find("*/", i + 2)
            j = n if j < 0 else j + 2
            spans.append((i, j, "block"))
            i = j
            continue
        if c in "\"'":
            k = i + 1
            while k < n and text[k] != c and text[k] != "\n":
                k += 2 if text[k] == "\\" else 1
            i = k + 1
            continue
        if c == "`":
            k = i + 1
            while k < n and text[k] != "`":
                if text[k] == "\\":
                    k += 2
                    continue
                if text.startswith("${", k):
                    inner, end = js_scan(text, k + 2, close_brace=True)
                    spans += inner
                    k = end + 1
                    continue
                k += 1
            i = k + 1
            continue
        if c == "/" and js_regex_allowed(text, i):
            k = i + 1
            in_class = False
            while k < n and text[k] != "\n":
                if text[k] == "\\":
                    k += 2
                    continue
                if text[k] == "[":
                    in_class = True
                elif text[k] == "]":
                    in_class = False
                elif text[k] == "/" and not in_class:
                    break
                k += 1
            i = k + 1
            continue
        if close_brace:
            if c == "{":
                depth += 1
            elif c == "}":
                if depth == 0:
                    return spans, i
                depth -= 1
        i += 1
    return spans, n


def css_scan(text, i=0, stop=None, razor=False):
    n = len(text) if stop is None else stop
    spans = []
    while i < n:
        c = text[i]
        if razor and c == "@" and razor_comment_at(text, i, n):
            j = razor_comment_at(text, i, n)
            spans.append((i, j, "razor"))
            i = j
            continue
        if text.startswith("/*", i):
            j = text.find("*/", i + 2)
            j = n if j < 0 or j + 2 > n else j + 2
            spans.append((i, j, "block"))
            i = j
            continue
        if c in "\"'":
            k = i + 1
            while k < n and text[k] != c and text[k] != "\n":
                k += 2 if text[k] == "\\" else 1
            i = k + 1
            continue
        i += 1
    return spans


# ---------- Razor ----------

CODE_BLOCK = re.compile(r"@(?:code|functions)\s*\{|@\{")


def razor_scan(text):
    n = len(text)
    spans = []
    i = 0
    low = text.lower()
    while i < n:
        c = text[i]
        if c == "@" and text.startswith("@*", i):
            j = text.find("*@", i + 2)
            j = n if j < 0 else j + 2
            spans.append((i, j, "razor"))
            i = j
            continue
        if c == "<" and text.startswith("<!--", i):
            j = text.find("-->", i + 4)
            j = n if j < 0 else j + 3
            spans.append((i, j, "html"))
            i = j
            continue
        if c == "@":
            m = CODE_BLOCK.match(text, i)
            if m:
                inner, end = cs_scan(text, m.end(), close_brace=True, razor=True)
                spans += inner
                i = end + 1
                continue
        if c == "<" and (low.startswith("<script", i) or low.startswith("<style", i)):
            tag = "script" if low.startswith("<script", i) else "style"
            open_end = text.find(">", i)
            close = low.find("</" + tag, open_end + 1) if open_end >= 0 else -1
            if open_end >= 0 and close >= 0 and text[open_end - 1] != "/":
                if tag == "script":
                    inner, _ = js_scan(text[:close], open_end + 1, razor=True)
                else:
                    inner = css_scan(text, open_end + 1, close, razor=True)
                spans += inner
                i = close
                continue
        if c == "/" and text.startswith("//", i) and text[text.rfind("\n", 0, i) + 1:i].strip() == "":
            j = eol(text, i)
            spans.append((i, j, "xmldoc" if text.startswith("///", i) else "line"))
            i = j
            continue
        i += 1
    return spans


def spans_for(path, text):
    ext = os.path.splitext(path)[1].lower()
    if ext == ".cs":
        return cs_scan(text)[0]
    if ext in (".razor", ".cshtml"):
        return razor_scan(text)
    if ext == ".js":
        return js_scan(text)[0]
    if ext in (".css", ".scss"):
        spans = css_scan(text)
        if ext == ".scss":
            spans += [s for s in js_scan(text)[0] if s[2] == "line" and not any(a <= s[0] < b for a, b, _ in spans)]
        return sorted(spans)
    return []


def to_remove(path, text):
    keep_docs = path.replace("\\", "/").startswith(KEEP_XMLDOC)
    return [s for s in spans_for(path, text) if not (keep_docs and s[2] == "xmldoc")]


# ---------- files ----------

def read(path):
    raw = open(path, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = (raw[3:] if bom else raw).decode("utf-8")
    nl = "\r\n" if "\r\n" in text else "\n"
    return text.replace("\r\n", "\n"), bom, nl


def write(path, text, bom, nl):
    with open(path, "wb") as f:
        f.write((b"\xef\xbb\xbf" if bom else b"") + text.replace("\n", nl).encode("utf-8"))


def strip_text(text, spans):
    """Remove the spans; returns (new text, notes for a second look)."""
    dead = bytearray(len(text))
    for a, b, _ in spans:
        dead[a:b] = b"\x01" * (b - a)
    lines, notes = [], []
    pos = 0
    dropped_before = False
    for raw in text.split("\n"):
        start = pos
        pos += len(raw) + 1
        seg = dead[start:start + len(raw)]
        if not any(seg):
            lines.append((raw, dropped_before))
            dropped_before = False
            continue
        kept, k = [], 0
        while k < len(raw):
            if seg[k]:
                e = k
                while e < len(raw) and seg[e]:
                    e += 1
                if kept and kept[-1] == " " and e < len(raw) and raw[e] == " ":
                    e += 1
                elif kept and kept[-1] == " " and e < len(raw) and raw[e] in ",);]":
                    kept.pop()
                k = e
                continue
            kept.append(raw[k])
            k += 1
        kept = "".join(kept)
        if kept.strip() == "":
            dropped_before = True
            continue
        if seg[0]:
            notes.append(f"a block comment ended mid-line before code; check the indentation of: {kept.strip()[:60]}")
        lines.append((kept.rstrip(" \t"), dropped_before))
        dropped_before = False
    out = []
    for line, dropped in lines:
        if dropped:
            if not out and line.strip() == "":
                continue
            if out and out[-1].strip() == "" and line.strip() == "":
                continue
            if out and out[-1].rstrip().endswith("{") and line.strip() == "":
                continue
            if out and out[-1].strip() == "" and line.strip().startswith("}"):
                out.pop()
        out.append(line)
    return "\n".join(out), notes


def scope_files(repo, scope_file):
    entries = []
    for ln in open(scope_file, encoding="utf-8-sig"):
        ln = ln.split("#", 1)[0].strip().replace("\\", "/")
        if ln:
            entries.append(ln)
    tracked = subprocess.run(["git", "-C", repo, "ls-files"], capture_output=True, text=True,
                             encoding="utf-8").stdout.split("\n")
    out, missing = [], []
    for e in entries:
        hit = [f for f in tracked if (f.startswith(e) if e.endswith("/") else f == e)]
        if not hit:
            missing.append(e)
        out += [f for f in hit if f.lower().endswith(EXTENSIONS) and not excluded(f)]
    if missing:
        sys.exit("scope entries that name no tracked file: " + ", ".join(missing))
    return sorted(set(out))


def main():
    if len(sys.argv) < 4 or sys.argv[1] not in ("list", "strip", "check"):
        sys.exit(__doc__)
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    cmd, repo, scope = sys.argv[1], os.path.abspath(sys.argv[2]), sys.argv[3]
    files = scope_files(repo, scope)
    if cmd == "list":
        out = ["# Comments in scope", ""]
        count = 0
        for f in files:
            text = read(os.path.join(repo, f))[0]
            spans = to_remove(f, text)
            if not spans:
                continue
            out += [f"## {f}", ""]
            for a, b, kind in spans:
                line = text.count("\n", 0, a) + 1
                body = " ".join(text[a:b].split())
                out.append(f"- L{line} [{kind}] {body}")
                count += text.count("\n", a, b) + 1
            out.append("")
        with open(sys.argv[4], "w", encoding="utf-8", newline="\n") as h:
            h.write("\n".join(out) + "\n")
        print(f"list: {count} comment lines in {len(files)} files -> {sys.argv[4]}")
    elif cmd == "strip":
        changed = 0
        for f in files:
            full = os.path.join(repo, f)
            text, bom, nl = read(full)
            spans = to_remove(f, text)
            if not spans:
                continue
            new, notes = strip_text(text, spans)
            if new != text:
                write(full, new, bom, nl)
                changed += 1
            for note in notes:
                print(f"  look again: {f}: {note}")
        print(f"strip: {changed} of {len(files)} files changed")
    else:
        left = []
        for f in files:
            text = read(os.path.join(repo, f))[0]
            for a, _, kind in to_remove(f, text):
                left.append(f"{f}:{text.count(chr(10), 0, a) + 1} [{kind}]")
        print(f"check: {len(left)} comments left in {len(files)} files in scope")
        for x in left[:50]:
            print("  " + x)
        sys.exit(1 if left else 0)


if __name__ == "__main__":
    main()
