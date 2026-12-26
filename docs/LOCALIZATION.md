# Translating PIU Scores

What a word is called today is in the language files, `ScoreTracker/ScoreTracker/Resources/App.<locale>.resx`. This page
holds what they can't show: how each language talks, and which words are settled.

## Every language

1. **Text that goes live lands in all nine languages at once,** in alphabetical place. `LocalizationKeyTests` checks
   that, and that no two keys differ only by capitals.
2. **Look the word up before choosing one.** Search that language's file for how it already says it, and use the form
   most lines use. Where a file disagrees with itself, the settled word is below.
3. **Keep as they are:** `{0}` and the like, in whatever order the language wants; names (PIU Scores, Phoenix, Discord,
   songs, artists, players); words in capitals (BPM, PG, PUMBILITY); in-game jokes; piucenter's badge names; and the
   game words in LANG-013.
4. **A natural sentence beats a faithful word.** The Spanish volunteer's warning: machine translation fails on whole
   sentences, not on single words.
5. **Mix** is 시리즈 (Korean), バージョン (Japanese), versión (Spanish), versão (Portuguese), and stays Mix in French and
   Italian.
6. **Life above the visible bar is "overflow",** never "reserve": desbordamiento, débordement, eccedenza, transbordo,
   オーバーフロー, 오버플로우.
7. **Sentence case** in the European languages, even where the English has Capitals On Every Word. A comma for decimals.
8. **Text with a link or bold part inside it isn't cut into pieces.** Word order differs, and the pieces stop making
   sense.
9. **A recap's names are somebody talking to a friend:** its types, kinds of year, badges and achievements. In Japanese
   and Korean they may be casual: "New Shoes?" is 靴、変えた？ and 신발 바꿨어?. The sentences around them stay polite.

## Spanish (Spain), es-ES

From a form that Errlena, of PiuSpain, filled in during July 2026. Her answers win over anything here.

- *Tú*, and *vosotros* for several people. Buttons in the infinitive: Guardar, Ocultar. `Bienvenido/a` where a gender is
  forced.
- Questions get both marks. Exclamations only close (`Guardado!`), the way she wrote them.
- Spain's words: media, fallo, añadir, vídeo, competición, ajustes. Never promedio, falla or agregar. Never copy a line
  from the Mexican file.
- In English: score, leaderboard, plate, rating, folder, tier list, skill, break, and pass as a noun. About half the
  lines have drifted to *puntuación*: hers is *score*.
- One attempt is an *intento*. A letter grade is a *nota*. To perfect a chart is *hacer un PG*. Completed is
  *conseguido*, cleared is *superado*.

## Spanish (Mexico), es-MX

- All of Latin America reads this one by default, not only Mexico. A word only Mexico knows loses the others.
- *Tú*. The few lines that say *usted* are left over from the first version.
- *Puntaje*, though many lines say *puntuación*. Eliminar, subir, descargar, iniciar sesión.
- Both marks on questions and exclamations.
- *Chart* is masculine and stays English. *Tier List* is feminine. Pase, placa, carpeta, and clasificación for a
  leaderboard.
- Min and max come after the word: `BPM mín`.

## French, fr-FR

- *Vous*, always. Some lines have slipped to *tu*: don't copy them.
- *Chart* isn't settled. Two lines in three say *un chart*, the rest *une chart*, and no French player has ruled. Match
  the page you're editing. *Tier List* is feminine.
- Leaderboard, rating and pass stay English. A folder is a *dossier*, a plate a *plaque*, a ranking a *classement*.
- *Uploader* reads better here than *téléverser*. Hide is *masquer*.
- A normal space before `?`, `!` and `:`. Proper French wants a non-breaking one: change every line at once, or none.

## Italian, it-IT

- *Tu*, with the word itself left out: *Sei al primo posto!*
- *Chart* is masculine and the same in the plural. Tier List, UCS and lifebar are feminine. *Lo* before s plus a
  consonant, and before z. Real accents (*città*), straight apostrophes.
- Classifica for a leaderboard, cartella for a folder, punteggio, qualificazioni, *voto in lettere*. Plate, rating,
  Singles and Doubles stay English.

## Portuguese, pt-BR

- *Você*. *Chart* is masculine and stays English, with plate and rating.
- A pass is *pass*: `com pass`, `sem pass`. Pontuação, classificação for a leaderboard, pasta for a folder, resistência
  for stamina, letra de nota, campeonato.
- Min and max come after the word: `BPM mín.`

## Japanese, ja-JP

Started by nabulator, a player.

- です／ます: no formal keigo, no plain form, but in a recap's names (rule 9). Full-width marks （）：。、 and half-width
  numbers. さん after a player's name.
- A chart is 譜面, and チャート is a slip. スコア, プレート, フォルダ, プレイヤー, コミュニティ, ピア, ランキング for a
  leaderboard, ランク for a grade.

## Korean, ko-KR

- Formal, ending in -습니다, and asking with -세요. Never 해요체 or 반말, but in a recap's names (rule 9).
- Half-width marks. A space between Korean and a Latin word, none before 님 or a particle.
- A chart is 채보 and a score is 점수: 차트 and 스코어 are slips. 등급, 폴더, 플레이트, 플레이어, 동료, 리더보드,
  티어리스트. An average is 평균; 중급 is only the middle difficulty.

## Murloc, en-ZW

The joke language, and it only works if it commits.

- **Only the letters a b g l m o p r u.** A test checks.
- **Never bend an English word.** "Search" is not "Srglrch". Build it from these: mrgl mrg mr murgl murg mur murp morp
  morg mo gl glr grgl grg gro grog rgl rorg ro rorgl blub blurg blarg brgl blgrl glub glorg glarg argl arg urg ur plgl
  prgl lurg lrgl mrp marg magl gurg murm mrrgl grrgl murrgl grorp mrogl.
- **One English word, one Murloc word, everywhere.** Find it in the file before making one up. Same number of words and
  the same capitals as the English.
- **More r means more of it:** very hard is `Mrgl Grrrrrrrrrrmgrl`. A doubled word is the most of all.
- Names and words in capitals stay, so a Murloc can still find the login page. The test has the list.

## The Chart Randomizer's words

Chosen together, so a draw reads the same on every page that shows one.

| English | es-ES | es-MX | pt-BR | fr-FR | it-IT | ko-KR | ja-JP | en-ZW |
|---|---|---|---|---|---|---|---|---|
| draw, the set of cards | sorteo | sorteo | sorteio | tirage | estrazione | 추첨, 추첨 결과 | 抽選, 抽選結果 | blubrgl |
| card | carta | carta | carta | carte | carta | 카드 | カード | gurbl |
| match, of two players | duelo | duelo | partida | match | match | 매치 | 試合 | blurgur |
| preset | preset | preset | preset | préréglage | preset | 프리셋 | プリセット | gromurgmurm |
| Randomize | Sortear | Sortear | Sortear | Tirer au sort | Estrai | 무작위 추첨 | 抽選する | Rmrgmrm |
| Redraw | Nuevo sorteo | Nuevo sorteo | Ressortear | Relancer | Riestrai | 재추첨 | 再抽選 | Mrgblubrgl |
| Protect | Proteger | Proteger | Proteger | Protéger | Proteggi | 보호 | 保護 | Gurgurgl |
| Held, a card's state | Protegida | Protegida | Mantida | Protégée | Protetta | 보호됨 | 保護中 | Grogro |
| Veto | Vetar | Vetar | Vetar | Bannir | Escludi | 밴 | 拒否 | Momo |
| Vetoed | Vetada | Vetada | Vetada | Bannie | Esclusa | 밴됨 | 拒否済み | Momogro |
| Staff | Staff | Staff | Equipe | Staff | Staff | 스태프 | スタッフ | Braglgrog |
| Head TO | Organizador/a principal | Organizador principal | TO principal | Orga principal | TO capo | 총괄 주최자 | 主催者代表 | Ropgl TO |
| TO | Organizador/a | Organizador | TO | Orga | TO | 주최자 | 主催者 | TO |
| Assistant | Ayudante | Ayudante | Assistente | Assistant | Assistente | 진행 보조 | アシスタント | Braglmorp |

## Editing the files

- **Edit them as text.** Saving one through an XML library rewrites hundreds of lines nobody changed. Keep the BOM and the
  Windows line endings.
- **Before removing a key,** search for its text everywhere, not only in `L["..."]`. Discord commands, widget names and some
  groupings look theirs up at run time.
- **A wrong word may be the wrong key.** When a player reports one, check which key the page asks for before changing a
  translation.

## A tenth language

Add it to `SupportedCultures`, copy the English file, and find a player who speaks it. The form they answer is in the
owner's notes.
