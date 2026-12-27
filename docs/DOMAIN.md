# The words PIU Scores uses

[Pump It Up](https://en.wikipedia.org/wiki/Pump_It_Up_\(video_game_series\)) is a dance arcade game by Andamiro: players
step on five arrows in time with music. These are the words a reader would get wrong. How a thing is worked out is in its
spec, named where that helps.

## The game

- **Mix:** one version of the game, such as XX, Phoenix or Phoenix 2. Every level, score and record belongs to one mix.
  Phoenix and Phoenix 2 score a play the same way, and their records stay apart.
- **Rise** and **Rise Arcade:** the two modes of *Pump It Up RISE*, the PC game, each a mix of its own. Rise has its own
  charts, levels and grades, played on a keyboard. Rise Arcade is Phoenix 2's charts on a keyboard.
- **PIU Scores Watcher:** the Windows app that records Rise plays as they happen and sends them in. It has its own
  repository.
- **Platform:** pad or keyboard. A pass on one says nothing about the other.
- **Version:** a patch of a mix, such as 1.03.0. A chart keeps the version of each mix it first appeared in.
- **Channel:** where a song sits on the machine's song list, such as K-Pop. The same song can sit in different channels on
  two mixes.
- **Song:** a title is unique within a mix, not across them. A ghost chart's song can share one.
- **Chart:** one arrangement of a song to play: a type and a level, written S18 or D22. It keeps its id on every mix, and
  its level can differ.
- **Folder:** every chart of one type at one level on a mix. Folders don't lose charts.
- **Half-Double:** the chart type played on six panels. It counts with the Doubles, and it is never a Double at another
  level.
- **Ghost chart:** a chart that keeps scores and a leaderboard of its own and counts toward nothing else (GHOST-002). It's
  a ghost on one mix at a time: Rise's Skill Up mixes are ghosts on Rise, and the half-doubles Phoenix 2 borrows from Rise
  are ghosts there and ordinary charts on Rise.
- **UCS:** a chart made by a player. This site doesn't track them, and they never count toward PUMBILITY.

## A play

- **Phoenix score:** 0 to 1,000,000, nearly all of it accuracy. Combo barely counts.
- **XX score:** the scoring before Phoenix, built on combo. It can go far above 1,000,000.
- **Letter grade:** the letter a score earns. Each mix has its own floors: 900,000 is an AA on Phoenix and an A+ on
  Phoenix 2.
- **Plate:** a second award, for how few notes went wrong. Only a pass earns one.
- **Mark:** what Rise gives in place of a plate: Perfect Game, Full Combo or No Miss.
- **Broken:** the play reached its last note, but the life bar had emptied on the way. It has a real score and no plate.
- **Stage broken:** the stage ended before the last note. It's kept as a play with no score, and it is never a record.
  Broken and stage broken are different things.
- **Walk-off:** a stage break with nothing hit. It's never kept (BEST-006).
- **Personal best,** or **record:** the play that stands for a player on a chart. A pass beats a broken play, whatever the
  scores (BEST-002).
- **Judgment:** what the game calls one step: Perfect, Great, Good, Bad or Miss.
- **Max combo:** the longest run a play kept going. The official site never shows it, so it's worked out from the score and
  the judgments, and only when they cover the whole chart.
- **Lifebar** and **overflow:** the bar a player sees holds 1,000 life. The overflow is the life above it, which the game
  never shows and which grows with the chart's level.

## A player

- **PUMBILITY:** the game's rating of a player, added up from their best fifty charts. Phoenix has one formula, and
  Phoenix 2, Rise and Rise Arcade share another. No other mix has a PUMBILITY (PMBCALC-001).
- **Pool:** the fifty charts a PUMBILITY is added up from. Phoenix 2 also has a pool of singles and one of doubles, and
  those two don't add up to the whole.
- **CO-OP Rating:** a number of its own, added up from every co-op passed. It's never part of PUMBILITY (RATING-006).
- **PUMBILITY level:** the small steps between Phoenix 2's gem titles. The game shows one only as a badge (TITLE-005).
- **Competitive level:** how high a player scores and on what levels, read from their hundred best (RATING-008).
- **Peers:** the players a score is measured against. Each player picks who counts (PEERS-003). Never "cohort".
- **PUMBILITY peers** are the players whose PUMBILITY is near yours (PMBPLAY-007). **Competitive peers** are those whose
  competitive level is (RATING-009).
- **Prevalence:** how much of your PUMBILITY peers' pools one chart makes up. **Variability:** how far apart their scores
  on it are.
- **Playstyle archetype:** one of five names for how someone plays, such as Pass Pusher. They are ways to play, never a
  ladder (RATING-014).
- **RISE linked:** said of a player whose arcade account is linked to their Steam account for RISE. The machine opens the
  songs of the R!SE Vol.1 channel to them alone. The site goes by the player's own switch, or else by their scores
  (CHANNEL-015).
- **Title:** an award the game gives. It's saved by its name, so renaming one loses every row under the old name.
- **Session:** a player's imports on one mix, until eight hours pass without one. Each import is also a **stored session**
  of its own, because Undo works one import at a time.
- **Season:** a calendar quarter of Phoenix 2 with records of its own. A **seasonal best** is a player's best play of that
  quarter, even below their record. A **season rating** is a chart's level for that quarter, where it was moved.

## The site

- **Tier list:** a folder's charts sorted by how hard they are, or by another measure, worked out from players' scores.
- **Badge:** something a chart asks of a player, such as twists or brackets, as PIU Center measures it. It's the site's
  word for a skill. In a recap it's something else.
- **Recap:** a stretch of a player's Pump It Up, such as their 2026, told back to them in slides (DECK-001). In a recap a
  **badge** is a habit of the player's, such as opening every session with the same song, and never a skill a chart asks
  for (Y26BADGE-001). An **achievement** is something they did, once (Y26FEAT-001). Their **type** is what their habits
  make them, one of sixteen (Y26TYPE-001), and their **kind of year** is what happened in it, one of thirteen
  (Y26TYPE-009).
- **Weekly Charts:** the charts PIU Scores draws each week for everyone to play. The official site has nothing to do with
  them.
- **Community:** a group of players with leaderboards of its own. Every country is one, and so is World.
- **Census:** on its own, the official site's count of a player's scores by level, compared with ours to find what an
  import missed. The code has two more counts by that name: who holds which chart, for Hardmode and for the chart page.
