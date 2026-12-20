# en-ZW (Murloc) localization glossary

Working reference for translating `App.en-US.resx` into `App.en-ZW.resx`. Murloc is the site's
joke locale — it is not a human language and has no volunteer translator, so unlike every other
locale doc here, this one is a **specification** rather than a record of native-speaker judgment.

For the localization mechanism itself (resx layout, `L["..."]` usage, key conventions), see
[ARCHITECTURE.md](ARCHITECTURE.md). For PIU domain terms in English, see [DOMAIN.md](DOMAIN.md).

> **Status (2026-07-28):** Live, at full key parity with en-US (it used to be deliberately
> partial). The alphabet rule below is enforced by `LocalizationKeyTests.MurlocValuesUseOnlyTheMurlocAlphabet`.

## Why this document exists

The locale was created 2023-10-27 (`c4dbb61f`) with 139 hand-written entries. On 2026-04-25
(`57dce2ba`) an expansion pass **overwrote all 139** and grew the file to ~1,700 — and every batch
after that invented its own idea of what Murloc sounds like. By 2026-07-28 the file held at least
five mutually inconsistent dialects: pure gurgle, vowel-mangled English (`Srglrch` for "Search",
`Blrrgk` for "Back"), a WoW-flavoured register (`Unggh`, `Nk`, `Shhhcret`), English words left
verbatim inside gurgle sentences, and 297 values that were **untouched English**. 1,419 of 2,188
entries failed a no-English test.

A joke locale that renders half its strings in English is not a joke, it is a bug that looks
deliberate. The rules below exist so the next batch cannot re-open that hole, and the arch test
exists because a rule with no ratchet is what produced the five dialects.

## Style conventions

- **The alphabet is `a b g l m o p r u`, and nothing else.** Every letter in every value must come
  from that set. This is derived from the 2023 hand-written entries, which used `g l m o p r u`
  almost exclusively, plus `b` and `a` (owner ruling, 2026-07-28) so words like `Blarg` and `Blub`
  are available. A value containing `c`, `d`, `e`, `f`, `h`, `i`, `k`, `n`, `s`, `t`, `v`, `w`,
  `x`, `y` or `z` is a bug — those letters are how English leaks back in.
- **Never transliterate English.** Mangling vowels out of an English word (`Search` → `Srglrch`,
  `Off` → `Mrgloff`, `account` → `Mrglccount`) is the single most common past failure. It reads as
  English with a speech impediment, not as another language. The word must be built from Murloc
  syllables and carry no trace of its English source.
- **One English word maps to one Murloc word, everywhere.** The 2023 file called a chart `Murgl`
  in one entry and `mrgl` in another; the 2026 file used `Mrrglrgrl`, `Plglrglgrrr` *and*
  `Mrglrgl`. Pick from the table below, or coin once and reuse forever.
- **Match the English word count and capitalization.** Title Case in, Title Case out; a five-word
  English value becomes five Murloc words. Murloc words are typically shorter than their English
  counterparts — do not pad.
- **Intensity rides on repeated `r`.** This is the owner's own device: `Very Easy` → `Mrgl Mrrrrrgl`,
  `Very Hard` → `Mrgl Grrrrrrrrrrmgrl`. Comparatives escalate the same way (`mrgl` → `mrrgl` →
  `mrrrgl`) rather than borrowing the English `-er` suffix, which would need a letter outside the
  alphabet.
- **Preserve placeholders verbatim.** `{0}`, `{1}`, `{0:N0}` go through untouched and in the same
  set as the English value.
- **Preserve punctuation, digits and symbols.** `—`, `·`, `▲`, `▼`, `#`, `%`, `!`, `?` all survive
  exactly as the English has them. Only letters change.
- **Acronyms and brand names stay English.** Any all-caps token of two or more characters is left
  alone (`BPM`, `NPS`, `CSV`, `URL`, `MB`, `SSS`, `AA`, `PG`, `MG`, `UG`, `API`, `PUMBILITY`), as
  are the protected proper nouns: `Pump It Up`, `Phoenix`, `Discord`, `PIUGame.com`, `piugame.com`,
  `PIU Center`, `piucenter`, `Start.GG`, `SkillAttack`, `piuscores`, `DrMurloc`, `YouTube`,
  `Iolite Sky`, `BITE`, `Murloc`, `Claude` (the translation pipeline's model vendor, added 2026-08-24), `Windows`
  (the system the RISE capture app runs on) and `Warm Up` (RISE's own name for its mode, as the game prints it),
  both added 2026-09-27. A Murloc still has to be able to find the login page.

## Syllable inventory

Coin new words by concatenating one to four of these. They are the syllables observable in the
2023 originals plus the `a`/`b` forms the 2026-07-28 ruling permits.

```
mrgl  mrg   mr    murgl murg  mur   murp  morp  morg  mo
gl    glr   grgl  grg   gro   grog  rgl   rorg  ro    rorgl
blub  blurg blarg brgl  blgrl glub  glorg glarg
argl  arg   urg   ur    plgl  prgl  lurg  lrgl  mrp
marg  magl  gurg  murm  mrrgl grrgl murrgl grorp mrogl
```

Word length tracks the English: ≤3 letters → one syllable, 4–6 → two, 7–10 → three, 11+ → four.

## Established term mappings

Recovered from the owner's 2023 hand-written entries at `c4dbb61f` and re-seeded across the whole
file on 2026-07-28. **Reuse these; do not re-coin them.**

### App / generic UI

| English | en-ZW | Notes |
|---|---|---|
| About | Rrglrmrgl | |
| Account | Grgl | Plural `Grglrgl`. |
| Actions | Grlgmrg | |
| Average | Rorg | |
| Broken | Morgl | |
| Cancel | Margl | |
| Close | Grorp | |
| Completed | Morgrorp | |
| Favorites | Gromorg | |
| Language | Mrglrglrglrglrglrglrgl | Deliberately absurd length — it is the language picker. Keep it. |
| List | grog | |
| Login | Mrglmrp | |
| Logout | Mrglmrg | |
| Name | Mrg | |
| Preference | Mrglrgl | |
| Progress | Mrglrlgl | |
| Public | Mrglrgll | |
| Restart | Mrglrlgrlgl | |
| Tool / Tools | Rorgl | One word for both — Murloc does not mark number here. |
| Type | Morg | |
| Username | Grrmrrgl | |
| Video | Grrrgl | |
| Hour / Hours | grogl | Coined 2026-08-03 for the console's `· 24 grogl` stat labels. |
| GameTag | Grglmrg | `Grgl` (account) + `Mrg` (name). |
| Code / Source | Murgblub | Carried by *Contact & source* (`Golba opa murgblub`), the console card that was *Source & contact* until 2026-09-27; the Code tab reuses it. |
| Publishes | Grolub | Coined 2026-08-06 for the sharing copy, which names publishing source as the gate. Not `Murpro` — that is already "Shared". |
| Insights / Activity | Murgblarg | The console tab and the "recent activity" strings share one word. |

### PIU domain

| English | en-ZW | Notes |
|---|---|---|
| Chart / Charts | Murgl | The single most-reused noun in the file. |
| CoOp | Mrglrl | |
| R!SE Vol.1 (the channel) | R!SE Glr.1 | Coined 2026-11-24. `R!SE` stays as the game prints it — a lone `R` is a Murloc letter and `SE` passes as an acronym — and `Glr` is *Vol.*, one syllable for a three-letter word. |
| Doubles | Groggl | |
| Grade | Rorgl | |
| Leaderboard | Mrglrmrgl | Plural `Mrglrmrglrgl`. |
| Mix | Mrg | Plural `Mrgrgl`. |
| Plate | Murp | |
| Player / Players | Morp | |
| Randomizer | Rmrgmrml | |
| Rating | Mrglrg | |
| Score | Mrglrgl | Plural `Mgrlgmrg`. |
| Singles | Mrglrlgl | |
| Song | Mrgl | |
| Title / Titles | Mrgl | |
| Tournament(s) | Mrllrlrlrlgl | |
| Download | Murlg | |
| Rival / Rivals | Murgmorp | `murg` + `morp` (player) — the player you chase. Number unmarked, like Tool/Tools. Coined 2026-08-04 for the Rivals feature. |
| Block | Murgloo | Recovered from the existing "Block this tool"; reused across the rivals blocking strings. |
| Blocked | Murgloogro | |
| Unblock | Momurgloo | `mo` (negation, as in the existing "Mrp"/"Bo" negatives) + `Murgloo`. |
| Crew | Grogblub | A community you are in, said casually — distinct from `Plglmurgblub` (Community). |
| Official | Urgmrmurg | Title-case form of the existing lowercase `urgmrmurg`. |
| Feed | Glorgmorg | Recovered from the existing "Feeds" entry. |
| Board | Mrglblarg | Plural `Grrglplgl`. Distinct from `Mrglrmrgl` (Leaderboard). |
| Shared | Murpro | Recovered from the existing "One shared board" entry. |
| Supplement / Supplemented | Blurgmorglmrgl | Coined 2026-08-04 for the supplemented leaderboard reading. |
| Roll up | Mrgloru | Coined 2026-08-04 — the weekly gather, not a rolling motion. |
| Snapshot | Barglub | Coined 2026-08-04. |
| Data | Gru | Coined 2026-08-04. |
| From | Blarg | Coined 2026-08-04. |
| Find | Grubmarg | Coined 2026-08-04. |
| Row / Rows | Grolgub | Coined 2026-08-04. |
| Edge | Bralmo | Coined 2026-08-04 for the supplemented-row legend. |
| Gain | Roglub | Coined 2026-08-05 for the digest's PUMBILITY gain. The amount won, distinct from `Romr` (gainer), the player who won it. |
| Across | Plglarg | Coined 2026-08-05 for the digest's board-climber line. |
| On | Ur | Coined 2026-08-05 — the preposition, as in "50× AAA on singles". |


### Difficulty and intensity

| English | en-ZW | Notes |
|---|---|---|
| Easy | Mrgl | |
| Easier | Mrrgl | One extra `r`. |
| Easiest | Mrrrgl | Two extra. |
| Hard | Mrglmrgl | |
| Harder | Mrrglmrgl | |
| Hardest | Mrrrglmrgl | |
| Medium | Mmmmrgl | |
| Very | Mrgl | Intensity is carried by the following word's `r` count, not by this word. |
| More / Most | Mrrgl / Mrrrgl | |
| Less / Least | Mgl / Mggl | |

### Function words

English function words have no Murloc equivalent to recover, but the word-count rule means a
seven-word English sentence needs seven Murloc words — so they get coined once and reused rather
than dropped. Kept deliberately short, since the length rule tracks the English.

| English | en-ZW | Notes |
|---|---|---|
| a | a | |
| for | ba | |
| on | ap | |
| to | ro | Not `mo`, which is the negation prefix (`Momurgloo`). |
| one | mrp | The pronoun ("similar to this **one**"), not the numeral. |
| yet | larg | Also carries "still", as in *still isn't enough*. |
| Manual | Blargurg | Coined 2026-08-05 for the score dialog's manual edit heading. |
| Similar | Plglrogrgl | Distinct from `plglro` ("like"), which the *Charts like this* heading already uses. |
| at | og | Coined 2026-08-07 for the title drawer's per-grade rows ("S13 **at** SSS+"). Distinct from `ap`/`ur`, both "on". |
| or | ol | Coined 2026-08-07. |
| not / isn't | bo | Recovered from the file's existing `Bo` negatives; tabulated so the next batch reuses it rather than re-coining. |
| enough | blurg | Coined 2026-08-07. |
| fifty | murgro | Coined 2026-08-07 for *Fifty charts, {0} plate.* — the numeral spelled out, where `mrp` ("one") is the pronoun. Digits stay digits; only a spelled-out English numeral needs this. |

### The download settings batch (2026-08-30)

Coined for the share-card download settings dialog
([download-image.md](specs/chart-intelligence/download-image.md)) and reusable
everywhere. `Roglub` (gain) and `Murp` (plate) come from the tables above.

| English | en-ZW | Notes |
|---|---|---|
| image | Blomurg | |
| card(s) | Gurbl | The chart card, not a playing card. |
| chip | Glomp | |
| boundary / border | Bramglorg | Plural unmarked, like Tool/Tools. |
| color | Grolor | `colored` → `Grolorgro`. |
| glows | Roglurg | |
| dotted | Pogrol | |
| solid | Brolg | |
| combined | Grombrol | `combinable` → `Grombrolgl`. |
| other | Ugmorg | |
| expected | Progl | |
| top | Ropgl | As in `Ropgl 50`. |
| current | Gruglo | |
| value | Grulb | |
| with | Mag | |
| by | Bu | Distinct from `ba` (for) and `bu` is never "be" — that is `bru`. |
| include | Grabmrp | `grab` + `mrp`. |
| run(s) | Blubgro | The play attempt, alongside the es glossary's `intento`. |
| example | Bromgl | |
| remembered | Mromblgr | |
| overrides | Grombul | |
| every | Olga | |
| mode(s) | Morggl | `Morg` (type) + `gl`. |
| fetching | Grubgro | Distinct from `Grubmarg` (find). |
| rendering | Bromurm | |
| of | Ub | Recovered from the existing `#{0} ub {1}`; tabulated so the next batch reuses it. |
| crowd | Murlgrup | The share card's stamp: "Crowd sourced" = `Murlgrup grolba`. |
| sourced | Grolba | |
| all | Ulbog | Distinct from `Olga` (every). |
| projected | Mrglrgo | Recovered from the existing `Projected gains` → `Mrglrgo roglub`; lowercase mid-sentence. |

### The Hardmode batch (2026-09-12)

Coined for the Hardmode board ([hardmode.md](specs/player-progress/hardmode.md)). Note
that **Hardmode is NOT a protected proper noun** — it is not all-caps and it is not on the list in
"Acronyms and brand names stay English", so it takes a Murloc word like any other feature name.

| English | en-ZW | Notes |
|---|---|---|
| Hardmode | Mrglmorg | `mrgl` (hard) + `morg` (type/mode), compounded the way `Grglmrg` (GameTag) is. |
| pool (a top-50) | grogmurgl | `grog` (list) + `murgl` (chart) — the fifty charts, not a swimming pool. |
| hold / held | grogro | The chart a pool keeps. Distinct from `grabmrp` (include). |
| priced by the formula | `blargmurm gogl` | The board tooltip, from the recovered `blargmurm` (formula) + `gogl` (priced). |
| qualify / qualifying | grabmrp | Reuses the download batch's `grabmrp` (include): a qualifying chart is one the list includes. |
| rare / rarest | mrrrglmurp | Built on the `Mrrrgl` (most) intensity form. |
| folder | grogblub | Reuses the existing crew word's shape; a folder is a gathering of charts. |
| week / weekly | murm | Coined here; distinct from `Murgromurm` (Sunday). |
| Sunday | Murgromurm | `murgro` (fifty → the numeral form, reused as the ordinal marker) + `murm` (week). |
| import | grabgru | `grab` + `gru` (data). |
| worth / value (verb) | gogl | Reuses the calculator batch's `gogl` — Murloc does not mark price from worth. |
| group | grogblub | One word with folder, as Tool/Tools is one word. |

### The PUMBILITY calculator batch (2026-08-16)

Coined for `/PumbilityCalculator/{mix}` ([pumbility-calculator.md](specs/player-progress/pumbility-calculator.md)) and
reusable everywhere. Its formula vocabulary is the part most likely to recur.

| English | en-ZW | Notes |
|---|---|---|
| base | gogl | The formula's `Base(level)`. Also the verb — *priced / pays / costs* all read `gogl`, since Murloc does not mark the difference. |
| formula | blargmurm | |
| multiplier / modifier | murmgrog | |
| bonus | roglubgl | `roglub` (gain) + `gl`. |
| floor (a grade's) | blogl | Distinct from `grogl` (ceiling). |
| ladder | gropla | A rung of it is `grop`, which also carries *step*. |
| exchange | blorg | The exchange rate is `blorg mrglrg` — `mrglrg` (rating) doubles as *rate*. |
| worth | gromb | The adjective. The noun *value* stays `grumb`. |
| buys / bought | blogub | What scoring buys, in levels. |
| push / pushing | gruplo | *Push levels* — the imperative the answer section leads with. |
| band | grolgub | Shares the word with *row*, which is what a band is on the page. |
| population | morpgro | `morp` (player) + `gro`. |
| sweep (the nightly job) | grrgro | |
| axis | plagub | |
| curve | grulub | Quadratic doubles it: `grulubgrulub`. |
| span / gap | grulm | |
| tiebreaker | grulmplub | |
| magnified | grrglgro | |
| lever | graplub | |
| ⚠ a lone grade letter | Ｓ Ｄ Ｃ Ｆ | **Fullwidth**, when the letter stands alone as game notation (*the S grades*, *a D pays*, *S + D*). A bare Latin `S` or `D` is a one-letter English word to the alphabet ratchet, and a Murloc syllable in its place would stop naming the grade. Grade names of two or more characters (`AA`, `SSS+`) are already exempt as acronyms. |

## The score calculator batch (2026-08-24)

Coined for `/PhoenixCalculator/{mix}` (PSCALC-006, PSCALC-007, PSCALC-013, PSCALC-014, PSCALC-015, PSCALC-016, PSCALC-017, PSCALC-018, PSCALC-019).

| English | en-ZW | Notes |
|---|---|---|
| judgement / judgements | murmgrgl | `murm` + `grgl`. The five result-screen counts as a family. |
| note / notes | glub | The judgement unit; distinct from `Mrgl` (song). |
| hold / holds | gurg | Also the verb — *hold everything*. |
| tick / ticks | prgl | A hold's judgement beats. `Gurg prgl` is a hold tick. |
| tap / taps | prub | The stepped half of the split. |
| play / plays / played | lurg | Recovered from the existing `Lurg murgl gropmur`. |
| point / points | mrglublgl | Score points, as in `{0} points`. |
| best / bests (records) | mgrlgmrg | Reuses the Score plural — a best IS a score row. |
| half | blugro | `mid-` compounds ride it: `blugro-grulm` (mid-segment). |
| median | blugrogl | `blugro` (half) + `gl`. |
| distribution / spread | grulgro | |
| machine (the cabinet) | murgmorg | |
| rounds down | groglo blogro | `groglo` (rounds) + `blogro` (below/down). |
| earned / gained | grabgro | From `Grab` (get); `bo grabgro` is "not earned". |
| loss / lost | mrglagro | `mrgla` (miss) + `gro` — what missing costs. |
| ceiling | grogl | Already the floor's opposite (`blogl`). |
| simfile(s) | murglgru | `murgl` (chart) + `gru` (data). |
| estimate / estimates / inferred | blogub / blogubgro | From `blogub` (reverse-engineered/derived). |
| ⚠ `MR_WEQ` and `daryen` | (protected) | The formula credits — added to the ratchet's proper-noun list; the underscore keeps `MR_WEQ` from reading as an acronym. |
| ⚠ `900k`-style numbers | 900,000 | A trailing lowercase `k` is a one-letter English word to the ratchet — Murloc writes the number out. |

## Process for future batches

1. A new en-US key gets an en-ZW value **in the same pass**, like every other locale.
2. Reuse a term from the tables above if one applies; otherwise coin from the syllable inventory
   and add the new word to this doc.
3. Run `dotnet test ScoreTracker/ScoreTracker.Tests/ScoreTracker.Tests.csproj` — the alphabet
   ratchet fails the build on any letter outside `a b g l m o p r u`, so a mangled-English value
   cannot merge.

## Known issues

- `LIVE` and `LAMP` are English words that survive as all-caps tokens under the acronym rule.
  Both are domain shorthand and read as a shout in any language; left deliberately.
- The 2023 originals contained three joke shout-outs to real people (`MR_WEQ`, `daryen`) and left
  the word `votes` in English in two entries. Those keys have since been deleted as orphans, so
  the jokes are gone. If they are wanted back, they need new homes rather than restored keys.

## PUMBILITY peers (Phoenix 2 projection, 2026-08-16)

| English | en-ZW | Notes |
|---|---|---|
| Peer / Peers | maglmurp | Recovered from the existing `#{0} of {1} peers` (`maglmurp`); `PUMBILITY peers` is `PUMBILITY maglmurp`. Distinct from `Murgmorp` (rival) and `Morp` (player). |
| Pool | blubgro | Recovered from the existing `Pool` → `Blubgro`; lowercase mid-sentence. |
| within | arglblgrl | Recovered from `within 1 level` → `arglblgrl 1 grorpmurm`. |
| full | mrglmr | Recovered from `Full board` → `Mrglmr mrglblarg`. |
| projection / projections | purgmorgl | Recovered from `{0} have no projection` → `purgmorgl`. |
| show / shown | romorg / blgrlargl | `Romorg` from `Show fewer`; `blgrlargl` (shown) from the score-history line. |
| than | grogrgl | Recovered from `More than 75%` → `Mrrgl grogrgl 75%`. |
| them / their | grglblarg | Recovered from `kept their level` → `grglblarg grorpmurm`. |
| stand (on) | morggrrgl ap | `morggrrgl` from `Where you stand`; `ap` is the existing "on". |
| Peers IQR | Maglmurp IQR | The `/Pumbility` targets' column. `IQR` is an acronym and rides through as one. |
| From {0} peers | Romurg {0} maglmurp | `Romurg` from `From {0} scores` → `Romurg {0} mgrlgmrg`. |

## Stage breaks and max combo (2026-08-17)

Coined for [score-history.md](specs/score-ledger/score-history.md) — the session
row, the chart journey and the admin backfill.

| English | en-ZW | Notes |
|---|---|---|
| Stage break | Mrpmurg arglglorg | `Mrpmurg` (stage) + `arglglorg` (break), both recovered — the compound is what a Murloc calls a song that stopped. Distinct from `Morgl` (broken), which is a run that failed and finished. |
| in (how far through) | gropmur | Recovered from `On charts you've never passed` → `Lurg murgl **gropmur**` — the "through/into" sense, not the preposition `ap`/`ur` (on) or `og` (at). `31% gropmur` is 31% of the way in. |
| max (superlative) | gro | Recovered from `Max combo` → `Gro grogrgl`. Reused for `Backfill max combos` → `Mrglrglmrp gro grogrgl`. |
| re-solve / recalculate | mrgrglmurm | Coined for the backfill's snackbar; `mrg` (again) + `rglmurm`. |
| judged | blgrlmurgro | Coined 2026-08-17 — a score the game handed a breakdown for. |
| note (a step) | roblub | Recovered from the life-calculator's `clean notes` → `plglmurm **roblub**`. |
| history | lurgmrmorg | Recovered from the existing `History` entry. |

## The peers page batch (2026-08-18)

| English | en-ZW | Notes |
|---|---|---|
| Prevalence | Murgroblarg | Coined for the Phoenix 2 Play page's grouping — how much of the peers' pools a chart accounts for. |
| Variability | Blgrlmurm | `blgrl` (split) + `murm`. The five levels build off it: `Mrgl Grrrogmurm` (very consistent), `Grogmurm` (consistent), `Argmurg` (mixed), `Blgrl` (split), `Mrgl Blgrrrl` (very split) — intensity rides the repeated `r`, the owner's own device. |
| repriced | murgroblub | Coined for the carried Phoenix 1 line. |
| weighted sum | murmgro grubgro | `murm` (weight, from Weekly's `Murmmr`) + `gro`; `grubgro` is the sum. |
| overlap / in common | grogblub | Coined for the roster's column and the compare strip's tile. |
| and | ap | Recovered from the existing "on" — Murloc does not distinguish them. |
| here | ap | Same word; position is carried by word order. |

| there | gro | Coined alongside it for the carried line. |
| most | mrrgl | Recovered from `More than` → `Mrrgl grogrgl`. |
| below / under | glub | Coined for the roster's window and the waiting room, opposite `mrrgl` (above/most). |
| worth / value | grumb | Recovered from `Value` → `Grumb`. |
| target | murgroblub | Reused from `repriced` — a Murloc names the thing by what it does to the number. `PUMBILITY Targets` is `PUMBILITY Murgroblub`. |
| Highest / Lowest | Mrrglmrrgl / Glubglub | The doubled root is the superlative, the owner's own repetition device: `mrrgl` (most/above) and `glub` (below). `Mrgl Mrrgl` is very high; `Mrrgl` alone is high. |
| only | ub | Recovered from `#{0} of {1}` → `#{0} ub {1}` — the same particle carries "of" and "only". |

## The video sides batch (2026-08-24)

Coined for the chart-details side caption (VIDEO-006, VIDEO-007, VIDEO-008, VIDEO-009, VIDEO-010) — the two
screen-reader sentences are the feature's only strings. `is`/`the` reuse the comment-translation
batch's same-day recoveries (`lu`/`a`) rather than re-recovering their own — the legacy file
also attests `urg`/`la` in older values, but one word per English word wins going forward.

| English | en-ZW | Notes |
|---|---|---|
| side (of a video) | blgrlgro | `blgrl` (split) + `gro` — one half of the split frame. |
| right (direction) | rulurg | Pairs with the recovered `Rolurg` (the existing `Left` key). |

## The comment-translation batch (2026-08-24)

Coined for the translated-comment display and `/Admin/Translations`. `Grorglrgl` (Original),
`Lurggrgl` (Queued), `blurgl` (read), `romorg` (show), `marogl` (wait/Waiting), `bomo` (nothing),
`lu` (is), `a` (the), `blub` (are), `grab` (take), `murgm` (what), `mrgla` (ago), `grrglmrgl`
(day/days), `grogl` (hour — and ceiling, the file's own established double), `blurpgl`
(comments) and `blarg` (from) are recoveries from the existing file; everything below is new.

| English | en-ZW | Notes |
|---|---|---|
| translate / translation | blubmurm | The root. `Blubmurmgl` (translated), `Blubmurmgrgl` (Translations), `roblubmurm` (re-translate). |
| text / texts | blubgrgl | The pipeline's unit of work. |
| queue (verb) | rolurggrgl | `ro` (again) on the recovered `Lurggrgl` (queued). |
| submit / submitted | blubgrog | |
| collect / collected | groglub | |
| pipeline | groplurg | |
| parked | bloparg | |
| key (a credential) | grub | |
| configured | groblarg | |
| drain | gurgro | |
| now | bam | |
| flight (in flight) | glomurg | `Gropmur glomurg` — the recovered "through" preposition carries "in". |
| last (most recent) | lug | |
| spend / spent | grumgl | |
| committed | groblub | |
| against | apgrog | |
| budget | grumbgrog | `grumb` (value) + `grog`. |
| fuse | bruglub | |
| bug | bugl | Not `blub`, which the file already uses as the be-verb. |
| before | bagrol | |
| raising | uplub | |
| if | ob | |
| it | ug | |
| they | ulg | |
| so (with the result that) | op | The thin-band note's connective, reused. |
| there | gorp | |
| new | rogl | |
| night / nights | plglmurg | Plural `plglmurgrgl`; `plglmurgmr` (nightly) already existed. |
| coming (the coming nights) | bamgrol | `bam` (now) + `grol`. |
| rolling (a rolling window) | grolur | |
| recent | rublarg | |
| failures | morglrgl | Plural of the established `Morgl` (broken). |
| refresh | roglurg | |
| everything | algrog | |
| confirm | gromarg | |
| reporter | blargmorp | `Blarg` (report) + `morp` (player). |
| saw | blomorg | |
| never | molarg | `mo` (negation) + `larg` (yet). |
| oldest | glorgglorg | The doubled root, the owner's superlative device, on `glorg` (old). |
| mid- | mog | `mog-groplurg` is mid-pipeline. |
| batches | bloglrgl | |
| running | grogrol | |
| can | gab | Not `gam`, which the file already uses as "how". |

## The thin-band note (2026-08-20)

Coined for the `/Pumbility` evidence note (PERSTL-012, PMBPLAY-011) — the line that says the peer band is too small
for the five-peer floor.

| English | en-ZW | Notes |
|---|---|---|
| so (therefore) | op | The connective. Distinct from `ap` (and/on/here), which joins rather than concludes. |
| two | blurg | Straight from the syllable inventory. English spells this one out rather than using a numeral, so it needs a word; `5` in the same sentence stays a digit as always. |
| five | blugro | `blub` + `gro`, following `blurg`. Same reason. |
| expect | Blarggro | Coined rather than reusing `Murgblarg` (insights/activity), which already means something else. |
| reach (a level) | murgro | What a player does to a level they are climbing toward. Distinct from `grubmarg` (clear), which is what they do to a bar. |

## Energy (2026-09-01)

Coined for the `/Pumbility` Energy chip (PERSTL-012, PMBBRK-004, PMBPLAY-013, PMBPLAY-014) and its three
options. Reused, not re-coined: `gam` (how), `blub` (you), `lurg` (play), `grorplurg` (today),
`mrglrgo` (projected), `mrglrgl` (score), `roglub` (gain), `morp` (your), `maglmurp` (peers),
`grorpmurm` (level), `murgro` (reach), `blgrl` (my), `mrrgl` (top), `lurggrgl` (good), `grarg` (great). The two
option keys are `Energy: Good` and `Energy: Great` — the English copy is the bare word, the key carries the register
because `Good`/`Great` are the judgement names' keys — and their Murloc values are the established `Lurggrgl` and `Grarg`.

| English | en-ZW | Notes |
|---|---|---|
| energy | glorgur | `glorg` + `ur`. |
| game (as in "top of my game") | grogmur | `grog` + `mur`. |
| every | algro | The root of the established `algrog` (everything). |
| this | grogl | |
| page | plglur | |
| reads (draws its numbers from) | rorgmo | |
| three | grurg | Follows `blurg` (two) and `blugro` (five). |
| four | glurg | Same. |
| middle | mogrgl | On the established `mog` (mid-). |
| beat (outscore) | grrgl | |

## The pool window (2026-09-01)

Coined for round eight of the PUMBILITY overhaul (PERSTL-011, PMBPLAY-007): the
`/Pumbility` ledes, the Breakdown's stat block and the tier list's caption stop naming a band of
three levels and name the window on the pool of the type instead — 500 below and 250 above yours.
Reused, not re-coined: `blubgro` (pool), `maglmurp` (peers), `arglblgrl` (within), `glub` (below),
`mrrgl` (above), `morg` (type), `gurg` (hold), `mrglmr` (full), `algro` (every → each), `murm`
(band → window, as in `Grorpmurm murm`), `morp` (your, and yours), `ap` (and). The seven rung-band
sentences are retired with their keys.

| English | en-ZW | Notes |
|---|---|---|
| whose | murpo | `murp` + `o`. |
| sits (within a range) | mrogl | Straight from the syllable inventory; distinct from `morggrrgl` (stand). |
| is | arg | The copula, for `your singles pool is {0}`. Not `ur` (on) or `og` (at). |
| Pool window | Blubgro murm | The Breakdown's label; `murm` is the same word `Level band` uses. |
| standard (the level you hold) | rorg | Reused from *average* — a Murloc does not split the two. |

## The title-progress pointer (2026-09-05)

The Phoenix 2 tier list's folder-title track is retired (TIERS-020) and
its six sentences go with it. One line points at the PUMBILITY page instead. Reused, not re-coined:
`Grrglgro` (search, standing in for *looking for*), `ba` (for), `mrgl` (title), `mrglrlgl`
(progress), `Romorg` (see), `plglur` (page). `PUMBILITY` is protected, and *the* is dropped the
way `See the Score breakdown` already drops it.

### The March of Murlocs batch (2026-09-05)

Coined for Slice 4a of the March of Murlocs overhaul (MOM-015, MOM-023,
MOM-025) — the Season page, the Session Breakdown, the seasons dialog and the share card. Established words
reused as-is: `Orgab` (session, number unmarked — the recovered singular; the older `Glorgmaglgro` plural
is not re-coined for new strings), `maglgrgl` (season, recovered from *Next season*), `Mrglblarg` /
`Grrglplgl` (board / boards), `Murgl` (chart), `mrglublgl` (points), `Mrglrgl` (score), `Rorgl` (grade),
`Grorpmurm` (level), `Groggl` / `Mrglrlgl` (Doubles / Singles), `lurg` (play / played), `Morp` (player),
`Murgmorp` (rival), `Rorg` (average), `Momorp` is new below. *March of Murlocs* itself stays the recovered
`Urgmr mrgl Murlocmrp`.

| English | en-ZW | Notes |
|---|---|---|
| downtime | Morgglgrgl | `Morggl` (rest, from *Rest Time* → `Morggl Grglmrgl`) + `grgl`. One word, like the English. |
| rest (in a row's stat line) | morggl | The bare root, lowercase mid-line. |
| balanced (level) | grulmgro | `grulm` (span) + `gro` — the level the balance settled on. |
| folder | glargub | |
| frozen | brolgro | `brolg` (solid) + `gro`. |
| scoring | mrglrglurg | `Mrglrgl` (score) + `urg`. |
| tables (scoring tables) | mrpblarg | Lowercase of the recovered `Mrpblarg` (Table). |
| re-rated | mrgmrglrg | `mrg` (again) + `mrglrg` (rating). |
| re-cut | mrggrolub | `mrg` (again) + `grolub` (cut). |
| priced (as) | gogl (gam) | `gogl` is the recovered *base / priced*; `gam` doubles as *as* and *how*. |
| multiply | murmgrogla | From `murmgrog` (multiplier). |
| total | ulboggrog | `ulbog` (all) + `grog`. |
| nobody | Momorp | `mo` (negation) + `morp` (player). Title-case at a sentence start. |
| past (seasons) | glorg | The `glorg` (old) of the recovered `glorgglorg` (oldest). |
| this | blu | Recovered from the existing *This tool* → `Blu Rorgl`. |
| current | gruglo | Recovered from the download-settings batch. |
| ended | lurgblub | Recovered from *Your session ended.* |
| starts | grolp | |
| runs (on) | grogrol (ap) | `grogrol` is the recovered *running*. |
| plan / planner | Plagrub / Plagrubgl | |
| record (verb) | Blubgrorp | Recovered from the existing *Record*. |
| draft | Grubrogl | Not `blubgrog`, which is *submit*. |
| watch | Blomorg | Recovered from *saw*; a Murloc watches with the same word. |
| pace | Grulgrog | |
| length (of a song) | Grulm | The recovered *span*, title-cased for the column. |
| at (a clock time) | og | Recovered. |
| second (of time) | rogro | Recovered from *Points Per Second* → `… Rogro`. `mrglublgl/rogro` is pts/s. |
| min (minute, abbreviated) | rglrgl | Short of the recovered `Rglrglgrorp` (Minutes). |
| lvl (level, abbreviated) | grorp | Short of `Grorpmurm`. |
| day / days | gralp | |
| left (remaining) | lurgo | |
| ahead / behind | urgrog / glubrog | `urg` (up) and `glub` (below) on `rog`. |
| higher / lower | mrrglgro / glubgro | The comparative rides one extra `r`, as the rules say; *lower* rides `glub`. |
| worst | glubglub | The doubled root, the owner's superlative device — `Glubglub` is already *Lowest*. |
| gap | grulm | Recovered *span / gap*. |
| first (worst gap first) | murpargl | Recovered from *newest first* → `… murpargl`. |
| both | blugrob | |
| now / then | bam / bamglorg | `bam` is recovered; *then* is `bam` + `glorg` (old). |
| them (the other player) | grglblarg | Recovered *them / their*. |
| unknown | Moblargub | `mo` (negation) + `blargub` (known). |
| won | murgrab | Not `grabgro` (earned) — a win is its own word. |
| sat out | blorgo | |
| open / opens | urgrolp | |
| own (its own boards) | ubgro | |
| system (a rating system) | grogpla | |
| settled | groblub | Recovered *committed*. |
| tuned | grulubgro | From `grulub` (curve). |
| bank (points) | grubgrab | `grub` + `grab` (get). |
| stamina ladder | gromrgrgl gropla | Both recovered. |
| quarterly | murgrogl | |
| set up | groglurg | |
| check back | mrglurg bagro | `bagro` is *back* (the direction); `bagrol` stays *before*. |
| dashed (line) | pogrol | The dotted-line family: `Pogrol` is the recovered *dotted*. |
| derived / estimated | blogub | Recovered. |
| hand-entered | blargurg | Recovered *Manual*. |
| order (play order) | groglar | |
| changed | grolurg | |
| came from | grolm blarg | `blarg` is the recovered *from*. |
| closing (chart) | grorp | Recovered *Close*, lowercase. |
| clean / cleanest | plglmurm | Recovered from *clean notes* → `plglmurm roblub`. |
| ordinal suffix (1st, 2nd, 3rd, 4th) | bo | One suffix for every place: Murloc does not decline. `{0}bo`. |
| it | ug | Recovered. |
| yet | larg | Recovered. |

## The API usage counters (2026-09-06)

The maker console's three key phrases ([tool-insights.md](specs/community-tools/tool-insights.md)): what a key was used
for, how often it hit the limit, and how many requests bounced after it expired. Reused, not
re-coined: `Grub` (key, from the table above), `murgblarg` (calls), `murgm murmo` (rate limit,
the existing *Rate limited*), `murgloo` (expired, from *Expires*), `blorp` (rejected). `API` is an
acronym and stays. The three retired keys took `Grorp {0} murgl` with them — `murgl` is *chart*,
which is what the old *Rate limited {0} times* was counting in.

| English | en-ZW | Notes |
|---|---|---|
| hit (a limit) | bomp | Coined. |
| times (occurrences) | plurgl | Coined; never `murgl`, which is *chart*. |
| requests | gramurg | Coined; distinct from `murgm` (used). |

### The Rules page batch (2026-09-06)

Coined for the Rules page (MOM-024, MOMPLAN-014) — the rules of
record and the section's explainer — plus the keep-the-better messages on the record page (MOMREC-005, MOMREC-011, MOM-012). The MoM
batch above is reused wholesale (`Orgab`, `maglgrgl`, `Mrglblarg`, `Murgl`, `mrglublgl`, `Mrglrgl`, `Rorgl`,
`Grorpmurm`, `Morgglgrgl`, `grulmgro`, `glargub`, `brolgro`, `mrpblarg`, `murmgrog`, `Momorp`, `Plagrubgl`,
`Blubgrorp`, `Blomorg`, `Grulm`, `og`, `rogro`, `gralp`). Song names are not protected nouns, so the FAQ's
Banya and Paradoxx are rendered as words (`murgmrogl`, `blu murgl S26`) and the owner's handle is written
as the protected `DrMurloc`.

| English | en-ZW | Notes |
|---|---|---|
| rules | murpgl | `murp` + `gl`. |
| works (how it works) | grogrolg | `grogrol` (running) + `g`. |
| window (the 1:45) | glargrog | An opening; `glarg` + `rog`. |
| buzzer | brglbrgl | The doubled root is the noise. |
| clock / timer | grglmrglub | `grglmrgl` (time) + `ub`. |
| timed | grglmrglurg | The verb form on `urg`. |
| hour | grogl | Recovered from *1 hour 45 minutes*. |
| minutes | rglrglgrorp | Recovered. |
| song | mrogl | |
| full song | ulbog mrogl | *whole song*. |
| short cut / remix | glubgrulm / mrgmrogl | *short span* / *again-song*. |
| arcade (a song; a place) | lurgglargub | The place is the same word. |
| finish | lurgblubgl | `lurgblub` (ended) + `gl`. |
| classic | glorgurg | `glorg` (old) + `urg`. |
| ties | blugrobgro | `blugrob` (both) + `gro`. |
| earlier | glorggro | `glorg` + `gro`. |
| quarter / calendar | grgrogl / gralpblarg | |
| Winter / Spring / Summer / Fall | Brolggrgl / Glorgargl / Murgargl / Blubargl | |
| month | mrglgralp | *many days*; the month ranges are `Mrglgralp 1 – 3`. |
| modifiers | murmgroggl | From `murmgrog` (multiplier): a thing that changes the play. |
| random / mirror | grogurg / blomorgl | |
| broken (score) | brglurg | `brgl` (break) + `urg`. |
| stage break | glubbrgl | `glub` (down) + `brgl`. |
| plate / plates | plglub | |
| face value | gogl ulbog | *priced whole*. |
| passing | lurgurg | |
| co-op | Groggrob | |
| video | blomorgmurgl | *watch-thing*. |
| publishing | blubgrogurg | `blubgrog` (submit) + `urg`. |
| delete | glubgrob | |
| import / play history | grubmurgl / lurg glorg | |
| by hand | gam gurg | |
| questions | Arglrub | `argl` + `rub`. |
| meta | murmglarg | |
| stopwatch / countdown | grglmrglub / grglmrgl glub | |
| operator menu | mrgloprgl murpblarg | |
| game over | lurgblub | The recovered *ended*. |
| friends | blugrobmorp | *both-player*. |
| abusing / nerf | glubgurg / glubgrog | |
| knowledge / planning | blargub / plagrubg | |
| risky | brglgro | `brgl` + `gro`. |
| cheats | glubmurm | |
| scheduling / slots / swap | plagrubgrgl / glargrog / grobmurg | |
| worthless | moglarg | `mo` + `glarg`. |
| straight line / climb | grolpgrgl / urggrog | |
| ladder | urgblarg | |
| perfect game | Ulboglurg | *whole play*, title-cased as the plate's name. |
| baseline | gogl grglmrgl | *priced time*. |
| example / worked | blomorgub / grogrolgro | |
| bonus / stamina | urgmrglublgl / murgbrolg | *up-points* / *strong-solid*. |
| stacks / grows / fast | urgurg / urggro / grogrog | |
| number | grorp | |
| page | mrpglargl | |
| step (into a song) | lurggl | |
| premium / event mode | urgmurm / Argl murm | |
| misses | moglub | |
| encourage | urggab | |
| already / better | gab / mrrglgro | `mrrglgro` is the recovered comparative *higher*. |
| replaced | grobmurg | The recovered *swap*. |

### The newcomer card (2026-09-06)

The Season page's card for a viewer who has never published a session (MOMPLAN-002, MOM-019, MOM-020). Reuses the Rules-page
batch throughout; two new words: *new here?* is `Murpargl ap?` (`murpargl`, the recovered *first / newest*,
as *first time*) and *read* is `Blomorg` (the recovered *watch / see*, which is how a Murloc reads).

### Recording and planning, slice 4b (2026-09-06)

Submit, the journal import dialog, the Planner and the My Sessions on-ramp (MOMREC-003, MOMREC-004, MOMREC-008, MOMREC-009, MOMREC-010, MOMREC-011, MOMPLAN-010, MOMPLAN-011, MOMPLAN-013, MOMPLAN-014, MOMPLAN-017, MOMPLAN-018, MOMPLAN-020, MOMPLAN-022). A session's own vocabulary is above; these are the terms the write surfaces added.

Built from the standing syllables; `rogro` (a second of time) already existed and is what `mrglublgl/rogro` (points per second) is made of.

| English | en-ZW |
|---|---|
| draft (an unpublished session) | grublab |
| record book | mrrgl brulb |
| set | grolp |
| rest chart | grolm murgl |
| finisher | grolmurgl |
| window (the 1:45) | grolab |
| push (how hard) | brglgro |
| publish | blomorg |
| import | grumla |
| closing chart | grolm murgl |

## The Rarity grouping (2026-09-11)

Coined for the `/Pumbility` Play page's third grouping (PMBPLAY-012, PMBPLAY-013, PMBPLAY-018): the
option, its lede, the six band names, the caption and the Table's column. Reused, not re-coined:
`maglmurp` (peers), `murgl` (chart), `glargub` (folder), `mrgloru` (hold / keep, recovered from *No peer
holds it*), `lurg` (played), `bu` (by), `ub` (of), `mgl` / `mggl` (less / least), `grogrgl` (than), `ol`
(or), `mrrgl` (over), `ap` (and), `algro` (every), `gropmur` (in), `a` (the), `murgablar` (build,
recovered from the peers lede), `blarg` (from), `mag` (with), `mrp` (one), `murpargl` (first), `og`
(at), `blugro` (half), `ug` (it), `morp` (your).

| English | en-ZW | Notes |
|---|---|---|
| Rarity | Mgglurg | `mggl` (least) + `urg` — how few keep it. |
| Kept | Mrgloru | The recovered *hold*, title-cased as the column and the band names' first word. |
| counts (a folder counts) | grorpgl | `grorp` (number) + `gl`. |
| when | ob | The recovered *if*; a Murloc does not split the two. |
| these | blu | The recovered *this*; number unmarked. |
| likely | murgab | Coined for the lede's *these are likely to be the hardest charts to score*. `bru` (be), `mrrrglmrgl` (hardest), `grorpmurm murm` (level range) are all recovered. |

## The level spread (2026-09-11)

Coined for the PUMBILITY Breakdown card's level spread (PMBBRK-013): the caption, the tile's peers line, the legend, the tooltip and each column's screen-reader label.
Reused, not re-coined: `maglmurp` (peers), `morp` (your, and yours), `blub` (you), `mrgloru` (hold, as the Rarity grouping
recovered it), `algro` (each), `grorpmurm` (level), `gropmur` (in), `ropgl 50` (top 50), `blugrogl` (median),
`mogrgl blugro` (middle half), `mrrgl grogrgl` (more than), `mr mggl` (at least, from *At least*),
`mggl ro mrrrgl` (*fewest to most*, on *least* and *most*), `plglro` (like), `bomo` (nothing, here
*none*), `gam` (how), `mrogl` (sits), `blarg` (from) and `urgmrmurg mrglblarg` (official board).

| English | en-ZW | Notes |
|---|---|---|
| who | murpo | The word for *whose*: a Murloc does not decline it. |
| that (that many) | argo | Coined. |
| many | mrgl | Recovered from *month*, `mrglgralp` (*many days*). |
| where | gorpo | `gorp` (there) + `o`. |

## The title cohort (2026-09-12)

Coined for the PUMBILITY Breakdown card's band selector and its count
(PMBBRK-008, PMBBRK-009, PMBBRK-010, PMBBRK-014), where the card stops comparing you against
your peers and compares you against the players holding your title. The spread's own words are the
level-spread batch above, unchanged; `maglmurp` (peers) leaves this card entirely, and `grglblarg`
(them / their) is what took its place. Reused, not re-coined: `Mrgl` (title), `Morp` (player, and
your), `mrgloru` (hold), `ug` (it), `Mrpmurg` (clear), `urgro` (against), `Lurgplglgrgl` (compare) and
`Glorgmurplurg` (compared), `ulbog` (all), `ub` (of), `a` (the), `mrp` (as, and one), `mrglmr` (full),
`rorg` (average), `ropgl 50` (top 50), `blarg` (from), `urgmrmurg mrglblarg` (official board), `bu`
(by), `morg` (type) and `grorpmurm` (level).

| English | en-ZW | Notes |
|---|---|---|
| own | oblug | Coined for *Your own title* — the band you stand on rather than one you picked. |
| holder | mrglorup | `mrgloru` (hold) + `p`, the way `Morp` (player) ends. The one who holds the title. |
| instead | ugmorgru | On `ugmorg` (other) — a Murloc names the swap by what it swaps to. |

**Addendum (same day).** The selector's group heading names the gem, so its lines read *All Levels* and *Level 1*
rather than the gem six times, and the entry for "your own" went away — the selector simply starts on the band that
was read. `Ulbog Grorpmurm` (All Levels) is the recovered `ulbog` (all) on `grorpmurm` (level); `Grorpmurm {0}`
(Level {0}) already existed. `Morp oblug mrgl` (Your own title) retires with the entry, but `oblug` stays in the
table — a coined word is not un-coined by one string leaving.

**Second addendum (same day).** The clear-the-level button went — the gem is a line in the selector, so a second
control for it only asked which one was which — and `Mrpmurg a grorpmurm` (Clear the level) and `Lurgplglgrgl
urgro ulbog ub {0} ugmorgru` (Compare against all of {0} instead) retire with it. `ugmorgru` (instead) and
`urgro` (against) stay in the tables; a coined word is not un-coined by one string leaving.

## Discord title roles, the player's opt-out (2026-09-14)

Twelve strings for `/piu roles off` and `/piu roles on` and the fourth line under *When a role is
given* (ROLES-010, ROLES-020, ROLES-021). Reused as-is:
`Gromurp` (your), `Grolurg` (done), `Murpmurm` (saved), `Mrglurg bam` (check now), `Murpgl` (bot),
`Blubmurg Murmargl → Roglubrgl` (Server Settings → Roles), `roglub` / `roglubrgl` (role / roles),
`mrgl` (title), `blubmurg` (server), `bagro` (back), `grorpmurg` (above), `olga` (everyone),
`grogmurgl` (who), `Blub` (you), `bo` (the negation). `PIU Mgrlgmrg` (PIU Scores) keeps the acronym
and pluralizes Score. The command literal is never inside a value — it rides in as `{0}`/`{2}`, which
is also what lets every other locale print the real command.

| English | en-ZW | Notes |
|---|---|---|
| here | urgbam | Coined; not `grogl`, which is Hour. |
| again | rurg | |
| until | murlo | |
| run (a command) | murgrab | Distinct from `grabmurp` (hand out / give out), which the older strings already use for both. |
| me / my / I | grum | One word for the first person, like Tool/Tools. |
| get | grolgo | Not `Grolub`, which is Publishes. |
| already | amrog | |
| but | mor | Not `Blub`, which is You. |
| could / can | grarg | `bo grarg` = couldn't. Not `ulbog`, which is All. |
| probably | prgloru | |
| admin | grogmurpl | On `grogmurgl` (who) — the one who decides. |
| nightly | molgurg | `Mrglurg molgurg` = the nightly check. Not `murm`, which is week. |
| first | murgo | |
| know | morgrol | Not `Rorgl`, which is Grade. |
| we | glub | |
| them | murgloru | |
| by hand | mag bragl | |
| from | urg | |

## The Hardmode switch and the difficulty glow (2026-09-16)

Nineteen strings for the Hardmode switch, the Sessions banner, the glow's two ends and the Discord
card's Hardmode rungs (ACCOUNT-007, ACCOUNT-014, HARDMODE-014, HARDMODE-015, HARDMODE-016, HILITE-019, BIGWIN-006, HMLIST-006, HMLIST-010, HMLIST-011). **Nothing
was coined.** A first draft borrowed words the file already spends on something else — `grolub`
for *slice* is Publishes, `urgrog` for *over* is ahead, `glargrog` for *place* is the MoM window — and
re-coined two it already had (`brolgur` beside `urblarg` for *real*, `murglmurm` beside
`Glorgmurpgrrgl` for *difficulty*), so each went back to the word the file already used. The ones
below were in the resx but in no table, which is how the draft missed them; they are tabulated so the
next batch finds them. Reused from this doc as-is:
`Mrglmorg` (Hardmode), `grogro` (hold), `grabmrp` (qualify), `mrrrglmurp` (rarest), `grogblub`
(folder), `murm` (week), `Murgromurm` (Sunday), `blargmurm` (formula), `gogl` (priced), `grorp`
(number), `grorpgl` (counts), `mrgloru` (kept), `mrgrglmurm` (recalculate, for *rebuilt*), `romorg` (show), `Roglurg`
(glows), `Glorgmorg` (feed), `Gurbl` (card), `gromurp` (your), `a` (the), `ap` (on, and), `ro` (to),
`op` (so), `argo` (that).

| English | en-ZW | Notes |
|---|---|---|
| difficulty | glorgmurpgrrgl | Recovered from *Difficulty* and *Shown Difficulty*. |
| place (a board place) | blgrlmagl | Recovered from *Place* and *Best place*. |
| real | urblarg | Recovered from *real charts* and *real plays*. |
| either way | arplo bam | Recovered from the Community Tools announcement (*visible on PIU Scores either way*). |
| slice | grop | Recovered from the Hardmode tab's own *the rarest slice of every folder*. |
| over (priced over) | grglglorg | Recovered from *PUMBILITY over time*. |
| in | gropmur | Recovered from *{0}% in* and *#{0} in your Hardmode*. |
| stay / stays | murmo | Recovered from the same announcement (*Your scores stay visible*). |
| session / sessions | orgab | Recovered from *Session*; number unmarked, like Tool/Tools. |
| on (switched on) / Turn On | gorb | Recovered from *Turn On* and *Auto Submit On*. Distinct from `ap`, the preposition. |
| off (switched off) | morg | Recovered from *Off*. Shares its spelling with `Morg` (Type), as `Mrgl` is both Easy and Song. |
| same | plom | Recovered from *Worth about the same*. |
| nobody | bomorp | Recovered from *nobody* and *held by nobody*. |
| highlight / highlights | Murmmurmgro | Recovered from *Community Highlights*. |
| green | gromurg | Recovered from the rarity ramp (*grey → silver → green*) and the folder-heat legend. |
| red | ro | Recovered from the folder-heat legend (*ro = Mrglrlgl*). Shares its spelling with `ro` (to). |

## The presence graph (2026-09-16)

Coined for the chart page's PUMBILITY presence graph ([pumbility-presence.md](specs/chart-intelligence/pumbility-presence.md)):
the caption, the folder rating line, the axis labels, the legend and each title's tooltip. Reused, not
re-coined: `mrgloru` (hold), `gropmur` (in), `ropgl 50` (top 50), `grglblarg` (their), `gromurp` (your),
`Blub` (you), `arg` (is), `ug` (it), `bo` (not), `mo` (no), `Momorp` (nobody), `larg` (yet), `a` (the),
`og` (at), `ap` (on), `ba` (for), `bu` (by), `blu` (this), `Mrgl` (title), `murgl` (chart), `morp`
(players), `gropla` (ladder), `Mrrrgl` (most), `mrrglgro` / `glubgro` (higher / lower), `grogrgl` (than),
`ugmorg` (other), `plglro` (like), `ro` (about, and around), `mrglrg` (rating, here *rates*), `gorpo`
(where), `mrogl` (sits), `gru` (data), `grorp` (number, here *count*), `plom` (same) and `rorgmo` (reads).

| English | en-ZW | Notes |
|---|---|---|
| low (few) | glub | The root of `glubgro` (lower) and `Glubglub` (lowest). |
| typically | rorggl | On `rorg` (average): what a chart usually does is its average. |
| spot (a place in a top 50) | mroglub | `mrogl` (sits) + `ub`: the place a chart sits. |
| centered | mogrglgro | `mogrgl` (middle) + `gro`, the participle ending `brolgro` (frozen) uses. |
| loosely | blorpgl | Coined. |

## The popular-chart note (2026-09-17)

Coined for the presence graph's note on a chart whose official ranking is crowded, its dashed marks and
legend key, and the Play page's *Held by more than shown* section
(PRESENCE-012, PMBPLAY-019). Reused, not re-coined: `murgab` (likely),
`blgrlargl` (shown), `romorg` (shows), `mrrgl` (more), `grogrgl` (than), `mrgloru` (hold), `bu` (by), `morp`
(players), `murpo` (who), `murgl` (chart), `urgmrmurg` (official), `Maglmrpplgl` (rankings), `ropgl` (top),
`ub` (only), `murgro` (reaches), `blogro` (down), `ro` (to), `Blarg` (from), `ur gro` (and up, from *{0} and
up*), `gropmur` (in), `grglblarg` (their), `mag` (with), `glubgro` (lower), `mrglrgl` (score), `bo gab bru`
(can't be), `op` (so), `ug arg` (it's), `blu` (this), `arg` (is), `ol` (or), `Mrgl` (easy), `blurg` (enough) and
`argo` (that).

| English | en-ZW | Notes |
|---|---|---|
| popular / common (widely held) | grolurgmrp | The existing *Popular*, reused for *more common*: a chart held in more top 50s is a more popular one. |
| undercount | glubgrorp | `glub` (under) + `grorp` (count). |
| counted | grorpgro | `grorp` + `gro`, the participle ending `mogrglgro` (centered) uses. |

## The near-grade glow batch (2026-09-17)

Coined for the two grade glow rules on the Account tab and the popover's distance line
(PEERS-016, PEERS-017, PEERS-018, PEERS-019). Every candidate was checked against the
existing en-ZW values first: `murmo` (stay), `gorb` (on), `murgo`, `morgab` and `ab` were already spent,
so each meaning got a fresh word. Reused as-is: `Roglurg` (glow), `Rorgl` (grade), `mrglublgl` (points),
`grorpglorg` (next), `grgl` (to, as in `{0} grgl PG`), `glub` (under), `lug` (last), `gropmur` (in,
through), `blogl` (a grade's floor), `mrglmr` (full), `plom` (same), `grabmrp` (qualify), `maglmurp`
(peers), `Ulboglurg` (Perfect Game), `grorpgl` (counts), `gorpo` (where), `grolp` (starts), and
`morpgl` (rule) and `glorgmurgl` (line) from the retired Glow caption.

| English | en-ZW | Notes |
|---|---|---|
| faint | blurmo | |
| brighten / brighter | glorrg / glorrrg | The comparative takes one more `r`, the intensity device. |
| near / closer | gulmo / gulrrmo | The same device on the nearness word. Distinct from `Grorp`, the verb *close*. |
| wears | blogarm | |
| away (points away) | ruglo | |
| grows | gulbarg | |
| needed | mublar | |
| as | ulo | |
| option / options | brolum | Number unmarked, like Tool/Tools. |
| also | ugl | |
| way (of the way through) | gorlub | |

## The score check batch (2026-09-27)

Coined for the Score check panel on the import page (*Import and check* / *Deep scan*). Reused as-is:
`Mrglurg` (check, from *Checking roles* and *check back*), `Grrgl Murgblarg` (the existing *Deep scan*
key), `Murpgrrgl` (added), `Glorg` (add), `Glurgro` (missing), `Bam` (nothing), `Rglmagl` (none),
`Grorpglorg` (next), `Romagl` (match), `Murmrgl` (leave), `uplarga` (improved), `mrglro` (has / had),
`lurgo` (left), `mrglgralp` (month), `Grubmarg` (find), `molarg` (never), `urgbam` (here), `Gromurp`
(your), `orgab` (sessions), `plglur` (page), `rorgmo` (reads), `ugmorgru` (instead), `gorlub` (way) and
the three words of the existing *Something went wrong loading this widget.*

| English | en-ZW | Notes |
|---|---|---|
| anything | argrog | Beside `algrog` (everything). |
| found | grubmarggro | `Grubmarg` (find) + the `gro` participle ending. |
| made (made it here) | mrgurp | Not `murpgro`, which two existing values already spend. |
| slower | grrolurg | One extra `r` on the existing *Slow* (`Grolurg`) — the comparative device. |
| without | momag | `mo` (negation) + `mag` (with). |

## The capture app batch (2026-09-27)

Coined for PIU Scores Watcher's download on the RISE import page and the Import Scores widget
(QUICKREC-006, IMPORT-004, SHEET-001, SHEET-011). `Windows` and `Warm Up` are protected nouns (above), and `RISE` is an
acronym. Reused as-is: `Murlg` (download), `Grglargl` (upload), `blgrlgrrglmaglmorg` (spreadsheet),
`Blubgrorp` (records), `Blub` (plays, you), `Grrglgrrgl` (play), `Grolm` (rest), `Algo` (keeps),
`Mgrlgmrg` (scores), `Mrglrgl` (score), `Murgl` (chart), `Grolgub` (row), `Glorgblub rorgl` (result
screen), `murgblarg` (becomes), `rorgmo` (reads), `gromurp` (your), `urgbam` (here), `Bam` (nothing),
`Amrog` (already), `mrrglgro` (best), `Mrrgl` / `Mgl` (better / worse, from *More* / *Less*),
`Blomorg` (looks, from *Watch*), `grolgo` (get), `Ob` (when) and the function words table.

| English | en-ZW | Notes |
|---|---|---|
| the | gl | |
| does | murgmo | |
| free | glubmo | |
| game | glargmo | |
| app | arg | |
| so | murm | |
| them | ugla | `ug` (it) + `la`. |
| press | prglurg | |
| while | obmur | `ob` (when) + `mur`. |
| have | urgmo | |
| bulk | brglmo | |
| capture | grorpmurgl | |
| asks | argmo | |
| token | gurgmo | |
| sends | murpglub | Not `murpgro`, which two existing values already spend. |
| fill | Glurg | |
| yourself | blubmurgl | |
| replaces | rorgblarg | |

## The Discord link batch (2026-09-27)

Coined for the tool maker's linked Discord: the console's *Contact & source* card, the setup wizard, the
invite page's not-ready notice and the two sharing sentences on the Account page
(SHARE-003, REVIEW-003, REVIEW-004, CONSOLE-013, CONSOLE-014, CONSOLE-022, TOOLDIR-004, TOOLDIR-016). `Discord` and `DrMurloc` are
protected. Reused as-is: `Grorpgl` (link, the existing *Link* and *Copy link*), `golba` (reach, contact,
from the retired *Reachable*), `Opa` (optional), `Galm` (connect), `Rorgl` (tool), `Morp` (players),
`Grgl` (account), `plglur` (page), `Grolurg` (change), `Loob` (view, see), `murp` (use), `grulgro`
(share), `murpro` (shared), `Momorp` (nobody), `Bam` (nothing), `argrog` (anything), `mrprgl rogrgl`
(goes wrong, from *Something went wrong*), `gromarg` (confirm), `bamglorg` (then), `bagro` (back),
`urgbam` (here), `argmo` (asks), `marogl` (approving, from *Approved*), `golba grog` (directory),
`murpmurp` (browse), `grumba` (repository), `murgblub` (source), `grorpblubgrgl` (created), `amrog`
(already), `murgo` (first), `grolp` (starts), `grogrolg` (works), `gropmur` (through), `larg` (yet,
still), `mublar` (needs) and the function words table.

| English | en-ZW | Notes |
|---|---|---|
| linked | grorpglgro | `Grorpgl` + the `gro` participle ending. Not `murmargl`, which the file already spends on *settings*, *manages* and *ask*. |
| maker | murgbrul | The person who registered a tool. Not `lurgurg`, which *Passing* already spends. |
| console (a tool's) | blugrorg | |
| listed | grogmo | On `grog` (list). Not `groggro`, which the step-chart corpus line already spends. |
| appears | blorgmo | |
| involves | gurlbo | |
| next to | bumarg | Beside, not `grorpglorg` (the next grade). |
| brings | bormug | |
| let (allow) | pluba | |
| guarantees | gurmbalg | |
| soon | molbu | `ulo molbu ulo` = as soon as. |

## Discord role refusals (2026-10-18)

Five strings for the role page when Discord refuses a write the bot's own view allowed
(ROLES-016, ROLES-017). `Discord` is protected.
Reused as-is: `Murpgl` (bot), `Blubmurg Murmargl` (Server Settings), `roglub` / `roglubrgl` (role /
roles), `blubmurg` (server), `blu` (this, these), `ur` (in), `ro` (to), `grolurg` (change, updated),
`grorpmurg` (above), `bo grarg` (can't, couldn't), `glorg` (be), `grglmrglurg` (timed), `grolm` (needs,
requires), `Mrglurg` (check), `murgbam mrglurg` (the next check), `lurg` (try), `rurg` (again),
`grogmurgl` (members), `blargurg` (error), `blurg` (two), `ba` (for), `grombogl` (moderator), `grlgmrg`
(actions), `Groglurg` (set up), `blubgrrgl` (that), `ap` (and), `a` (the), `ug` (its, from *it*),
`blarg` (sit, from *you sit at*), `mrogl` (has). `murgloo` (block) carries both *refused* and *blocks*:
a refusal is Discord blocking the write, and Murloc does not tell the two apart.

| English | en-ZW | Notes |
|---|---|---|
| factor (two-factor) | lurgmrp | `blurg-lurgmrp`, hyphen kept as the English has it. |
| authentication | glarglurgmorpgl | Four syllables for fourteen letters. |
| Safety (Discord's *Safety Setup*) | Glubmorp | Not `Murgplgl`, which is *Remix*. |

## The example CSV batch (2026-10-18)

Nine strings for the import page's example spreadsheet, the site-less card's line about what an upload
does, and step 4 of the manual import ([official-import.md](specs/official-mirror/official-import.md), amended
2026-10-18). The file's column names, the chart-type codes and `TRUE` arrive as placeholders, and the plate
and mark codes are acronyms, so none of them needs a word. Reused as-is: `Glurg` (fill), `blubmurgl`
(yourself), `gropmur` (in), `mrp` (one, and *the* in the step-4 line, as its older wording had it),
`Grolgub` (row), `ba` (for, per), `Murgl` (chart), `lurgurg` (passing), `murgblarg` (becomes), `gromurp`
(your), `Mrglrgl` (score), `ap` (on), `blubgrrgl` (that), `morgro` (even, from *even where it scores
lower*), `ob` (if), `lurgmo` (lower), `Roblub` (notes), `bo` (not, no, don't), `grabgru` (import), `ulo`
(as), `gl` (the), `glargmo` (game), `ug` (it, its), `ub` (only), `Ulboglurg` (Perfect Game), `glub` (down),
`ro` (to), `ol` (or), `bamglorg` (then), `Grorpmurm` (level), `arg` (is), `Mrmurm-Groggl` (half-double),
`mag` (with), `murmrgl` (leave), `Mrpmurg arglglorg` (stage break), `Grglargl` (upload), `blubmorg` (here,
from the step's older wording), `blgrlgrrglmaglmorg` (spreadsheet), `Blub` (you), `algo` (keep), `grogrolg`
(works), `ugl` (too, also), `Murlg` (download), `Bromgl` (example) and `rglgrglurg` (columns).

| English | en-ZW | Notes |
|---|---|---|
| imported | grabgrugro | `grabgru` + the `gro` participle ending. |
| it's | ugarg | `ug` (it) + `arg` (is), one word because the English is one. |
| spells | blarglub | |
| capitals (letters) | gromblarg | |
| matter (verb) | glumarg | |
| digits | grumborp | Not `murgrorp`, which the judgement-count strings already spend. |
| commas | plurgmo | Not `glorgplgl`, which is *rank*. |
| Rough Game | Grogurglurg | One word, as `Ulboglurg` is for Perfect Game. |
| Full Combo | Mrglmr Grombal | `mrglmr` (full) + `grombal` (combo). |
| No Miss | Bo Glubmar | `bo` (no) + `glubmar` (miss). |
| cleared (a pass) | lurgurggro | `lurgurg` (passing) + `gro`. |
| mark (RISE's PG, FC, NM) | glomarg | Not `Murp` (plate): RISE stores its marks as plates but never calls them that. Not `blurp`, which the comment strings spend. |
| empty | bamgl | On `Bam` (nothing). |

## RISE PUMBILITY batch (2026-11-08)

The tier list's early-days line and the PUMBILITY-peers source on `/Account` (PMBTL-009, PMBTL-010, PERSTL-004, PMBPLAY-011, HILITE-006).
Reused, not re-coined: `Morp` (players), `mag` (with), `mrglmr` (full), `ropgl 50` (top 50), `blu` (this), `grog`
(list), `ug` (it), `arg` (is), `Gramp gurgo` (early days), `murm` (so), `blarggro` (expect), `ulo` (as), `glurg`
(fill), `grglblarg` (theirs), `bo` (not), `ap` (on) and `mrg` (mix).

| English | en-ZW | Notes |
|---|---|---|
| behind (a list) | glub | Reused from *below / under*: the pools a list stands on sit under it. |
| more (players) | mrgl | Reused from *many*. |
| move (a list changing) | grublorp | Coined. Not `murgro`, which already means *fifty* and *reach*. |
