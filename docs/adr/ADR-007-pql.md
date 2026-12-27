# ADR-007: PQL, one filter language for charts

Status: accepted by the owner, 27 December 2026. It guides this work only.

## Context

The site filters charts in 14 places, each with code of its own, and they disagree: "BPM 180 to 200" finds 1,194, 1,042 or 1,088 charts, depending on the page. PQL (Pump Query Language) is one way to say which charts, such as `level between S20-S22 and passed = false`. The Chart Randomizer is the first page to use it.

- The chart list already holds every fact of a mix in memory and counts choices there (`SearchChartsHandler`). It joins everything with "and", and knows no "or" and no "not".
- A page's press travels to the server and back, and one SQL statement costs about 30 ms.
- API v1 draws random charts, and is frozen.

## What was tried

On 27 December, the plainest engine there is: the 4,940 charts of Phoenix 2 in a list, and a filter that asks each one. Everything one keystroke needs (how many fit, how many at each level, how many for each badge) took 0.2 ms, and under 8 ms in 95 of 100 tries on a busy computer, with 26 KB of memory. Even the wasteful way, the whole filter again for each of 60 suggestions, took 15 ms. So there is no index, no compiled query and no cache of answers.

## Decisions

**D1. PQL lives in `Catalog`,** next to the facts it asks about. It's the site's own C#, with no package: a reader (text to conditions), a writer (conditions to text), a table of the 27 fields, and what the field offers. All of it is internal. Other verticals and pages use two queries:

- `FindChartsQuery`: a mix, a filter and who asks. It gives the charts, or what's wrong with the filter. A filter nobody can read is never "all charts" and never "none".
- `GetPqlHelpQuery`: a mix, the text, the place of the caret and who asks. It gives everything the field shows: the colors, the list with its counts, the number of charts, how many at each level, and what's wrong and how to mend it.

**D2. It runs in memory, never in SQL.** The facts of a mix are laid out once from what the chart list loads, and kept until the next daily recount. A player's scores are in memory already. Their To Do list and Favorites are one statement for each visit.

**D3. The browser types, the server answers.** A small script colors the words at once and tells the server after a pause of 30 ms. An answer that comes too late is dropped. The language itself exists once, in C#.

**D4. Two new shared components: `FilterField` and `LevelMap`.** They know nothing of `Catalog`: the page hands them a function that answers, as ADR-003 has it. A finger that slides over the map lights the bars in the browser, and the server hears of it when it's over.

**D5. A draw is a plan:** buckets (how many cards, a filter, one for each level or odds) and three rules (order, one chart per song, repeats). The new page and presets speak plans. Settings saved before are turned into a plan when they're read. **`RandomSettings` and its engine stay as they are for the API and the bot's own options,** so nothing frozen can change.

**D6. `Randomizer` gets a reference to `Catalog`'s contracts.** That's a new link between verticals. It points the way the others do, and closes no circle.

**D7. Whether a chart counts in somebody's PUMBILITY** is known only to `PlayerProgress`, which stands on `Catalog`. So it comes through a small read port in `Domain`, as Hardmode's charts do.

**D8. A tournament's match is a draw with a name,** as it is today: the same table, the same cards, the same live signal. What's new is who's playing and when it was put away. Active or done is worked out when it's read: done is put away by staff, or a whole day without a change. No job ends anything. *(Added on 27 December, after the owner's yes to the rest: tournaments weren't mocked then.)*

## What changes in the database

Only new columns, each empty for the rows that are there:

| Table | New |
|---|---|
| `RandomizerDraw` | `Plan`; who's playing, one line of text that nothing reads; when it was put away as done |
| `RandomizerDrawCard` | which bucket dealt it; whether it's kept. `State` gets a third word, `Cleared`: vetoed, and out of the field |
| `UserRandomSettings` | `Plan` |
| `TournamentRandomSettings` | `Plan`. One without buckets is a name that waits for its draw |

The old `Json` stays as it is beside `Plan`, so going back to today's page loses nothing but what was saved on the new one.

## How it stays hidden

One toggle, `Randomizer`. Whoever has it sees the new page at the same address, everybody else today's. The API, the bot and the spectate link work the same for both.

## Not now

- PQL on the chart list, the tier lists, widgets and the API. Each is work of its own, and finds the language, the field and the map ready.
- Plain words read by a model.
- A section that compares PQL with other languages, and the "Still to come" line. The mock has both.
