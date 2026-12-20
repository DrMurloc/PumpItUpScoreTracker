# Stage 5b - the code carries no comments

The owner's ruling, 2026-11-23: asked "can we use this opportunity to get rid of comments? ... I feel like they
often cause more confusion than help", then "Yup" to removing every code comment except the `///` docs Swagger
prints (the Web host's `Controllers/`, `Dtos/` and `Swagger/`) and the architecture tests' class docs, which state
each ratchet's rule. The specs and the `Verifies` traits are the record; a comment is a third copy that drifts.

Run it per vertical, after the vertical's specs are final (the writers read comments as hints) and before its
design docs are retired (most of their citations are comments, and go with them).

## Steps

1. **The scope file:** `<wd>/comments/scope-<vertical>.txt`, one repo-relative file or folder (ending `/`) per line:
   the vertical's project, its pages, components, controllers and scripts in the Web host, the Domain files named
   for it, and its tests. A file another vertical's spec owns (a home dashboard widget, a Discord card) waits for
   that vertical; a file no vertical owns (Program.cs, site.css) waits for the end.
2. **The trap list:** `python -I <wd>/tooling/comments.py list . <scope> <wd>/comments/<vertical>-comments.md`, then
   one agent on `--model sonnet` reads that list, the vertical's specs and its tests, and returns the comments that
   warn of a hazard no test and no requirement guards, each with the guard it suggests. It edits nothing. Save its
   answer as `<findingsDir>/Comment traps/<vertical>.md`: private, for the owner to turn into tests or rules.
3. **Strip:** `python -I <wd>/tooling/comments.py strip . <scope>`; read every "look again" line it prints and the
   diff (`git diff --stat`, then the rewritten lines). Then `comments.py check . <scope>` exits 0.
4. **The ratchet's scope:** the scope file's entries join `CodeCarriesNoCommentsTests.CommentFree`, in the same
   commit. Its lexer (`CommentLexer`) and `comments.py` read with the same rules; a file one flags and the other
   passes is a parity bug on one side.
5. `dotnet build ScoreTracker/ScoreTracker.sln -c Debug` (a stripped line can break a build only if a lexer is wrong).
6. **Commit** `refactor(<vertical>): the code carries no comments; its specs hold the rules`.

Excluded always: EF migrations (never edited), `*.Designer.cs`, `*.g.cs`, `wwwroot/lib/`, and config files (csproj,
YAML, JSON). After the last vertical, the ratchet's scope becomes the whole tree minus those exclusions.
