# Specs

One file per feature, in its bounded context's folder. How they're written and changed: [SPECS.md](../SPECS.md).

**To find one,** run `git grep "^# " docs/specs`, which prints every spec's title, or search for the page, endpoint or job
it claims. The files are the list, so none is kept here.

## Removed

IDs that never come back. A requirement taken out of a spec gets `- <ID> <former name> (removed <YYYY-MM-DD>): <reason>.`,
ending `Replaced by <ID>.` when another replaces it. A retired prefix gets `- <PREFIX> (retired <YYYY-MM-DD>): <reason>.`

- COMMENT-005 The maintainer is told the tab is a preview (removed 2026-12-20): chart comments have no switch any more.
- CPAGE-016 Where chart comments are off, only the maintainer sees them (removed 2026-12-20): chart comments have no switch any more.
- DETAILS-009 Comments for the maintainer alone when comments are switched off (removed 2026-12-20): chart comments have no switch any more.
- HARDMODE-005 The PIU Scores leaderboard lists the players the viewer may see (removed 2026-12-23): Hardmode is ranked with the other PIU Scores boards. Replaced by BOARDS-002.
- HARDMODE-007 The Official Boards tab lists board players (removed 2026-12-23): the list moved with the board. Replaced by BOARDS-013.
- HARDMODE-008 Find a player, ten rows a page (removed 2026-12-23): the board has the section's own search and pages. Replaced by BOARDS-008.
- HISTORY-013 Backfill max combos re-solves every judged play (removed 2026-12-24): it fills in what is missing and leaves the rest alone. Replaced by HISTORY-015.
- RAND-015 Most of the Chart Randomizer reads in English in every locale (removed 2026-12-20): its words are translated. Replaced by RAND-017.
- SPECTATE-009 The page's words are in English in every language (removed 2026-12-20): they are translated. Replaced by SPECTATE-010.
