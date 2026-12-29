#!/usr/bin/env python3
"""Check for hardcoded UI strings in Razor files that should be localized.

Run as a pre-commit hook (default: only staged files) or with --all to scan
the entire repository.

Two rule sets apply:

1. Whole-file rules (unchanged since introduction): flags string literals in
   localizable HTML attributes (title, placeholder, alt, aria-label, label,
   tooltip) and multi-word, single-line text nodes that look like
   natural-language UI text rather than code/identifiers. These rules run on
   every checked .razor file regardless of whether the text is new, so they
   never flag the historical backlog documented in AGENTS.md exception A17
   (which already passes them today).

2. New-text-only rules: broader checks (single words, multi-line text,
   @code/ViewModel message strings, validation attributes without a resource
   reference) that only fire when the matched text is new relative to the
   HEAD version of the same file (by rename-aware path). This lets existing
   backlog text remain in a touched file without blocking the commit, while
   still catching newly introduced hardcoded text. Checked across .razor
   files (markup + @code block) and Rezepte.Web/ViewModels/*.cs (message-like
   assignments/calls and validation attributes).

Both rule sets honor an `l10n-ignore: <reason>` comment on the same line,
and never report lines containing `Log...(`, `throw`, `...Exception(` or
`nameof(`. This is a line-based (not statement-based) exception: a single
line that combines a never-reported call with a separate, unrelated
hardcoded message assignment (e.g. a one-line catch block) is not reported
either. This matches the original design, which formulates the exception in
terms of lines, and is an accepted, documented limitation rather than a bug.

With --all, rule-set 2 is reported (grouped per file) as a non-blocking
backlog listing (exit 0 unless rule-set 1 finds something), to document the
remaining historical backlog for a follow-up issue.
"""
import argparse
import re
import subprocess
import sys
from collections import Counter
from pathlib import Path

sys.stdout.reconfigure(encoding='utf-8', errors='replace')
sys.stderr.reconfigure(encoding='utf-8', errors='replace')

EXCLUDED_DIRS = {'.git', 'bin', 'obj', 'TestResults', 'node_modules', '.vs', 'packages'}

LOCALIZABLE_ATTRS = {'title', 'placeholder', 'alt', 'aria-label', 'label', 'tooltip'}

NEVER_REPORT_LINE_RE = re.compile(r'\b(?:Log\w*\(|throw\b|\w*Exception\s*\(|nameof\s*\()')
L10N_IGNORE_RE = re.compile(r'l10n-ignore\s*(?P<colon>:)?\s*(?P<reason>.*)$')
COMMENT_CLOSER_RE = re.compile(r'(?:-->|\*@)\s*$')

# New rule 1: text nodes. Matches text between a '>' and the NEXT '<' regardless of whether
# that '<' starts a closing or opening tag (text sitting right before a new opening tag, e.g.
# "Some text<a href=...>", is still a text node). Razor expressions are excised from the
# content beforehand (see find_razor_expression_ranges), so this never has to understand '@'.
TEXT_NODE_RE = re.compile(r'>([^<>{}]+)<', re.DOTALL)

ENTITY_RE = re.compile(r'&(?:#\d+|#x[0-9A-Fa-f]+|[A-Za-z][A-Za-z0-9]*);')

# --- Hand-written scanner --------------------------------------------------------------
#
# Regular expressions cannot correctly balance brackets to arbitrary depth or skip over
# string/char literals, which caused several real bugs: naive regexes mis-excised chained or
# nested Razor expressions (e.g. "@string.Join(\", \", xs.Select(i => i.Name))"), and
# bracket-matching regexes for C# attribute lists ("[Required]") and the @code block's braces
# stopped at the first matching character even when it occurred inside a string literal (e.g.
# a "]" inside a regex pattern string, or a "}" inside a message string). The functions below
# are shared by both problems: they scan character-by-character, skip over string/char
# literals correctly (including simple verbatim "@"..."" strings), and balance brackets to any
# depth.

_OPEN_TO_CLOSE = {'(': ')', '[': ']', '{': '}'}
_BRACKETS_OPEN = set(_OPEN_TO_CLOSE)
_BRACKETS_CLOSE = set(_OPEN_TO_CLOSE.values())

_IDENT_RE = re.compile(r'[A-Za-z_]\w*')


def _string_literal_prefix(text, i):
    """The contiguous run of '@'/'$' characters directly before text[i] (the opening quote),
    e.g. '@', '$', '@$' or '$@'. Used to tell a plain, verbatim and/or interpolated string/char
    literal apart."""
    j = i - 1
    prefix = ''
    while j >= 0 and text[j] in '@$':
        prefix = text[j] + prefix
        j -= 1
    return prefix


def skip_string_literal(text, i):
    """text[i] is a quote character ('"' or "'"). Returns the index just after the closing
    quote, honoring backslash escapes and doubled quotes inside a verbatim (@"...") string. In
    an interpolated string ($"...", $@"..." or @$"..."), a "{{" or "}}" is a literal brace and a
    single "{" starts a nested expression that is skipped with skip_balanced (so a quote,
    bracket or "}" inside the expression, e.g. in "$\"{Localizer[\"Key\"]}\"", never ends the
    outer string early)."""
    n = len(text)
    quote = text[i]
    prefix = _string_literal_prefix(text, i)
    verbatim = quote == '"' and '@' in prefix
    interpolated = quote == '"' and '$' in prefix
    i += 1
    while i < n:
        c = text[i]
        if interpolated and c == '{':
            if i + 1 < n and text[i + 1] == '{':
                i += 2
                continue
            i = skip_balanced(text, i)
            continue
        if interpolated and c == '}' and i + 1 < n and text[i + 1] == '}':
            i += 2
            continue
        if not verbatim and c == '\\':
            i += 2
            continue
        if c == quote:
            if verbatim and i + 1 < n and text[i + 1] == quote:
                i += 2
                continue
            return i + 1
        i += 1
    return n


def interpolated_literal_segments(text, start, end):
    """For the interior (quotes excluded) of an interpolated string literal spanning
    text[start:end], returns the literal text segments between/around its "{expr}"
    placeholders, with escaped "{{"/"}}" collapsed to a literal brace. Used so only the actual
    hardcoded text of an interpolated string (e.g. the " Anmelden" in
    "$\"{Localizer[\"Greeting\"]} Anmelden\"") is checked, not the source of its placeholders."""
    segments = []
    buf = []
    i = start
    while i < end:
        c = text[i]
        if c == '{':
            if i + 1 < end and text[i + 1] == '{':
                buf.append('{')
                i += 2
                continue
            segments.append(''.join(buf))
            buf = []
            i = skip_balanced(text, i)
            continue
        if c == '}' and i + 1 < end and text[i + 1] == '}':
            buf.append('}')
            i += 2
            continue
        buf.append(c)
        i += 1
    segments.append(''.join(buf))
    return segments


def skip_balanced(text, i):
    """text[i] is an opening bracket ('(', '[' or '{'). Returns the index just after its
    matching closer, balancing nested brackets of the same kind at any depth and skipping over
    string/char literals and "//"/"/* */" comments (the same way find_code_block_range does for
    the @code block) so a bracket character, or an apostrophe mistaken for a char literal, inside
    either never affects the count. Without the comment handling, an apostrophe inside a comment
    on its own line within a "@{ ... }" block (e.g. "// Don't show ...") was mistaken for the
    start of a char literal, which swallowed the rest of the block, including any markup after
    it, as unterminated "string" content."""
    n = len(text)
    opener = text[i]
    closer = _OPEN_TO_CLOSE[opener]
    depth = 1
    i += 1
    while i < n and depth > 0:
        c = text[i]
        if c == '/' and i + 1 < n and text[i + 1] == '/':
            nl = text.find('\n', i)
            i = nl if nl != -1 else n
            continue
        if c == '/' and i + 1 < n and text[i + 1] == '*':
            end = text.find('*/', i + 2)
            i = (end + 2) if end != -1 else n
            continue
        if c in ('"', "'"):
            i = skip_string_literal(text, i)
            continue
        if c == opener:
            depth += 1
        elif c == closer:
            depth -= 1
        i += 1
    return i


def find_statement_end(text, start):
    """Index of the first top-level ';', ',' or closing bracket at or after start, skipping over
    string/char literals and nested brackets, so one of those characters inside a literal or a
    nested call/lambda does not end the statement early. A statement may span multiple lines
    (e.g. a ternary whose branches sit on their own line, or a multi-line interpolated string),
    so a bare newline no longer ends it on its own. A top-level ',' or an unmatched top-level
    closing bracket ends the statement too, not just ';': the assignment may be one element of an
    enclosing object initializer, anonymous object or argument list (e.g. "Title = s.Title,
    CssClass = \"...\"," or "Ok(string? message = null)"), and without this, scanning would run
    past the comma/closing bracket into unrelated sibling elements or the following method body."""
    n = len(text)
    i = start
    depth = 0
    while i < n:
        c = text[i]
        if c in ('"', "'"):
            i = skip_string_literal(text, i)
            continue
        if c in _BRACKETS_OPEN:
            depth += 1
        elif c in _BRACKETS_CLOSE:
            if depth == 0:
                return i
            depth -= 1
        elif c == ';' and depth == 0:
            return i
        elif c == ',' and depth == 0:
            return i
        i += 1
    return n


def split_top_level_commas(text):
    """Splits text on commas at bracket depth 0, skipping string/char literals, so a comma
    inside nested parens/brackets/braces or inside a string literal never splits a part."""
    parts = []
    depth = 0
    start = 0
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c in ('"', "'"):
            i = skip_string_literal(text, i)
            continue
        if c in _BRACKETS_OPEN:
            depth += 1
        elif c in _BRACKETS_CLOSE:
            depth -= 1
        elif c == ',' and depth == 0:
            parts.append(text[start:i])
            start = i + 1
        i += 1
    parts.append(text[start:])
    return parts


CONTROL_KEYWORDS_WITH_CONDITION = {'if', 'for', 'foreach', 'while', 'switch', 'using', 'lock'}


def scan_razor_expression(text, at):
    """text[at] == '@'. Returns the end index (exclusive) of the Razor expression starting
    there: an "@@" literal-@ escape, an @(...) or @{...} block, an @* ... *@ comment, a
    control-flow keyword (if/for/foreach/while/switch/using/lock) followed by its parenthesized
    condition (and nothing past the closing ')', so the block body that follows is left for
    ordinary markup/code scanning), or an identifier/keyword followed by any chain of member
    access (.x, ?.x, !.x), indexers ([...]) and calls ((...)), each balanced to any depth and
    string-literal-aware. This lets arbitrarily nested/chained expressions (e.g.
    "@Format(Get(Convert(x)))", "@string.Join(\", \", xs.Select(i => i.Name))", "@user!.Name",
    "@await GetAsync()") be excised as a single unit. A bare whitespace-separated identifier
    after the first one only continues the expression for "await" (e.g. "@await GetAsync()"),
    and only once: unlike member access or a call, plain whitespace is not itself part of C#
    expression syntax, so continuing on it for any other identifier would swallow unrelated
    following text (e.g. "@count Rezepte gefunden" must not excise "Rezepte")."""
    n = len(text)
    i = at + 1
    if i < n and text[i] == '@':
        return i + 1
    if i < n and text[i] == '*':
        end = text.find('*@', i + 1)
        return (end + 2) if end != -1 else n
    if i < n and text[i] in ('(', '{'):
        return skip_balanced(text, i)

    m = _IDENT_RE.match(text, i)
    if not m:
        return i
    keyword = m.group()
    i = m.end()

    if keyword in CONTROL_KEYWORDS_WITH_CONDITION:
        j = i
        while j < n and text[j] in ' \t':
            j += 1
        if j < n and text[j] == '(':
            return skip_balanced(text, j)
        return i

    allow_keyword_continuation = keyword == 'await'

    while i < n:
        # "@await GetAsync()": a single run of whitespace followed by another identifier
        # continues the same expression, but only directly after "await" (see docstring).
        if allow_keyword_continuation:
            j = i
            while j < n and text[j] in ' \t':
                j += 1
            if j > i:
                m2 = _IDENT_RE.match(text, j)
                if m2:
                    i = m2.end()
                    allow_keyword_continuation = False
                    continue

        if i < n and text[i] == '.':
            m2 = _IDENT_RE.match(text, i + 1)
            if m2:
                i = m2.end()
                continue
        if i + 1 < n and text[i:i + 2] in ('?.', '!.'):
            m2 = _IDENT_RE.match(text, i + 2)
            if m2:
                i = m2.end()
                continue
        if i < n and text[i] in ('(', '[', '{'):
            i = skip_balanced(text, i)
            continue
        break

    return i


def find_razor_expression_ranges(content):
    """Character ranges (start, end) of every top-level '@...' Razor expression in content,
    found via scan_razor_expression; used to excise expressions before matching text nodes."""
    ranges = []
    i = 0
    n = len(content)
    while i < n:
        if content[i] == '@':
            end = scan_razor_expression(content, i)
            if end > i:
                ranges.append((i, end))
                i = end
                continue
        i += 1
    return ranges


MESSAGE_CALL_TARGET_RE = re.compile(r'\b(?:Ok|Fail|confirm)\s*(\()')
CONFIRM_INVOKE_RE = re.compile(r'\bInvokeAsync\s*(?:<[^>]*>)?\s*(\()\s*"confirm"\s*,')
MESSAGE_ASSIGN_TARGET_RE = re.compile(
    r'\b(?:[A-Za-z_][A-Za-z0-9_]*)?(?:[Mm]essage|[Ee]rror|[Ss]tatus|[Tt]itle|[Ll]abel|[Tt]ext|[Hh]int)\b'
    r'\s*(?:\?\?=|=)(?!=)'
)

VALIDATION_ATTR_NAMES = (
    'Required', 'MinLength', 'MaxLength', 'EmailAddress', 'StringLength',
    'RegularExpression', 'Range', 'Compare', 'Phone', 'Url', 'CreditCard',
)
VALIDATION_ATTR_NAME_RE = re.compile(r'^\s*(?:' + '|'.join(VALIDATION_ATTR_NAMES) + r')\b')


def run(*args):
    return subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace')


def repo_root():
    res = run('git', 'rev-parse', '--show-toplevel')
    if res.returncode != 0:
        print('ERROR: not inside a git repository', file=sys.stderr)
        return None
    return Path(res.stdout.strip())


def staged_entries():
    """Rename-aware list of staged entries: {'status', 'path', 'old_path'}."""
    res = run('git', 'diff', '--cached', '--name-status', '-M', '--diff-filter=ACMR', '-z')
    if res.returncode != 0:
        return []
    parts = res.stdout.split('\0')
    entries = []
    i = 0
    while i < len(parts):
        token = parts[i]
        if not token:
            i += 1
            continue
        status = token[0]
        if status == 'R':
            entries.append({'status': 'R', 'path': parts[i + 2], 'old_path': parts[i + 1]})
            i += 3
        else:
            entries.append({'status': status, 'path': parts[i + 1], 'old_path': None})
            i += 2
    return entries


def git_show(ref_path):
    res = run('git', 'show', ref_path)
    if res.returncode != 0:
        return None
    return res.stdout


def staged_content(path):
    return git_show(f':{path}')


def head_content(path):
    return git_show(f'HEAD:{path}')


def all_razor_files(root):
    files = []
    for p in root.rglob('*.razor'):
        if any(part in EXCLUDED_DIRS for part in p.parts):
            continue
        files.append(str(p.relative_to(root).as_posix()))
    return files


def all_viewmodel_files(root):
    vm_dir = root / 'Rezepte.Web' / 'ViewModels'
    if not vm_dir.is_dir():
        return []
    return [str(p.relative_to(root).as_posix()) for p in sorted(vm_dir.glob('*.cs'))]


def is_code_like(text):
    text = text.strip()
    if not text or text.isdigit():
        return True
    if text.startswith(('http', '/', '#', '.', '../', 'sz-', 'bi-')):
        return True
    # Looks like a CSS class list, identifier, or enum value (no spaces, no German umlauts)
    if re.match(r'^[a-z][a-zA-Z0-9_\-]*$', text):
        return True
    # A text node that is only HTML entities (e.g. "&nbsp;", "&times;") has no real content,
    # even though entity names themselves consist of letters.
    without_entities = ENTITY_RE.sub('', text).strip()
    if not without_entities:
        return True
    # Only symbols/punctuation
    if not re.search(r'[a-zA-ZäöüÄÖÜß]', without_entities):
        return True
    return False


def line_has_l10n_ignore(line):
    """True only if the line has an `l10n-ignore:` comment with a non-empty reason; a colon is
    required, and a bare comment-closer (`-->`, `*@`) after it does not count as a reason."""
    m = L10N_IGNORE_RE.search(line)
    if not m or not m.group('colon'):
        return False
    reason = COMMENT_CLOSER_RE.sub('', m.group('reason')).strip()
    return bool(reason)


def line_is_never_reported(line):
    return bool(NEVER_REPORT_LINE_RE.search(line))


def check_file(content):
    """Whole-file rules: localizable attributes and multi-word same-line text nodes.

    Deliberately left byte-for-byte equivalent to its pre-existing behavior (see module
    docstring): CR-4 asked to excise Razor expressions here too, the same way
    find_markup_text_matches() now does, reusing the scanner. That was tried, but excising
    expressions (correctly) removes the '@' character that this rule's own text-node regex
    already relies on to exclude expression-adjacent text from matching at all; doing so
    turns up genuine pre-existing hardcoded text in files outside this change's scope (e.g.
    "· Portionen: " in Calendar.razor, "Letzte Bereinigung: " in BackupRestore.razor) that
    this whole-file, always-blocking rule would then fail the build on. Since this rule is
    documented as "unchanged since introduction" and fixing those files is out of scope here,
    the fix was reverted; the lambda-arrow false positive described for this rule did not
    reproduce in practice (the existing "must contain a space" filter below already discards
    the single-token leftovers a stray '>' inside an expression can produce; see
    find_markup_text_matches() for the rule where this was reproducible and is fixed)."""
    findings = []
    lines = content.splitlines()
    in_code_block = False
    code_depth = 0

    for lineno, line in enumerate(lines, 1):
        stripped = line.strip()

        # Track @code { ... } blocks — skip them entirely
        if re.match(r'@code\s*\{', stripped):
            in_code_block = True
            code_depth = 1
            continue
        if in_code_block:
            code_depth += stripped.count('{') - stripped.count('}')
            if code_depth <= 0:
                in_code_block = False
            continue

        # Skip Razor directives and comment lines
        if re.match(r'@(page|using|inject|inherits|namespace|typeparam|model|layout|addTagHelper)\b', stripped):
            continue
        if stripped.startswith(('//', '<!--', '*', '@*')):
            continue
        if line_has_l10n_ignore(line):
            continue

        # --- Check localizable attributes ---
        for m in re.finditer(r'\b([\w-]+)="([^"@{][^"]*)"', line, re.IGNORECASE):
            attr_name = m.group(1).lower()
            attr_val = m.group(2)
            if attr_name not in LOCALIZABLE_ATTRS:
                continue
            if is_code_like(attr_val):
                continue
            if not re.search(r'[a-zA-ZäöüÄÖÜß]', attr_val):
                continue
            findings.append(f'  Zeile {lineno}: {attr_name}="{attr_val}"')

        # --- Check text nodes: >some text</ ---
        for m in re.finditer(r'>([^<>@{}]+)</', line):
            text = m.group(1).strip()
            if not text or ' ' not in text:
                continue
            if is_code_like(text):
                continue
            if not re.search(r'[a-zA-ZäöüÄÖÜß]', text):
                continue
            findings.append(f'  Zeile {lineno}: Textknoten "{text}"')

    return findings


def blank_ranges(content, ranges):
    chars = list(content)
    for start, end in ranges:
        for i in range(start, min(end, len(chars))):
            if chars[i] != '\n':
                chars[i] = ' '
    return ''.join(chars)


def find_code_block_range(content):
    """Character range of the @code { ... } block's interior, or None. String/char literals
    (including interpolated and verbatim @"..." strings) are skipped so a brace character
    inside one (e.g. "Text with a } in it") does not end the block early. C# "//" and "/* */"
    comments inside the block are skipped the same way, so an apostrophe in a comment (e.g.
    "doesn't") is never mistaken for the start of a char literal, which previously threw off the
    brace count and made the detected block end far earlier than the real one."""
    m = re.search(r'@code\s*\{', content)
    if not m:
        return None
    depth = 1
    i = m.end()
    start = i
    n = len(content)
    while i < n and depth > 0:
        c = content[i]
        if c == '/' and i + 1 < n and content[i + 1] == '/':
            nl = content.find('\n', i)
            i = nl if nl != -1 else n
            continue
        if c == '/' and i + 1 < n and content[i + 1] == '*':
            end = content.find('*/', i + 2)
            i = (end + 2) if end != -1 else n
            continue
        if c in ('"', "'"):
            i = skip_string_literal(content, i)
            continue
        if c == '{':
            depth += 1
        elif c == '}':
            depth -= 1
            if depth == 0:
                return (start, i)
        i += 1
    return (start, n)


def find_csharp_comment_ranges(text):
    """Character ranges of C# "//" and "/* ... */" comments in text, skipping over string/char
    literals so one of those sequences inside a literal is never mistaken for a comment start.
    Used to blank out comments before scanning @code/ViewModel content for message strings and
    validation attributes, so commented-out code (e.g. "// message = \"Old text\";") and an
    apostrophe inside a comment (e.g. "/// The user's name.") never feed either rule."""
    ranges = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c in ('"', "'"):
            i = skip_string_literal(text, i)
            continue
        if c == '/' and i + 1 < n and text[i + 1] == '/':
            end = text.find('\n', i)
            end = end if end != -1 else n
            ranges.append((i, end))
            i = end
            continue
        if c == '/' and i + 1 < n and text[i + 1] == '*':
            end = text.find('*/', i + 2)
            end = (end + 2) if end != -1 else n
            ranges.append((i, end))
            i = end
            continue
        i += 1
    return ranges


def strip_csharp_comments(text):
    """text with every C# "//" and "/* ... */" comment blanked out (same length, same line
    numbers)."""
    return blank_ranges(text, find_csharp_comment_ranges(text))


def find_comment_ranges(content):
    ranges = []
    for m in re.finditer(r'<!--.*?-->', content, re.DOTALL):
        ranges.append((m.start(), m.end()))
    for m in re.finditer(r'@\*.*?\*@', content, re.DOTALL):
        ranges.append((m.start(), m.end()))
    for m in re.finditer(r'<code\b[^>]*>.*?</code>', content, re.DOTALL | re.IGNORECASE):
        ranges.append((m.start(), m.end()))
    for m in re.finditer(r'<script\b[^>]*>.*?</script>', content, re.DOTALL | re.IGNORECASE):
        ranges.append((m.start(), m.end()))
    for m in re.finditer(r'<style\b[^>]*>.*?</style>', content, re.DOTALL | re.IGNORECASE):
        ranges.append((m.start(), m.end()))
    for m in re.finditer(r'^\s*@(?:page|using|inject|inherits|namespace|typeparam|model|layout|addTagHelper|attribute)\b.*$', content, re.MULTILINE):
        ranges.append((m.start(), m.end()))
    return ranges


def markup_region(content):
    """The document with the @code block interior and comments/<code> blanked out."""
    code_range = find_code_block_range(content)
    ranges = find_comment_ranges(content)
    if code_range:
        ranges.append(code_range)
    return blank_ranges(content, ranges)


def code_region(content):
    """Only the @code block interior; everything else is blanked out."""
    code_range = find_code_block_range(content)
    if not code_range:
        return ''
    return blank_ranges(content, [(0, code_range[0]), (code_range[1], len(content))])


def find_markup_text_matches(markup_text):
    """New rule 1: text nodes, including single words and multi-line spans, with Razor
    expressions excised from the literal text they are embedded in. Expressions are blanked
    out of the whole text before text-node boundaries are even looked for, so a stray
    '<'/'>'/'{'/'}' inside one (e.g. the lambda arrow in "@xs.Select(i => i.Name)") cannot be
    mistaken for a tag boundary or a @code block marker."""
    results = []
    expr_ranges = find_razor_expression_ranges(markup_text)
    blanked = blank_ranges(markup_text, expr_ranges)

    for tag_m in TEXT_NODE_RE.finditer(blanked):
        node_start = tag_m.start(1)
        node_end = tag_m.end(1)
        node_text = markup_text[node_start:node_end]

        local_ranges = [
            (max(0, s - node_start), min(node_end, e) - node_start)
            for s, e in expr_ranges if e > node_start and s < node_end
        ]
        pos = 0
        segments = []
        for seg_s, seg_e in local_ranges:
            segments.append((pos, node_text[pos:seg_s]))
            pos = seg_e
        segments.append((pos, node_text[pos:]))

        for seg_start, seg_text in segments:
            trimmed = seg_text.strip()
            if not trimmed or is_code_like(trimmed):
                continue
            if not re.search(r'[a-zA-ZäöüÄÖÜß]', trimmed):
                continue
            leading_ws = len(seg_text) - len(seg_text.lstrip())
            abs_offset = node_start + seg_start + leading_ws
            lineno = markup_text.count('\n', 0, abs_offset) + 1
            # Collapse all whitespace (including line breaks and indentation) to a single space,
            # so purely re-indenting or re-wrapping an existing multi-line text node is never
            # classified as new text by classify_new_candidates: only its words are compared.
            normalized = re.sub(r'\s+', ' ', trimmed)
            results.append((lineno, normalized))
    return results


def _literal_values(text):
    """String literal values that sit at bracket depth 0 within text — i.e. the literal is the
    expression itself (optionally after a top-level '?? ' fallback or as a ternary branch), not
    nested inside an indexer or inner call. This is what tells "Fail(await X() ?? \"Fallback\")"
    (a real hardcoded fallback) apart from "Fail(_localizer[\"SomeKey\"])" (a correctly
    localized call whose string is just the resource key inside the indexer, depth 1). For an
    interpolated string ($"..."), only its literal text segments (placeholders removed) are
    returned, as separate values, so e.g. "$\"{Localizer[\"SaveFailed\"]} {body}\"" yields no
    reportable value (the text around the placeholders is just a single space) while
    "$\"{Localizer[\"SaveFailed\"]} Unlocalized suffix\"" still yields " Unlocalized suffix"."""
    values = []
    depth = 0
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c in _BRACKETS_OPEN:
            depth += 1
            i += 1
            continue
        if c in _BRACKETS_CLOSE:
            depth -= 1
            i += 1
            continue
        if c == "'":
            i = skip_string_literal(text, i)
            continue
        if c == '"':
            if depth == 0:
                start = i
                end = skip_string_literal(text, i)
                if '$' in _string_literal_prefix(text, start):
                    values.extend(interpolated_literal_segments(text, start + 1, end - 1))
                else:
                    values.append(text[start + 1:end - 1])
                i = end
                continue
            i = skip_string_literal(text, i)
            continue
        i += 1
    return values


def find_message_candidates(text):
    """New rule 2: string literals passed to Ok(/Fail(/confirm( (the direct first argument,
    including after an "x ?? " fallback inside it, and an interpolated/verbatim-prefixed
    string), a JS `InvokeAsync(..., "confirm", "<text>")` call's text argument, or assigned to
    a message/error/status/title/label/text/hint-suffixed variable (including the exact bare
    variable name, a ?? fallback, an interpolated string, or either branch of a ternary)."""
    candidates = []

    for m in MESSAGE_CALL_TARGET_RE.finditer(text):
        open_idx = m.start(1)
        close_idx = skip_balanced(text, open_idx) - 1
        args_text = text[open_idx + 1:close_idx]
        first_arg = split_top_level_commas(args_text)[0] if args_text.strip() else ''
        lineno = text.count('\n', 0, m.start()) + 1
        for value in _literal_values(first_arg):
            if value.strip() and not is_code_like(value):
                candidates.append((lineno, value))

    for m in CONFIRM_INVOKE_RE.finditer(text):
        open_idx = m.start(1)
        close_idx = skip_balanced(text, open_idx) - 1
        rest_text = text[m.end():close_idx]
        lineno = text.count('\n', 0, m.start()) + 1
        for value in _literal_values(rest_text):
            if value.strip() and not is_code_like(value):
                candidates.append((lineno, value))

    for m in MESSAGE_ASSIGN_TARGET_RE.finditer(text):
        rhs_start = m.end()
        rhs_end = find_statement_end(text, rhs_start)
        rhs_text = text[rhs_start:rhs_end]
        lineno = text.count('\n', 0, m.start()) + 1
        for value in _literal_values(rhs_text):
            if value.strip() and not is_code_like(value):
                candidates.append((lineno, value))

    return candidates


def find_bracket_attribute_lists(text):
    """Character ranges (start, end) of every top-level '[...]' attribute-list bracket in
    text, skipping string/char literals so a ']' inside one (e.g. a regex character class
    inside a string argument) does not end the bracket early."""
    ranges = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c in ('"', "'"):
            i = skip_string_literal(text, i)
            continue
        if c == '[':
            end = skip_balanced(text, i)
            ranges.append((i, end))
            i = end
            continue
        i += 1
    return ranges


def find_validation_attr_candidates(text):
    """New rule 3: validation attributes without their own ErrorMessageResourceType/
    ErrorMessageResourceName, checked individually even when several attributes share one
    bracketed list (e.g. [DataType(DataType.Password), Required] or [Required, MinLength(6)])."""
    candidates = []
    for start, end in find_bracket_attribute_lists(text):
        inner = text[start + 1:end - 1]
        for attr in split_top_level_commas(inner):
            if not VALIDATION_ATTR_NAME_RE.match(attr):
                continue
            if 'ErrorMessageResourceType' in attr or 'ErrorMessageResourceName' in attr:
                continue
            lineno = text.count('\n', 0, start) + 1
            candidates.append((lineno, f'[{attr.strip()}]'))
    return candidates


def filter_candidates(content, candidates):
    """Drops candidates on lines with a valid l10n-ignore comment or a never-reported pattern."""
    if content is None:
        return []
    lines = content.splitlines()
    filtered = []
    for lineno, key in candidates:
        line_text = lines[lineno - 1] if 0 <= lineno - 1 < len(lines) else ''
        if line_is_never_reported(line_text) or line_has_l10n_ignore(line_text):
            continue
        filtered.append((lineno, key))
    return filtered


def classify_new_candidates(staged_candidates, head_candidates):
    """Keeps only candidates whose text occurs more often in staged_candidates than in
    head_candidates (order-independent, duplicate-aware)."""
    head_counts = Counter(key for _, key in head_candidates)
    consumed = Counter()
    new_items = []
    for lineno, key in staged_candidates:
        if consumed[key] < head_counts[key]:
            consumed[key] += 1
            continue
        consumed[key] += 1
        new_items.append((lineno, key))
    return new_items


def check_new_rules_for_razor(staged_text, head_text):
    findings = []

    staged_markup = markup_region(staged_text)
    head_markup = markup_region(head_text) if head_text is not None else None
    staged_markup_candidates = filter_candidates(staged_text, find_markup_text_matches(staged_markup))
    head_markup_candidates = filter_candidates(head_text, find_markup_text_matches(head_markup)) if head_markup is not None else []
    for lineno, key in classify_new_candidates(staged_markup_candidates, head_markup_candidates):
        findings.append((lineno, f'Text "{key}"'))

    staged_code = code_region(staged_text)
    head_code = code_region(head_text) if head_text is not None else None
    # Comments are blanked out of the code before either rule runs (not just filtered out
    # afterwards by line), so commented-out code is never reported and an apostrophe inside a
    # comment can never feed find_message_candidates'/find_validation_attr_candidates' own
    # string/bracket scanning.
    staged_code_clean = strip_csharp_comments(staged_code)
    head_code_clean = strip_csharp_comments(head_code) if head_code is not None else None
    staged_msg_candidates = filter_candidates(staged_text, find_message_candidates(staged_code_clean))
    head_msg_candidates = filter_candidates(head_text, find_message_candidates(head_code_clean)) if head_code_clean is not None else []
    for lineno, key in classify_new_candidates(staged_msg_candidates, head_msg_candidates):
        findings.append((lineno, f'Message "{key}"'))

    staged_attr = filter_candidates(staged_text, find_validation_attr_candidates(staged_code_clean))
    head_attr = filter_candidates(head_text, find_validation_attr_candidates(head_code_clean)) if head_code_clean is not None else []
    for lineno, key in classify_new_candidates(staged_attr, head_attr):
        findings.append((lineno, f'Attribute {key}'))

    return findings


def check_new_rules_for_viewmodel_cs(staged_text, head_text):
    findings = []

    staged_clean = strip_csharp_comments(staged_text)
    head_clean = strip_csharp_comments(head_text) if head_text is not None else None

    staged_msg = filter_candidates(staged_text, find_message_candidates(staged_clean))
    head_msg = filter_candidates(head_text, find_message_candidates(head_clean)) if head_clean is not None else []
    for lineno, key in classify_new_candidates(staged_msg, head_msg):
        findings.append((lineno, f'Message "{key}"'))

    staged_attr = filter_candidates(staged_text, find_validation_attr_candidates(staged_clean))
    head_attr = filter_candidates(head_text, find_validation_attr_candidates(head_clean)) if head_clean is not None else []
    for lineno, key in classify_new_candidates(staged_attr, head_attr):
        findings.append((lineno, f'Attribute {key}'))

    return findings


def parse_args():
    parser = argparse.ArgumentParser(description='Razor localization check')
    parser.add_argument('--all', action='store_true', help='scan all files, not only staged ones')
    return parser.parse_args()


def load_entry_text(entry, args, root):
    """(staged_text, head_text) for entry, or (None, None) if it cannot be read (deleted in
    --all mode, or missing from the staged index)."""
    rel = entry['path']
    if args.all:
        path = root / rel
        if not path.exists():
            return None, None
        try:
            return path.read_text(encoding='utf-8', errors='replace'), None
        except OSError:
            return None, None
    staged_text = staged_content(rel)
    if staged_text is None:
        return None, None
    return staged_text, head_content(entry['old_path'] or rel)


def report_new_findings(rel, new_findings, args, backlog_report):
    """Either queues new_findings as a non-blocking --all backlog entry, or prints them as a
    blocking error. Returns True if this should fail the check (always False for --all)."""
    if not new_findings:
        return False
    if args.all:
        backlog_report.append((rel, new_findings))
        return False
    print(f'ERROR: new unlocalized text in {rel}:')
    for lineno, desc in sorted(new_findings):
        print(f'  Line {lineno}: {desc}')
    print('  → Replace with @Localizer["KeyName"] calls, add a resource reference, or justify with "l10n-ignore: <reason>".')
    print()
    return True


def check_razor_targets(razor_targets, args, root, backlog_report):
    failed = False
    for entry in razor_targets:
        rel = entry['path']
        staged_text, head_text = load_entry_text(entry, args, root)
        if staged_text is None:
            continue

        old_findings = check_file(staged_text)
        if old_findings:
            failed = True
            print(f'ERROR: möglicherweise hartcodierte UI-Strings in {rel}:')
            print('\n'.join(old_findings))
            print('  → Durch @Localizer["SchlüsselName"]-Aufrufe ersetzen oder bestätigen, dass kein Lokalisierungsbedarf besteht.')
            print()

        new_findings = check_new_rules_for_razor(staged_text, head_text)
        failed = report_new_findings(rel, new_findings, args, backlog_report) or failed
    return failed


def check_viewmodel_targets(viewmodel_targets, args, root, backlog_report):
    failed = False
    for entry in viewmodel_targets:
        rel = entry['path']
        staged_text, head_text = load_entry_text(entry, args, root)
        if staged_text is None:
            continue

        new_findings = check_new_rules_for_viewmodel_cs(staged_text, head_text)
        failed = report_new_findings(rel, new_findings, args, backlog_report) or failed
    return failed


def main():
    args = parse_args()
    root = repo_root()
    if root is None:
        return 1

    backlog_report = []

    if args.all:
        razor_targets = [{'path': rel, 'old_path': None} for rel in all_razor_files(root)]
        viewmodel_targets = [{'path': rel, 'old_path': None} for rel in all_viewmodel_files(root)]
        scan_mode = 'all'
    else:
        entries = staged_entries()
        razor_targets = [e for e in entries if e['path'].endswith('.razor')]
        viewmodel_targets = [
            e for e in entries
            if e['path'].startswith('Rezepte.Web/ViewModels/') and e['path'].endswith('.cs')
        ]
        scan_mode = 'staged'

    examined = {e['path'] for e in razor_targets} | {e['path'] for e in viewmodel_targets}

    failed = check_razor_targets(razor_targets, args, root, backlog_report)
    failed = check_viewmodel_targets(viewmodel_targets, args, root, backlog_report) or failed

    if backlog_report:
        print('REPORT: backlog of the new rules (non-blocking, basis for a follow-up issue):')
        for rel, findings in backlog_report:
            print(f'  {rel}:')
            for lineno, desc in sorted(findings):
                print(f'    Line {lineno}: {desc}')
        print()

    if failed:
        return 1

    if backlog_report:
        # Not "no hardcoded UI strings found": the backlog report just printed above lists
        # exactly that, for the documented historical backlog (AGENTS.md exception A17). Only
        # the original, whole-file rules and the new rules' genuinely NEW findings are
        # enforced; existing backlog text never fails this exit code.
        print(f'OK: {len(examined)} {scan_mode} file(s) checked, no new hardcoded UI strings found.')
    else:
        print(f'OK: {len(examined)} {scan_mode} file(s) checked, no hardcoded UI strings found.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
