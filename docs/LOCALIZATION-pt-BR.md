# pt-BR localization glossary

Working reference for translating `App.en-US.resx` into `App.pt-BR.resx`. Captures the conventions already established by the existing 131 translated entries so future batches stay consistent.

For the localization mechanism itself (resx layout, `L["..."]` usage, key conventions), see [ARCHITECTURE.md](ARCHITECTURE.md). For PIU domain terms in English, see [DOMAIN.md](DOMAIN.md).

## Style conventions

- **Address the user with informal `você`.** All existing prose uses `você` / `seu` / `sua`, never `tu` and never the formal `o senhor / a senhora`. Match that.
- **Sentence case in values, even when the English key is Title Case.** Key `"Add to Favorites"` → value `"Adicionar aos favoritos"`. Key `"Difficulty Level"` → value `"Nível de dificuldade"`. The English source preserves Title Case for searchability; pt-BR follows native sentence-case norms. Exception: brand-like terms (`Phoenix`, `PIUScores`, `Rastreador de Pontuações` for the app name itself) keep their internal capitalization.
- **Preserve positional placeholders verbatim.** `{0}`, `{1}`, `{2}` go into the value untouched, in whatever order Portuguese grammar wants. Example: key `"You are X place!"` (English value `"You are {0} Place!"`) → pt-BR value `"Você está em {0}!"` — placeholder kept, surrounding text rephrased.
- **Skip prose with inline markup.** Per CLAUDE.md, `<MudText>` bodies with embedded `<MudLink>`/other elements stay hardcoded English. Don't extract them, don't translate them.
- **Use proper Brazilian orthography.** Acute and grave accents, cedilla, tildes — `áéíóúâêôãõàç`. Don't ASCII-fold.

## Established term mappings

These have **at least one** existing translation in `App.pt-BR.resx`. New translations of the same term must reuse the established form unless there's a documented reason to change it.

### App / generic UI

| English | pt-BR | Notes |
|---|---|---|
| Score Tracker (the app) | Rastreador de Pontuações | Brand name. Title case. |
| Account | Conta | |
| About | Sobre | |
| Actions | Ações | |
| Average | Média | |
| Cancel | Cancelar | |
| Close | Fechar | |
| Completed | Concluído | |
| Date (recorded) | Data de registro | "Recorded Date" → "Data de registro" |
| Download | Baixar | verb. "Download Scores" → "Baixar pontuações" |
| Easy / Easier | Fácil / Mais fácil | |
| Easiest | Mais fácil | "Easiest Player" → "Jogador mais fácil" |
| Hard / Harder | Difícil / Mais difícil | |
| Hardest | Mais difícil | |
| Login (noun) | Login | Untranslated. |
| Log in (verb) | Fazer login | "Log In With {0}" → "Fazer login com {0}" |
| Logout | Fazer logout | |
| Language | Linguagem | |
| Medium | Médio | |
| Page (start/end) | Página inicial / Página final | |
| Place (rank/position) | Posição | Used as a leaderboard/ranking column header (more idiomatic than `Lugar` in this context). |
| Private / Public | Privado / Público | "Make Private" → "Tornar privado" |
| Restart | Reiniciar | |
| Save | Salvar | "Save Scores" → "Salvar pontuações" |
| Submit | Enviar | Standard pt-BR for form submit. |
| Text View | Visualização em texto | |
| Tools | Ferramentas | |
| Upload Image | Carregar imagem | Aligns with existing `carregado` usage. |
| Total | Total | |
| Upload (verb / noun) | Upload / Carregar | Mixed. "Upload Scores" → "Upload de pontuações"; "uploaded" → "carregado". Lean on context. |
| Username | Nome de usuário | |
| Very Easy / Very Hard | Muito fácil / Muito difícil | |
| Video | Vídeo | |
| Age | Idade | |
| Filters | Filtros | |
| Settings | Configurações | |
| All | Todos | Plural masculine. (When the underlying noun is feminine, use `Todas`; pick per key context.) |
| Category | Categoria | |
| Description | Descrição | |
| Level | Nível | "Min/Max Level" → "Nível mín./máx."; "Min/Max" alone → "Mín./Máx." |
| Median | Mediana | |
| Min / Max (bare) | Mín. / Máx. | Abbreviated. Used as standalone column or filter labels. |
| Overview | Visão geral | |
| Remaining | Restante | |
| Copied to clipboard! | Copiado para a área de transferência! | Matches the existing "Copy to Clipboard" → "Copiar para a área de transferência" verb form. |
| Communities | Comunidades | |
| Create | Criar | |
| Done | Concluído | Same as `Completed`. |
| Last Updated | Última atualização | |
| Maximum / Minimum (full word) | Máximo / Mínimo | Used when English source spells it out (e.g. "Maximum Level" → "Nível máximo"). Distinct from abbreviated `Min./Máx.` for `Min/Max` keys. |
| Minutes / Seconds | Minutos / Segundos | |
| Saved! | Salvo! | Snackbar success message. Masculine default. |

### PIU domain

| English | pt-BR | Notes |
|---|---|---|
| Chart(s) | chart / charts | **Untranslated**, lowercase even mid-phrase. "Chart Type" → "Tipo de chart". "Saved Charts" → "Charts salvos". |
| Charts List | Lista de charts | |
| Chart Randomizer | Sorteador de charts | |
| CoOp | CoOp | Untranslated. "CoOp Aggregation" → "Agregação de CoOp". |
| Singles / Doubles | Singles / Doubles | Untranslated. |
| Difficulty Level | Nível de dificuldade | |
| Letter Grade | Letras de nota | Min/Max forms use singular: "Min Letter Grade" → "Letra de nota mín.", "Max Letter Grade" → "Letra de nota máx." Old/New pairs gender-agree: `antiga` / `nova` with `Letra`. |
| Letter-grade tier names (As, Ss, SSs, SSSs) | As, Ss, SSs, SSSs | **Untranslated**. Column-header labels for letter-grade counts ("how many A grades, how many S grades, …"). PIU jargon. |
| Mix | Versão | "Mix" → "Versão". XX, Phoenix proper names stay untranslated. |
| Phoenix | Phoenix | Game version proper name. Untranslated. |
| XX | XX | Game version proper name. Untranslated. |
| Plate | Plate | **Untranslated**. PIU community uses the English term in pt-BR contexts. |
| Pass (the verb / noun for completing a chart) | pass | **Untranslated**, lowercase. "Hide Completed Charts" → "Ocultar charts com pass". "Passed Count" → "Contagem de pass". "Not Passed Count" → "Contagem de músicas sem pass". Bare "Pass" / "Passes" → `pass` / `passes` (chart-series labels). Boolean column headers: "Passed" → `Com pass`, "Unpassed" → `Sem pass`. |
| Score (singular, generic) | Pontuação | "Score" → "Pontuação"; "Score State" → "Estado da pontuação". |
| Scores (plural / collection) | Pontuações | "Save Scores" → "Salvar pontuações"; "Official Scores" → "Pontuações oficiais"; "My Score" → "Minhas Pontuações" (intentionally plural in this entry). |
| Phoenix Score Calculator | Calculadora de pontuação da Phoenix | |
| Score Loss | Perda de pontuação | |
| Song | Música | "Song Name" → "Nome da música"; "Song Duration" → "Duração da música". |
| Song Artist | Artista da música | |
| Song Type | Tipo de música | |
| Title (in-game title award) | Título | "Title Progress" → "Progresso do título"; "Titles" → "Títulos". |
| To Do | Pendentes | "Add to ToDo" → "Adicionar à lista de tarefas"; "Show Only ToDo Charts" → `Mostrar somente charts "Pendentes"`. |
| Favorites | Favoritos | "Add to Favorites" → "Adicionar aos favoritos". |
| Tier Lists | Faixas de dificuldade | |
| Weekly Charts | Charts Semanais | `Charts` stays English (per the chart-untranslated rule); `Semanais` is the descriptive modifier. |
| Leaderboard | Classificação | |
| Players | Jogadores | |
| Tournaments | Campeonatos | |
| Popularity | Popularidade | |
| Progress | Progresso | |
| BPM | BPM | Untranslated. "Min BPM" → "BPM mín."; "Max BPM" → "BPM máx." |
| Difficulty Categorization | Categorização de dificuldade | |
| Note Count | Contagem de notas | Matches the "Contagem de pass" pattern. Min/Max: "Contagem mín./máx. de notas". |
| Personalized Difficulty | Dificuldade personalizada | |
| Player Count | Quantidade de jogadores | "Quantidade" reads more naturally than "Contagem" for the CoOp player-number numeric input. |
| PIU Tier List | Faixa oficial PIU | Page title; the official tier list provided by piugame.com. |
| Score Ranking | Ranking de pontuação | "Ranking" is a common pt-BR loanword. Distinct from `Leaderboard` → `Classificação`. |
| Scoring Level | Nível de pontuação | Matches the "Nível de dificuldade" pattern. |
| Skill | Habilidade | Chart trait/skill (runs, drills, twists, etc.). |
| Stage Pass | Pass do estágio | Tristate filter on chart-pass status. |
| Step Artist | Autor dos passos | Chart designer. Some pt-BR community usage leaves it in English; we translate. |
| Avg Plate | Plate média | `Plate` stays English (untranslated jargon); modifier translated. |
| Avg Score | Pontuação média | |
| Competitive Level | Nível competitivo | "Competitive Level: {0}" → "Nível competitivo: {0}". |
| Difficulty (bare noun) | Dificuldade | Distinct from `Difficulty Level` → `Nível de dificuldade`. |
| Pumbility | Pumbility | Untranslated. Proper-noun-style PIU concept. |
| Rating | Rating | **Untranslated**. Brazilian PIU community uses the English loanword (matches the `Pumbility`/`Plate`/`Bounty` policy). |
| Score Distribution | Distribuição de pontuação | "Show Score Distribution" → "Mostrar distribuição de pontuação". |
| Ungraded | Sem nota | Matches `sem pass` / `sem nota` family. "Not Graded Count" → "Contagem de músicas sem nota". |
| XX Progress | Progresso XX | No article — sidesteps the gender question for the legacy mix proper-noun. |
| Admin (role/area) | Admin | **Untranslated**. Role name. |
| Chart actions | Salvar / Atualizar / Criar chart | "Save Chart" → "Salvar chart"; "Update Chart" → "Atualizar chart"; "Chart saved" → "Chart salvo" (masculine — community treats `chart` as masc.). |
| Lifebar (one-word, the UI element) | lifebar | **Untranslated** when referring to the PIU UI element specifically. Bare `Life` translates as `Vida` (e.g. "Max Life" → "Vida máxima", "Life Threshold" → "Limite de vida"). Same split-treatment as `chart` (jargon untranslated) vs related Portuguese words. |
| Folder (PIU difficulty-level group) | folder | **Untranslated**. Brazilian PIU community uses both `folder` and `pasta`; we keep `folder` to match the loanword policy. E.g. "Folder Averages" → "Médias do folder"; "Weighted Average Scores By Folder" → "Pontuações médias ponderadas por folder". |
| Bounty / Bounties | Bounty / Bounties | **Untranslated**. PIU community concept. "Bounty Leaderboard" → "Classificação de bounties". |
| Anonymous | Anônimo | |
| Avatar | Avatar | **Untranslated**. Common loanword in pt-BR UI. |
| Calculated Tier List | Faixa calculada | Reuses the `Faixas de dificuldade` family. |
| Game Stats | Estatísticas do jogo | |
| User Matches / Match (vs another player) | Partidas do usuário / Partida | |
| Plates (plural) | Plates | **Untranslated**, plural form. "Plate Breakdown" → "Detalhamento de plates"; "Plate Distribution" → "Distribuição de plates". |
| Welcome (greeting) | Bem-vindo | Masculine default for the bare greeting. |
| Tournament / Campeonato (singular) | Campeonato | "Active Tournaments" → "Campeonatos ativos"; "Previous/Upcoming Tournaments" → "Campeonatos anteriores/próximos". |
| Qualifiers | qualifiers | **Untranslated**, lowercase. Brazilian tournament community uses both `qualifiers` and `qualificatórias`; we keep the loanword. E.g. "{0} Qualifiers Leaderboard" → "Classificação dos qualifiers de {0}" (`{0}` = tournament name — don't drop the placeholder). |
| Brackets (tournament) | Chaves | **Translated**. Standard pt-BR for tournament brackets. "{0} Brackets" → "{0} Chaves". |
| Seed (tournament seeding) | Seed | **Untranslated**. Tournament jargon, common loanword. |
| Stamina | stamina | **Untranslated**. Brazilian PIU community usage. E.g. "Stamina Session Builder" → "Construtor de sessão de stamina". |
| Plays (PIU attempts) | plays | **Untranslated**, lowercase mid-phrase. "Play Count" → "Contagem de plays"; "{0} Plays" → "{0} plays". Same loanword treatment as `pass`/`run`/`chart`. |
| Pre-Score (compound prefix) | pré-pontuação | "Points Pre-Score" → "Pontos pré-pontuação". |
| Rankings (plural noun, generic) | Rankings | **Untranslated**, matches `Rating` loanword policy. "World Rankings" → "Rankings mundiais"; "Score Rankings" → "Rankings de pontuação". Distinct from `Leaderboard` → `Classificação`. |
| Tag / Tags | Tag / Tags | **Untranslated**. Brazilian Portuguese tech UI loanword. |
| Judgment terms (Bad / Miss / Perfect / Great / Good) | Bad / Miss / Perfect / Great / Good | **Untranslated**, including plural forms (`Bads`, `Misses`, `Greats`, `Perfects`, `Goods`). Brazilian PIU community uses the English judgment terms. |
| X Calculator | Calculadora de X | "Phoenix Score Calculator" → "Calculadora de pontuação da Phoenix" (existing); "Rating Calculator" → "Calculadora de rating"; "PIU Life Calculator" → "Calculadora de vida do PIU". |
| Delete | Excluir | Action verb. Distinct from `Remove from X` → `Remover de X` (existing). |

- **Possessives**: "Minhas Pontuações", "sua conta", "seu progresso" — possessive precedes noun, agrees in gender/number.
- **"With pass" / "without pass"**: phrased as `com pass` / `sem pass`. See "Hide Completed Charts" → "Ocultar charts com pass".
- **App self-reference**: "Rastreador de Pontuações" (the app's name in pt-BR). Used in disclaimers about account creation, password storage, etc.
- **Disclaimer voice**: existing privacy / make-public / make-private disclaimers use full sentences with `você`, dropped commas, and Portuguese conjunctions (`e`, `ou`, `mas`). Match that register — neither stiff nor slangy.
- **`Show X` toggles**: render as `Mostrar X` (lowercase X). E.g. "Show Age" → "Mostrar idade", "Show Skills" → "Mostrar habilidades", "Show Step Artist" → "Mostrar autor dos passos".
- **`Min/Max X` filter labels**: prefer postfixed abbreviation `X mín.` / `X máx.` over prefixed `Mín./Máx. X`. E.g. "Min BPM" → "BPM mín."; "Max Letter Grade" → "Letra de nota máx."
- **`(Data Backed)` parenthetical**: render as `(Baseado em dados)` / `(Baseada em dados)` — gender-agree with the preceding noun. E.g. "Pass (Data Backed)" → "Pass (Baseado em dados)" (`Pass` masculine); "Score (Data Backed)" → "Pontuação (Baseada em dados)" (`Pontuação` feminine).
- **`Old X` / `New X` pairs**: render as `X antigo(a)` / `X novo(a)` — gender-agree with the noun. E.g. "Old Letter Grade" → "Letra de nota antiga", "New Letter Grade" → "Letra de nota nova" (`Letra` feminine).
- **`Show X only` / `top` references**: "Show Top Only" → "Mostrar somente o topo" (literal). "Show Only ToDo Charts" → `Mostrar somente charts "Pendentes"` (established).
- **Tech loanwords**: `cache`, `hash`, `URL`, `Rating` stay untranslated — universal in pt-BR tech UI. E.g. "Clear Cache" → "Limpar cache"; "Youtube Hash" → "Hash do YouTube".
- **Decimal separator**: pt-BR uses comma — `9,6` not `9.6`. Localize numeric values inside translated prose.
- **Source typos in long-key prose**: when the English key has a clearly-broken sentence (e.g. missing word), translate the *intended* meaning so the pt-BR reads as correct grammar. Don't preserve the typo.
- **PIU community proper nouns / community jargon** in prose stay English: `run` (a play-through), `Rainbow` (lifebar color phase ≥1000), `data-mine` / `data-mining`, mix names (`NX2`, `Prime`, `XX`, `Phoenix`), and contributor names (`KyleTT`, `FEFEMZ`, `Team Infinitesimal`).
- **"To perfect" (verb — to achieve a Perfect grade)**: render as `tirar perfect`. E.g. "harder for higher level players to perfect" → "mais difíceis para jogadores de nível mais alto tirarem perfect". The community-jargon `perfectar` exists but is less standard.
- **`Is X` boolean column headers**: drop the `Is` prefix, render the noun/adjective alone. E.g. "Is Warmup" → "Aquecimento", "IsBroken" → "Quebrada". `É X` reads stilted as a column header.
- **Inline conjunctions composed via placeholders**: when English source uses tiny separately-keyed words (`are`, `are not`) that get composed into a sentence at runtime, translate each as the grammatical equivalent that fits the host sentence (`são` / `não são`). Verify by reading the host string with each value substituted.

## Open decisions (terms upcoming batches will need)

Pulled from the 442 missing keys. Each is a term that doesn't yet have an established pt-BR translation in the resx, and that future batches will hit. Decide once per term, then add the row to **Established term mappings** above and use it.

### PIU domain — high frequency

| English | Recommendation | Notes |
|---|---|---|
| Pumbility | **Pumbility** (untranslated) | Proper noun for PIU's composite player rating; community uses the English term. |
| UCS | **UCS** (untranslated) | Acronym (User-Created Step). Untranslated everywhere. |

### App / generic UI — high frequency

| English | Recommendation | Notes |
|---|---|---|
| Add | Adicionar | |

## Lifebar terms (Life Calculator redesign, 2026-07-26)

Settled with the `/LifeCalculator` rebuild (LIFECALC-001, LIFECALC-002, LIFECALC-012, LIFECALC-014). These
extend the existing `lifebar` (untranslated) / `Vida` split above.

| English | pt-BR | Notes |
|---|---|---|
| Overflow (life above the visible 1000) | transbordo | The owner's chosen English term is "overflow", never "reserve" — one root everywhere. Translated rather than kept English: unlike `lifebar` and `chart`, it isn't community jargon. |
| Visible bar | barra visível | |
| Rainbow (the full visible bar) | Rainbow | Stays English, matching the judgment-term loanword policy. |
| Gain multiplier | multiplicador de ganho | Bare "multiplier" mid-sentence → `multiplicador`. |
| Break (a miss or bad that ends a combo) | quebra | `Combo between breaks` → `Combo entre quebras`. |
| Stage break (the song interrupted) | `stage break` (EN) | Jargão PIU, mantido em inglês minúsculo em prosa — distinto de `quebrada` (Broken), que é uma tentativa que terminou e falhou. `Stage break · {0}% in` → `Stage break · aos {0}%`. |
| Settles at (converges to) | estabiliza em | `Where life settles` → `Onde a vida se estabiliza`. |
| Cliff (the survival threshold) | penhasco | Deliberately literal — the metaphor is the point. |
| Run (a single play attempt) | run | Untranslated, matching the community's own usage. |

## Process for future batches

1. Pick a feature folder (Tournaments, Tier Lists, Progress, Admin, Tools, etc.).
2. List its English keys (`grep -oP '(?<=L\[")[^"]+' ScoreTracker/ScoreTracker/Pages/<Folder>/**/*.razor` or similar).
3. Cross-reference against `App.pt-BR.resx` to find which are missing.
4. Translate using this glossary. **If a new term needs a decision, add a row to "Established term mappings" before translating.**
5. `dotnet build ScoreTracker/ScoreTracker.sln -c Release` to confirm resx well-formedness.
6. PR titled like `Translate <Folder> to pt-BR (Phase N)`.

## PUMBILITY peers (Phoenix 2 projection, 2026-08-16)

The `/Pumbility` peer line and the tier lists' PUMBILITY lens name one group: players within ±3 rungs
of you on the PUMBILITY level ladder holding a full 50-chart pool of the type — **until round eight (2026-09-01, PERSTL-011, PMBPLAY-007), when the group became the players whose pool of the type sits within 500 below and 250 above yours.** The rung-band sentences below are retired; the window sentences reuse the same terms for *pool* and *peers*.

| English | pt-BR | Notes |
|---|---|---|
| PUMBILITY peers | pares de PUMBILITY | `pares`, per the existing `Vs. pares`. |
| within 3 levels of you with a full pool | a ±3 níveis de você e com o conjunto completo | `conjunto` for pool, per the existing Pool → Conjunto; `±3` mirrors `em ±1 nível`. |
| you stand on {0} | você está em {0} | Same as `you sit at {0}`; {0} is a rung name in the game's notation, never translated. |
| Peers IQR | IQR dos pares | The `/Pumbility` targets' column: the peers' first and third quartiles as two grades. `IQR` rather than `IIQ`/`AIQ` — the site's audience reads the English acronym on every stats tool, and the label exists to tell a reader who knows the term that it is not a min–max. |
| From {0} peers | Com {0} pares | The column's tooltip; same shape as `From {0} scores` → `Com {0} pontuações`. |

## March of Murlocs (2026-09-05)

Terms fixed by the Slice 4a read surfaces (MOM-015, MOM-023, MOM-025):
the Season page, the Session Breakdown, the seasons dialog and the share card. "Session" is the
event's one word for a run and follows the existing Session / Sessions keys.

| English | pt-BR |
|---|---|
| season | temporada |
| session | sessão |
| board | quadro |
| downtime | descanso |
| balanced level | nível balanceado |
| Draft | Rascunho |
| Planner | Planejador |
| Past seasons | Temporadas anteriores |
| Doubles / Singles | Doubles / Singles (unchanged) |
| 1st / 2nd / 3rd / 4th | {0}º for every place |

## The Rules page (2026-09-06)

Terms fixed by the Rules page (MOM-024), the rules of
record since the Google Doc retired, and the keep-the-better messages on the record page (MOMREC-005, MOMREC-011, MOM-012). The
March of Murlocs table above still governs season, session, board and downtime.

| English | pt-BR |
|---|---|
| rules | regras |
| window (the 1:45) | janela |
| buzzer | buzina |
| clock | relógio |
| grade multiplier | multiplicador de grau |
| level value | valor do nível |
| stamina bonus | bônus de resistência |
| broken score | pontuação quebrada |
| stage break | stage break (unchanged) |
| plate | placa |
| short cut / full song | short cut / full song (unchanged) |
| modifiers | modificadores |
| Winter / Spring / Summer / Fall | Inverno / Primavera / Verão / Outono |
| Perfect Game | Perfect Game (unchanged) |
| play (a run of a chart) | jogada |
| the meta | o meta |

### The newcomer card (2026-09-06)

The Season page's card for a viewer who has never published a session (MOMPLAN-002, MOM-019, MOM-020); the Rules-page terms above apply.

| English | pt-BR |
|---|---|
| New here? | Novo por aqui? |
| Read the rules | Ler as regras |
| timed by you | cronometrada por você |

### Recording and planning, slice 4b (2026-09-06)

Submit, the journal import dialog, the Planner and the My Sessions on-ramp (MOMREC-003, MOMREC-004, MOMREC-008, MOMREC-009, MOMREC-010, MOMREC-011, MOMPLAN-010, MOMPLAN-011, MOMPLAN-013, MOMPLAN-014, MOMPLAN-017, MOMPLAN-018, MOMPLAN-020, MOMPLAN-022). A session's own vocabulary is above; these are the terms the write surfaces added.

| English | pt-BR |
|---|---|
| draft (an unpublished session) | rascunho |
| record book | caderno de recordes |
| set | set (unchanged) |
| rest chart | chart de descanso |
| finisher | fechamento |
| window (the 1:45) | janela |
| push (how hard) | forçar |
| publish | publicar |
| import | importar |
| closing chart | chart de fechamento |
