---
prefix: CXLATE
---
# Comment translation - reading comments in your language

## Purpose

A chart's public and community comments are written in whatever language their authors use. PIU Scores hands each
one to the translation pipeline when it is posted, answered or edited, keeps the translations that come back, and
shows every reader the comment in their own language where it can: a translated comment says so ("Translated from
{0}") and offers Show original, a comment still waiting can say "Queued for translation", and a reader can pick the
language they read comments in with Read in. Personal notes are never translated. Which languages the pipeline
translates into, how it batches and when, and its spend ceiling belong to the translation pipeline's own spec (see
XLATE-001, XLATE-004, XLATE-005); the comments themselves, their links and their moderation have specs of their own.
The language-model provider that writes the translations is another system, and its behavior is not described here.

## Requirements

### Requirement: CXLATE-001 Comments are handed over when they are written, notes never
Posting a public or community comment, replying to one and editing one MUST each hand the comment's text to the
translation pipeline, its links lifted to markers (see CLINK-009), and MUST stamp the comment as queued at that
moment; a personal note MUST NOT be handed over or stamped. What the pipeline then sends to the provider, and when, is
XLATE-001's and XLATE-005's.

| Written | Handed to the translation pipeline |
|---|---|
| a public comment, or a reply to one | yes |
| a community comment, or a reply to one | yes |
| an edit of either | yes, the edited text |
| a personal note, or an edit of one | never |

#### Scenario: a note stays out of the queue
- **GIVEN** PlayerOne is signed in on a chart's Comments tab
- **WHEN** they save a personal note on the chart
- **THEN** nothing is handed to the translation pipeline
- **AND** the note carries no queued stamp

### Requirement: CXLATE-002 The language a comment was written in
A comment MUST hold only the translations the pipeline made for its current words (see XLATE-001), and the language
it was written in MUST be the one the pipeline detected, unknown until its first translation lands and forgotten again
on an edit (see CXLATE-005), never the language its author reads the site in.

#### Scenario: a Korean comment written while browsing in English
- **GIVEN** PlayerTwo browses the site in English and writes a comment in Korean
- **WHEN** its translation lands
- **THEN** an English reader sees it marked "Translated from 한국어"

### Requirement: CXLATE-003 A finished translation lands as the table says
A translation the pipeline finishes (`TextTranslatedEvent`, see XLATE-011) MUST be kept on its comment only as the
table says, and a kept translation MUST replace every translation the comment had before, in one step, together with
the language the comment was written in.

| `TextTranslatedEvent` field | On the comment |
|---|---|
| `SourceKey` | names the comment; a key that is not a chart comment's is ignored |
| (the comment) | nothing is kept for a comment that is gone, deleted or removed, or a personal note |
| `SourceText` | must equal the comment's current text with its links marked; otherwise the whole event is ignored |
| `SourceLanguage` | kept as the language the comment was written in |
| each of `Translations`, by its locale | its markers are replaced by the comment's links and it is kept only as CLINK-009 says, and only when it is 2,000 characters or fewer; otherwise that one translation is dropped |
| (no translation kept) | nothing on the comment changes |
| `TranslatedBy` | kept beside each translation; no page shows it |

#### Scenario: a translation of words since edited
- **GIVEN** PlayerThree's comment was queued as "the drill at 1:20 is the whole chart", then edited to "the drill at 1:40 is the whole chart"
- **WHEN** the translation of the first text arrives
- **THEN** none of its translations is kept

#### Scenario: one translation over the limit
- **GIVEN** a translation arrives for PlayerFour's comment with an English translation of 400 characters and a Korean one of 2,100
- **WHEN** it lands
- **THEN** the comment keeps the English translation
- **AND** it has no Korean translation

### Requirement: CXLATE-004 A translation the pipeline gives up on ends the queued promise
When the translation pipeline reports that it gave up on a comment's text (`TextTranslationFailedEvent`, see
XLATE-012), the comment's queued stamp MUST be cleared, so it stops showing "Queued for translation" (see CXLATE-009);
translations it already has MUST be left as they are. A report for a key that is not a chart comment's MUST be
ignored.

#### Scenario: a refused text
- **GIVEN** PlayerFive's comment was queued an hour ago and has no translations
- **WHEN** the pipeline reports it gave up on that comment's text
- **THEN** readers of every language see the comment as written, with no badge

### Requirement: CXLATE-005 An edit throws away the old translation
Editing a public or community comment MUST delete every translation it has and forget the language it was written in,
and MUST hand the edited text over (see CXLATE-001), so that until the new translation lands every reader sees the
edited comment as written, with the badge where CXLATE-009 gives it. An edit MUST be handed over however recently the
comment was last queued or translated; how soon the pipeline sends it on is XLATE-006's.

#### Scenario: an edit minutes after a translation
- **GIVEN** PlayerSix's comment was translated into Spanish ten minutes ago
- **WHEN** PlayerSix edits it
- **THEN** a Spanish reader sees the edited text as written
- **AND** the edited text is handed to the pipeline

### Requirement: CXLATE-006 A comment that leaves the page takes its translations with it
When a comment is deleted by its author, removed by a moderator, erased by an account purge or archived with a
deleted community, its translations MUST be deleted and the translation pipeline MUST be told to discard whatever it
still holds for that comment's text.

#### Scenario: a deleted comment
- **GIVEN** PlayerSeven's public comment has English and Korean translations
- **WHEN** PlayerSeven deletes it
- **THEN** both translations are gone
- **AND** the pipeline is told to discard the comment's text

### Requirement: CXLATE-007 Which version of a comment a reader sees
Each public or community comment MUST be shown to a reader in the version the table picks for their reading
language - their Read in pick when they have one (see CXLATE-010), otherwise the language the page is written in
(see LANG-002) - with languages compared without their region; a pick MUST stand in for the page's language
entirely. A personal note, and a deleted or removed comment, MUST NOT be shown translated.

| The comment | The reader sees |
|---|---|
| written in the reader's language, any region | the comment as written |
| has a translation in the reader's language | that translation |
| has no translation in the reader's language | the comment as written - never another language's translation |

| The page's language | A comment in another language reads, once translated, in |
|---|---|
| English (`en-US`), Murloc (`en-ZW`) | the English translation |
| Español (México) (`es-MX`), Español (España) (`es-ES`) | the Spanish translation |
| Français (`fr-FR`) | the French translation |
| 한국어 (`ko-KR`) | the Korean translation |
| Português (`pt-BR`) | the Portuguese translation |
| 日本語 (`ja-JP`), Italiano (`it-IT`) | the comment as written |

#### Scenario: a Mexican reader of a Spanish comment
- **GIVEN** PlayerEight browses in Español (México), and a comment written in peninsular Spanish has English and Korean translations
- **WHEN** PlayerEight opens the chart's Comments tab
- **THEN** the comment reads as its author wrote it, with no badge

#### Scenario: a Japanese reader
- **GIVEN** PlayerNine browses in 日本語 with no Read in pick, and a Korean comment has all four of its translations
- **WHEN** PlayerNine opens the chart's Comments tab
- **THEN** the comment reads in Korean, as written

#### Scenario: a pick stands in for the page's language
- **GIVEN** PlayerTen browses in English with Read in set to español, and a comment written in Spanish has an English translation
- **WHEN** PlayerTen opens the chart's Comments tab
- **THEN** the comment reads in Spanish, as written

### Requirement: CXLATE-008 A translated comment says so and offers its original
A comment shown in a translation MUST carry the mark "Translated from {0}", naming the language it was written in by
that language's own name, and a Show original action, which MUST behave as the table says and MUST last only while the
comment's row is on screen. What a report records of a translation is CMOD-001's.

| On a translated comment | What happens |
|---|---|
| the mark | "Translated from {0}", e.g. "Translated from 한국어" |
| Show original | the comment shows its author's words, the mark reads "Original" and the action reads Show translation |
| Show translation | the translation and its mark come back |
| a comment shown as written | no mark and no Show original |

#### Scenario: reading the author's own words
- **GIVEN** PlayerEleven reads a Korean comment in its English translation, marked "Translated from 한국어"
- **WHEN** they choose Show original
- **THEN** the comment shows the Korean its author wrote
- **AND** the mark reads "Original" and the action reads Show translation

### Requirement: CXLATE-009 "Queued for translation" promises only what is coming
Where the translation pipeline has its API key (`ClaudeApi:ApiKey`), a comment MUST show "Queued for translation"
beside its author's name, over its words as written, exactly when every condition below holds, and otherwise MUST NOT;
a comment that shows it offers no Show original.

| The badge shows only when all of these hold |
|---|
| the comment was queued less than three days ago, and the pipeline has not given up on it (see CXLATE-004) |
| no translation of the comment has landed since |
| the language it was written in is not known yet, or is not the reader's language |
| the reader's language (see CXLATE-007) is English, Spanish, French, Korean or Portuguese |

#### Scenario: a Japanese reader is promised nothing
- **GIVEN** a comment was queued an hour ago and has no translations yet, and PlayerTwelve browses in 日本語 with no Read in pick
- **WHEN** PlayerTwelve opens the chart's Comments tab
- **THEN** the comment shows as written with no badge

#### Scenario: the promise runs out
- **GIVEN** a comment was queued four days ago and has no translations, and PlayerThirteen browses in Português
- **WHEN** PlayerThirteen opens the chart's Comments tab
- **THEN** the comment shows as written with no badge

### Requirement: CXLATE-010 Read in picks the language a reader reads comments in
Where the translation pipeline has its API key (`ClaudeApi:ApiKey`), the Comments tab MUST offer a Read in menu on its
public and community chips, never on Notes, holding Automatic and the five translation languages of XLATE-001 -
English, español, français, 한국어, português, each by its own name - with a tick on the current choice. Picking a
language MUST remember it under `Comments__ReadIn` (kept as ACCOUNT-014 says) and read the comments again in it;
picking Automatic MUST clear it, returning the reader to their page's language. The choice MUST apply from the next
time comments are read, for a visitor who is not signed in as well.

#### Scenario: a Japanese reader opts into English
- **GIVEN** PlayerFourteen browses in 日本語, and a Korean comment has an English translation
- **WHEN** they pick English under Read in
- **THEN** the comment reads in its English translation, marked "Translated from 한국어"
- **AND** the choice is remembered for their next visit

#### Scenario: Automatic
- **GIVEN** PlayerFifteen browses in English with Read in set to español
- **WHEN** they pick Automatic
- **THEN** foreign comments read in their English translations again

### Requirement: CXLATE-011 The step chart's comment panel reads the same version
The step chart's comment panel MUST show each comment, and a marker's card its words, in the version CXLATE-007 picks
for the reader, using the same remembered Read in choice as the Comments tab, and MUST show neither the translation
mark nor Show original.

#### Scenario: a Korean comment on the step chart
- **GIVEN** PlayerSixteen browses in English, and a Korean comment pointing at a second of the chart has an English translation
- **WHEN** they open it in the step chart's comment panel
- **THEN** it reads in its English translation, with no "Translated from" mark

### Requirement: CXLATE-012 Without the API key, nothing is promised
Where the translation pipeline has no API key (`ClaudeApi:ApiKey` absent, empty or only spaces), a comment MUST NOT
show "Queued for translation", and the Comments tab MUST offer the Read in menu of CXLATE-010 only while a comment on
the page already has a translation; comments MUST still be handed to the pipeline as CXLATE-001 says, to wait there
(see XLATE-002), and translations already kept MUST still be shown as CXLATE-007 says.

#### Scenario: a parked pipeline
- **GIVEN** the translation pipeline has no API key, and PlayerSeventeen posted a comment in Spanish an hour ago
- **WHEN** a reader browsing in English opens the chart's Comments tab
- **THEN** the comment shows as written with no badge
- **AND** no Read in menu is offered
