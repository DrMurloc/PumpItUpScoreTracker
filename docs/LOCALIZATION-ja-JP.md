# ja-JP localization glossary

Working reference for translating `App.en-US.resx` into `App.ja-JP.resx`. Captures the conventions established by nabulator's seed translations (PR #44) and the machine-translation sweep that followed (PR #90), plus the deviations and known-bad strings a future native-speaker pass should clean up.

For the localization mechanism itself (resx layout, `L["..."]` usage, key conventions), see [ARCHITECTURE.md](ARCHITECTURE.md). For PIU domain terms in English, see [DOMAIN.md](DOMAIN.md). For the parallel pt-BR conventions, see [LOCALIZATION-pt-BR.md](LOCALIZATION-pt-BR.md).

## Style conventions

- **Polite register (です／ます).** ~60 entries use `〜ます／〜ません／〜です／〜ください`; only a handful of older nabulator strings drop into plain form (`変更できる`, `ロールバック出来ません` — see Known issues). New translations should be polite throughout. Avoid keigo (尊敬語/謙譲語) except in the few stock phrases that already use it (`ご連絡ください`).
- **Sentence case is not a thing in Japanese.** Ignore the en-US Title Case in keys; values just use natural Japanese without capitalization rules. (English brand names embedded mid-sentence — `Phoenix`, `PIU`, `Score Tracker`, `XX`, `Discord` — keep their original casing.)
- **Punctuation is full-width.** Established split: `（）` not `()`, `：` not `:`, `。` not `.` for sentence-final periods, `、` not `,` for in-sentence commas. Full-width dominates the current resx. Stay consistent.
- **Numerals are half-width** except in three legacy nabulator strings (`１レベル`, `１－４ポイント`). New translations use `1`, `2`, `10`, etc. Don't introduce more full-width numerals.
- **Preserve positional placeholders verbatim.** `{0}`, `{1}` go into the value untouched, in whatever order Japanese grammar wants. Example: key `Welcome to Score Tracker, X!` → value `Score Trackerへようこそ、{0}さん！`. The `さん` honorific suffix is appended after `{0}` because the placeholder is a name.
- **Skip prose with inline markup.** Per CLAUDE.md, `<MudText>` bodies with embedded `<MudLink>`/other elements stay hardcoded English. Don't extract them, don't translate them.
- **No `〜だ／である` written-style endings.** The app's voice is conversational-polite, not formal-written.

## Established term mappings

These have at least one existing translation in `App.ja-JP.resx`. New translations of the same term must reuse the established form unless there's a documented reason to change it.

### App / generic UI

| English | ja-JP | Notes |
|---|---|---|
| Score Tracker (the app) | Score Tracker | Brand name, kept English. Used inside Japanese sentences as-is. |
| Account | アカウント | |
| About | 概要 | "About The Site" → このサイトについて. |
| Actions | 操作 | |
| Add | 追加 | Suru-verb usage: `〜追加` for noun, `〜を追加` for verb objects. |
| Average | 平均 | |
| Cancel | キャンセル | |
| Close | 閉じる | |
| Confirm | 確認 | Also used for "Verification". |
| Completed | 完了 | Used for "Done" too. |
| Copy | コピー | "Copy Script" / "Copy to Clipboard" both → コピー. |
| Country | 国 | |
| Create | 作成 | |
| Default | デフォルト | |
| Delete | 削除 | |
| Description | 説明 | |
| Difficulty | 難度 / 難しさ | Both forms appear; 難度 is preferred for compounds (`平均難度`, `難度カテゴリー分類`), 難しさ for the bare-level concept (`難しさレベル`). |
| Done | 完了 | |
| Download | ダウンロード | |
| Easy / Hard | 簡単 / 難しい | Plain adjective forms. |
| Easiest / Hardest Player | 下級プレーヤー / 上級プレーヤー | Note: rendered as "low-rank/high-rank" rather than literal -est. |
| Edit | 編集 | |
| Hide | 隠す | |
| Home | ホームページ | |
| Image | 画像 | "Upload Image" → 画像アップロード. |
| Language | 言語 | |
| Last Updated | 最近更新 | |
| Login | ログイン | |
| Logout | ログアウト | |
| Make Public / Private | 公開する / 非公開する | |
| Max / Min | 最大 / 最小 | "Max Level" → 最大レベル, "Min Score" → 最低スコア (注: 最低 is also used for ranges with a floor like Min BPM → 最低BPM). |
| Median | 中央値 | |
| Medium | 中 | |
| Name | 名前 | |
| Next | 次の | "Next Letter" → 次のランク. |
| Open | 開く | Verb sense — the season-recap popup button. |
| Page | ページ | "Starting Page" → 再開のページ, "Ending Page" → 最後のページ. |
| Pending | 未決定 | |
| Permissions | 権限 | |
| Place (rank, "1st place") | 場所 | |
| Public / Private | 公開 / 非公開 | |
| Reason | 理由 | |
| Recorded Date | 記録日 | |
| Recorded On X | {0}に記録した | |
| Restart | 再起動 | |
| Rules | 規則 | |
| Save | 保存 | |
| Search | 検索 | Converged on 検索 ("Official Leaderboard Search" → 公開ランキング検索, "Search User" → ユーザー検索). |
| Settings | 設定 | "Admin Settings" → 管理設定, "Extra Settings" → 追加設定. |
| Show | 表示 | "Show Age" → 歳表示, "Show Difficulty" → 難度表示. Suffix pattern. |
| Source | 出典 | |
| Source Code | ソースコード | |
| Start | 開始 | "Start Date" → 開始日, "Starting Life" → 開始体力. |
| Stats / Statistics | 統計 | "Game Stats" → ゲーム統計. |
| Submit | 登録 | Also used for "Submission". |
| Tag(s) | タグ | |
| Title (in-game title award) | タイトル | "Title Progress" → タイトル進捗, "Titles" → タイトル. |
| To Do | やること | Compounds use やることリスト. |
| Tools | ツール | Also "this tool" mid-prose: このツール. |
| Total | 総計 | |
| Type | 種類 | "Chart Type" → 譜面タイプ (Type rendered as タイプ here, but as 種類 elsewhere — context-dependent). |
| Ungraded / Not Graded | 未ランク / 未ランク数 | |
| Unknown | 不明 | |
| Update | 更新 | "Upload Scores" → スコア更新 (so 更新 doubles for "upload" in some contexts — see Upload below). |
| Upload | アップロード or 更新 | Inconsistent. "Upload Image" → 画像アップロード; "Upload Scores" → スコア更新; "アップロード" appears in disclaimers. Lean on context, prefer アップロード for new entries. |
| Username | ユーザー名 | Converged on the 長音 form ユーザー (ユーザーロック, 新ユーザー名, etc.). |
| Validation | 確認 | |
| Very Easy / Very Hard | とても簡単 / とても難しい | |
| Video | ビデオ | "Video URL" → ビデオURL, "Open Video" → ビデオリンク開く. |
| Welcome | ようこそ | "Welcome to Score Tracker, X!" → Score Trackerへようこそ、{0}さん！ (placeholder takes さん). |

### PIU domain

| English | ja-JP | Notes |
|---|---|---|
| Chart(s) | 譜面 | nabulator's choice — translated, not loanword. Used compositionally: 譜面リスト, 譜面タイプ, 譜面作者, 譜面くじ引き, 譜面残り, 譜面比較. **Don't switch to チャート mid-file.** |
| CoOp | CoOp | Untranslated. "CoOp Aggregation" → CoOp集計. |
| Co-Op | Co-Op | Distinct from "CoOp" — used as a select-item label on /WeeklyCharts. Both spellings appear in source verbatim. |
| Singles / Doubles | Singles / Doubles | Untranslated. "Singles Level" → Singlesレベル, "Doubles Level" → Doublesレベル. |
| Difficulty Level | 難しさレベル | |
| Letter Grade | ランク | Loanword, katakana. "Min/Max Letter Grade" → 最低/最高ランク. "Next Letter" → 次のランク. |
| Letter Difficulty | ランク難度 | |
| Mix | バージョン | Matches the CLAUDE.md glossary line. |
| Phoenix / XX | Phoenix / XX | Game versions, untranslated proper nouns. "Phoenix Score Calculator" → Phoenixスコア計算; "Upload XX Scores" → XXスコア更新. |
| Plate | プレート | Loanword, katakana. (Compare pt-BR which keeps it English.) |
| Pass (verb / noun for clearing a chart) | クリア | Semantic translation. "Hide Completed Charts" → 完了譜面隠す (uses 完了 for "completed"); "Passed Count" → クリア数; "Not Passed" → 未クリア数; "Stage Pass" → Stageクリア (Stage left English mid-word). |
| Score (singular) | スコア | "Score" → スコア, "Score State" → スコア状態, "My Score" → 自己スコア. |
| Scores (plural / collection) | スコア | Same word — Japanese doesn't grammatically distinguish. |
| Score (Data Backed) | スコア（データあり） | Full-width parens per the punctuation convention. |
| Note Count | ノーツ数 | "Min/Max Note Count" → 最低/最高ノーツ数. "Notes" → ノーツ. |
| Notes (written remarks) | メモ | Not ノーツ, which is the arrows. The example spreadsheet's `Notes (not imported)` column → メモ（インポートされません）. |
| Step Artist | 譜面作者 | "Step Artist: X" → 譜面作者：{0}. |
| BPM | BPM | Untranslated. "Min/Max BPM" → 最低/最高BPM. |
| Tier List | ティアリスト | Loanword, katakana. "PIU Tier List" → PIUティアリスト, "Calculated Tier List" → 計算ティアリスト. |
| Leaderboard | ランキング | Loanword. "World Rankings" → 世界ランキング, "UCS Leaderboard" → UCSランキング, "Bounty Leaderboard" → バウンティランキング, "Monthly Leaderboard" → 月間ランキング, "Score Rankings" → スコアランキング. |
| Communities | 地域ランキング | nabulator's choice — literally "regional rankings". Loses some social/community meaning. See Known issues. |
| Bounty / Bounties | バウンティ | Loanword. "Bounty Leaderboard" → バウンティランキング. |
| UCS | UCS | Untranslated acronym. "Add UCS" → UCS追加, "UCS Leaderboard" → UCSランキング. |
| Player | プレーヤー | Long-vowel ー retained (not プレイヤー). |
| Players | プレーヤー達 | nabulator added the 達 plural marker. Slightly unusual for game UI; see Known issues. |
| Player Count | プレーヤー数 | Drops 達 in compounds. |
| Player Level | プレーヤーレベル | |
| Tournament(s) | 大会 | "Tournament" → 大会, "Tournament Name" → 大会名, "Tournament Settings" → 大会設定. |
| Qualifiers | 資格 | "{0} Qualifiers Leaderboard" → {0}資格ランキング. |
| Rating | 評定 | "Max Rating" → 最高評定, "Rating Calculator" → 評定の計算. |
| Pumbility | (none) | Not yet translated; no current entries. Recommend leaving as `Pumbility` (loanword for proper-noun rating system). |
| Phoenix Score Calculator | Phoenixスコア計算 | |
| Score Loss | {0}スコア低下 | (in the X-form key "X Score Loss") |
| Song | 曲 | "Song Name" → 曲名, "Song Artist" → アーティスト, "Song Duration" → 曲時間, "Song Type" → 曲種類, "Song Image" → 曲画像. |
| Avatar | アバター | |
| Favorites | お気に入り / 気に入れ | "Add to Favorites" → お気に入りを追加 (canonical); "Favorites" bare → 気に入れ (nabulator, slightly off). Prefer お気に入り for new entries. |
| Weekly Charts | 週間譜面 | |

### Game-mechanic vocabulary (PIU Life Calculator etc.)

| English | ja-JP | Notes |
|---|---|---|
| Life / Health | 体力 | "Life Threshold" → 体力閾値, "Max Life" → 最大体力, "Starting Life" → 開始体力. |
| Lifebar | ライフバー | "Lifebar Description" → ライフバー説明. |
| Visible Life / Rainbow Life | 視覚体力 / 虹色ライフ | |
| Combo | コンボ | |
| Perfect / Great / Good / Bad / Miss | Perfect / Great / Good / Bad / Miss | All untranslated, kept English in mid-sentence. "Greats" → Great数, "Perfects" → Perfect数. |
| Multiplier | 倍率 | "Stage Break Modifier" → Stage失敗倍率. |
| Modifier | 倍率 | Same as multiplier. |
| Break / Broken | 失敗 / Break Off | "Stage Break" → not present, but "Broken" → "Break Off" (nabulator left English — see Known issues); "Bad Break" / "Miss Break" → Bad失敗 / Miss失敗. |

### Phrasing patterns to copy

- **Polite request**: `〜してください` for instructions to the user. Examples: `下のコピーバトン使ってください`, `ロック前にユーザー名を割り当ててください`, `ページを再読み込みして再試行してください`.
- **`注意：` prefix for warnings/disclaimers.** Used by nabulator and continued in the new batch: `注意：このスクリプトが壊しやすい...`, `注意：このデータはNX2とPrimeから抽出したもので...`. Place at sentence start, full-width colon.
- **Honorific `さん` for proper names in placeholders.** `Welcome to Score Tracker, {0}!` → `Score Trackerへようこそ、{0}さん！`. Same pattern for credit-style strings (`MR_WEQさん`, `daryenさん`, `KyleTTさん`, `FEFEMZさん`).
- **`〜について` for "about / regarding"**: `Life gain description` → 体力回復について, `Life loss description` → 体力減少について.
- **Show/hide as compound noun-suffix**: `Show Age` → 歳表示, `Show Difficulty` → 難度表示, `Hide Completed Charts` → 完了譜面隠す.

## Known issues / native review needed

The mechanical items originally tracked here (nabulator-seed typos and inconsistencies) were fixed in the 2026-07 QC pass: `ベーション`→`バージョン`, `ツルー`→`ツール` (×3 entries), `やりこと`→`やること` (all six ToDo strings, plus the `レベレ`→`レベル` typo in Unpassed ToDos), the stray `き` in Recorded On, `失敗しまいました`→`失敗しました` (+ `失敗な`→`失敗した`, both entries), `まえ`→`以前` (Make Public Disclaimer 2), `Country`→`国`, `Open`→`開く`, `CoOp集合`→`CoOp集計`, `シェアー`→`シェア`, `捜索`→`検索`, the `ユーザ`→`ユーザー` sweep, full-width parens in `スコア（データあり）`, and typo repairs inside Use Password 1/3 (`すます`→`します`, `なめに`→`ために`, `どけ`→`だけ`, plus a stray mid-sentence line break). What remains is judgment territory for a native-speaker pass:

- **`チャート` is drifting back in (17 values as of the 2026-07-26 QC pass).** The rule is `Chart` → 譜面 and the file is 238-to-17 in its favour, but new batches keep reaching for the loanword. The newest offender (the Life Calculator's rainbow-bar explainer) was swept to 難しい譜面 in that pass; the rest are older strings and want **one dedicated sweep**. Watch the search/admin cluster in particular (`Find a chart`, `Bulk Add Charts`, `No charts match your filters`, `Dismissed charts`, `This week's charts`).
- **`Broken` → `Break Off`**. Left as English (and a different English phrase from the source). Candidates: `失敗` to match the break/fail vocabulary, or keep `Break Off` — ko-KR deliberately uses the equivalent loanword 브레이크 오프, so the current value is defensible.
- **`Communities` → `地域ランキング`** ("regional rankings"). Loses the social-community connotation; the feature is about player groups, not just regions. Reasonable candidate: `コミュニティ` (which is what ko-KR does with 커뮤니티).
- **`Players` → `プレーヤー達`**. The `達` plural marker is grammatically valid but unusual in game UI, where bare `プレーヤー` is the norm. Compounds drop it correctly (`プレーヤー数`, `プレーヤーレベル`).
- ~~**`Player Stats` → `進捗中の譜面`** ("in-progress charts").~~ **Moot as of 2026-07-26** — the Player Stats pages were retired for the home-page widgets and the key is gone from every locale. Kept as a record of the interpretive-vs-literal question, which will recur if a similar label lands.
- **Rough nabulator prose that survives the typo fixes**: `残してる` (plain form + questionable transitivity) in Unpassed ToDos, `サービスを上げます` ("raise a service") in Use Password 3, `公開ランキング` ("public rankings") where the English says "Official". Grammatical now, but a native pass should rephrase.

### Machine-translation review priority

The 396 entries added in PR #90 were generated against nabulator's domain glossary. Dense paragraph strings are the highest review priority because subtle word-choice and sentence-flow issues hurt them most:

- **Life-bar mechanics paragraphs** (PIU Life Calculator page): `Bads at low health let you live...`, `Misses lose LESS health the further beneath 1000 health you are at...`, `Effectively, this means that your life gain is heavily affected by combo...`, `When at 12% or lower visual life, a miss gives less life loss than a bad...` — translations are technically correct but read mechanically.
- **Scoring-algorithm explainers** (ChartScoring page): `All players with scores within the target folder are assigned weights...`, `These averages are shifted away from the level in question by .5 of a standard deviation...`, `In this case, the chart is determined to be above by X utilizing standard deviations in the Y folder.` — same caveat, dense statistics prose.
- **Disclaimer/explainer paragraphs**: `Disclaimer: This data was data-mined in NX2 and Prime...`, `Disclaimer: This list is being refined...`.

For short labels (column headers, button text, single-noun keys), the machine pass is generally fine.

## Lifebar terms (Life Calculator redesign, 2026-07-26)

Settled with the `/LifeCalculator` rebuild (LIFECALC-001, LIFECALC-002, LIFECALC-012, LIFECALC-014). These
extend the existing Life / Lifebar rows above.

| English | ja-JP | Notes |
|---|---|---|
| Overflow (life above the visible 1000) | オーバーフロー | The owner's chosen English term is "overflow", never "reserve"; the katakana loanword keeps that one root. "Overflow full" → オーバーフロー満タン, "Into overflow" → オーバーフロー突入. |
| Visible bar | 視覚バー | Matches the established 視覚体力 for "Visible Life". |
| Rainbow (the full visible bar) | 虹色 | Matches the established 虹色ライフ. |
| Gain multiplier | 回復倍率 | The hidden multiplier that scales life gain. Bare "multiplier" mid-sentence → 倍率. |
| Break (a miss or bad that ends a combo) | 失敗 | Follows the established Bad失敗 / Miss失敗 forms. "Combo between breaks" → 失敗の間のコンボ. |
| Stage break (the song interrupted) | Stage Break | Left English, matching the existing `Break Off` treatment for Broken — the two are different things, so the two English terms keep them apart. "Stage break · {0}% in" → Stage Break · {0}%地点. |
| Settles at (converges to) | 落ち着く | "Where life settles" → 体力の落ち着き先. |
| Cliff (the survival threshold) | 崖 | Deliberately literal — the metaphor is the point: below it you die outright. |

## Process for future batches

1. Pick a feature folder (Tournaments, Tier Lists, Progress, Admin, Tools, etc.) or a category from the Known issues list above.
2. Translate using this glossary. **If a new term needs a decision, add a row to "Established term mappings" before translating.**
3. For typo / questionable-word fixes, prefer one batch per category (e.g. "Fix yarikoto → yarukoto across the file") so the diff is reviewable.
4. `dotnet build ScoreTracker/ScoreTracker.sln -c Release` to confirm resx well-formedness.
5. PR titled like `Translate <Folder> to ja-JP` or `Fix ja-JP <typo / inconsistency>`.

## PUMBILITY peers (Phoenix 2 projection, 2026-08-16)

The `/Pumbility` peer line and the tier lists' PUMBILITY lens name one group: players within ±3 rungs
of you on the PUMBILITY level ladder holding a full 50-chart pool of the type — **until round eight (2026-09-01, PERSTL-011, PMBPLAY-007), when the group became the players whose pool of the type sits within 500 below and 250 above yours.** The rung-band sentences below are retired; the window sentences reuse the same terms for *pool* and *peers*. Joins the existing
`同レベル{0}人` / `同レベル比` family.

| English | ja-JP | Notes |
|---|---|---|
| PUMBILITY peers | PUMBILITYピア | ピア as a loanword, since 同レベル already means the competitive band and this group is a different one. |
| within 3 levels of you with a full pool | あなたと3レベル以内で、プールが満杯のプレイヤー | Rungs of the PUMBILITY ladder; the badge itself reads LV. |
| you stand on {0} | あなたは {0} | Same shape as the existing `you sit at {0}` → `あなたは {0}`; {0} is a rung name in the game's notation, never translated. |
| Singles / Doubles (in these strings) | Singles / Doubles | Kept English, as the locale already does for the pool names. |
| Peers IQR | ピアIQR | The `/Pumbility` targets' column: the peers' first and third quartiles as two grades. `IQR` stays as the acronym — the label exists to tell a reader who knows the term that it is not a min–max. |
| From {0} peers | ピア {0}人から算出 | The column's tooltip; same shape as `From {0} scores` → `{0} スコアから算出`. |

## March of Murlocs (2026-09-05)

Terms fixed by the Slice 4a read surfaces (MOM-015, MOM-023, MOM-025):
the Season page, the Session Breakdown, the seasons dialog and the share card. "Session" is the
event's one word for a run and follows the existing Session / Sessions keys.

| English | ja-JP |
|---|---|
| season | シーズン |
| session | セッション |
| board | ボード |
| downtime | 休憩 |
| balanced level | バランス調整後レベル (調整後 in tight spots) |
| Draft | 下書き |
| Planner | プランナー |
| Past seasons | 過去のシーズン |
| Doubles / Singles | Doubles / Singles (unchanged) |
| 1st / 2nd / 3rd / 4th | {0}位 for every place |

## The Rules page (2026-09-06)

Terms fixed by the Rules page (MOM-024), the rules of
record since the Google Doc retired, and the keep-the-better messages on the record page (MOMREC-005, MOMREC-011, MOM-012). The
March of Murlocs table above still governs season, session, board and downtime.

| English | ja-JP |
|---|---|
| rules | ルール |
| window (the 1:45) | 枠 |
| buzzer | ブザー |
| clock | タイマー |
| grade multiplier | グレード倍率 |
| level value | レベル値 |
| stamina bonus | スタミナボーナス |
| broken score | ブロークンのスコア |
| stage break | ステージブレイク |
| plate | プレート |
| short cut / full song | ショートカット / フルソング |
| modifiers | モディファイア |
| Winter / Spring / Summer / Fall | 冬 / 春 / 夏 / 秋 |
| Perfect Game | Perfect Game (unchanged) |
| play (a run of a chart) | プレイ |
| the meta | メタ |

### The newcomer card (2026-09-06)

The Season page's card for a viewer who has never published a session (MOMPLAN-002, MOM-019, MOM-020); the Rules-page terms above apply.

| English | ja-JP |
|---|---|
| New here? | はじめての方へ |
| Read the rules | ルールを読む |
| timed by you | 計るのは自分 |

### Recording and planning, slice 4b (2026-09-06)

Submit, the journal import dialog, the Planner and the My Sessions on-ramp (MOMREC-003, MOMREC-004, MOMREC-008, MOMREC-009, MOMREC-010, MOMREC-011 and MOMPLAN-010, MOMPLAN-011, MOMPLAN-013, MOMPLAN-014, MOMPLAN-017, MOMPLAN-018, MOMPLAN-020, MOMPLAN-022). A session's own vocabulary is above; these are the terms the write surfaces added.

| English | ja-JP |
|---|---|
| draft (an unpublished session) | 下書き |
| record book | 記録帳 |
| set | セット |
| rest chart | 休憩譜面 |
| finisher | 締め曲 |
| window (the 1:45) | ウィンドウ |
| push (how hard) | 攻める |
| publish | 公開する |
| import | 取り込む |
| closing chart | 締めの譜面 |
