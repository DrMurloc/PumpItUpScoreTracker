---
prefix: LANG
claims:
  api: [GET Culture/Set, GET Culture/Clear]
---
# Languages - which of the nine languages a page is written in

## Purpose

Every page of PIU Scores is written in one of nine languages. A visitor who is not signed in reads the language
their browser asks for, and the site remembers it for them; they have no picker of their own. A signed-in player
reads the Language saved on their account, chosen on `/Account` or `/Setup`, on every device they sign in on, and
the PIU Scores bot answers their `/piu` commands in it too. This spec says how a page's language is decided, how the
pickers and the two culture endpoints change it, how numbers and missing translations read, and which game terms
each language keeps in English: each language's catalogue writes the game's own words - its judgments, PUMBILITY,
the mixes' names - the way that language's players read them, which for most of them is the English the game prints.
The browser's language list is read as the browser sends it; what a browser sends is not described here.

## Requirements

### Requirement: LANG-001 Nine languages, English the default
PIU Scores MUST offer exactly the nine languages below, each listed in the Language pickers by its own name, and
MUST fall back to English (`en-US`) wherever nothing else decides.

| Code | Name in the picker |
|---|---|
| `en-US` | English |
| `es-MX` | Español (México) |
| `es-ES` | Español (España) |
| `pt-BR` | Português |
| `ko-KR` | 한국어 |
| `ja-JP` | 日本語 |
| `fr-FR` | Français |
| `it-IT` | Italiano |
| `en-ZW` | Murloc |

#### Scenario: a browser asking only for German
- **GIVEN** a visitor who is not signed in, has never been to the site, and whose browser asks only for `de-DE`
- **WHEN** they open `/Welcome`
- **THEN** the page is in English

### Requirement: LANG-002 What decides a page's language, in order
A page's language MUST be the first answer in the order below; a step that gives no answer, or names no language
of LANG-001, MUST pass to the next.

| Order | What answers | Who it applies to |
|---|---|---|
| 1 | a `?culture=` preview on the address (see LANG-003) | anyone |
| 2 | the Language saved on the account (see LANG-004) | a player signed in to the site |
| 3 | the language remembered in the browser (see LANG-005) | anyone whose browser holds one |
| 4 | the browser's own languages (see LANG-006) | anyone |
| 5 | English | anyone |

#### Scenario: a saved Language outranks the browser
- **GIVEN** PlayerOne's saved Language is English and their browser asks for `es-ES`
- **WHEN** PlayerOne, signed in, opens the home page
- **THEN** the page is in English

#### Scenario: with nothing saved, the browser decides
- **GIVEN** PlayerTwo has no saved Language, their browser remembers none, and it asks for `es-ES`
- **WHEN** PlayerTwo, signed in, opens the home page
- **THEN** the page is in Español (España)

### Requirement: LANG-003 A `?culture=` preview lasts one request
A `?culture=` naming a language of LANG-001 MUST decide the language of the first response to that request alone,
outranking a saved Language, and MUST NOT be remembered: the next request without it MUST be decided as if the
preview had never happened.

#### Scenario: a shared preview link
- **GIVEN** PlayerThree's saved Language is English
- **WHEN** they open `/?culture=es-ES`, then open `/` with no `?culture=`
- **THEN** the first response is in Español (España)
- **AND** the second is in English

### Requirement: LANG-004 A signed-in player's saved Language follows them
For a request signed in to the site, the account's saved Language MUST decide the page's language over the
browser's remembered and own languages, on every device, from the next request after it is saved or removed. A
saved value MUST be read as the table says. A request that carries only an API key or token, with no site sign-in,
MUST NOT take its owner's saved Language. A failure to read the saved settings MUST NOT, of itself, fail the
request: the remembered and browser languages decide the language instead.

| Saved value | Read as |
|---|---|
| a code of LANG-001, in any letter case or with spaces around it | that language |
| a bare language or a region with no catalogue of its own (`es`, `pt-PT`) | as LANG-006 maps it (`es-ES`, `pt-BR`) |
| nothing saved, or a value that maps to no language | no answer: the remembered and browser languages decide |

#### Scenario: a code saved before the Spanish split
- **GIVEN** PlayerFour's saved Language reads `es`, and their browser asks for `en-US`
- **WHEN** PlayerFour, signed in, opens the home page
- **THEN** the page is in Español (España)

#### Scenario: a second device
- **GIVEN** PlayerFive chose 日本語 on `/Account` on their phone
- **WHEN** they sign in on a laptop whose browser asks for `fr-FR` and open the home page
- **THEN** the page is in 日本語

### Requirement: LANG-005 The browser remembers a visitor's language for 400 days
When a page other than `/Welcome`, `/Login`, a recap (see DECK-016), `/Privacy` and the error page is served to a
visitor who is not signed in, and not under a `?culture=` preview, the language it was written in MUST be remembered
in their browser (see ACCOUNT-014) whenever the browser remembers none or a different one, and those pages MUST NOT
write it; the remembered language MUST last 400 days from when it was last written, renewed by nothing, and while it
lasts it MUST outrank the browser's own languages (see LANG-002). A page served to a signed-in player MUST NOT write
it. Signing in and signing out (see SIGNIN-007, SIGNIN-011) MUST each forget it.

| Event | The remembered language |
|---|---|
| a page served to a visitor who is not signed in, with none remembered | written: the page's language |
| `/Welcome`, `/Login`, a recap, `/Privacy` or the error page served | untouched |
| a page served under a `?culture=` preview | untouched |
| a page served to a signed-in player | untouched |
| `GET Culture/Set` with a language (see LANG-008) | written: that language |
| `GET Culture/Clear` (see LANG-008), signing in, signing out | forgotten |

#### Scenario: the browser's languages change later
- **GIVEN** a visitor who is not signed in was first served `/Charts` in Português, and their browser now asks for `fr-FR`
- **WHEN** they open `/Charts` 30 days later
- **THEN** the page is in Português

#### Scenario: signing in starts from the browser
- **GIVEN** PlayerSix's browser remembers Italiano, PlayerSix has no saved Language, and the browser asks for `ko-KR`
- **WHEN** PlayerSix signs in and lands on the home page
- **THEN** the page is in 한국어

### Requirement: LANG-006 The browser's languages are mapped to the nine
When the browser's languages decide (step 4 of LANG-002), they MUST be read in two passes, each in the browser's
quality order: first the leading languages of the list are matched exactly against LANG-001, letter case ignored,
and only when none of them matches is the whole list read through the mapping below; Murloc MUST be reached only by
`en-ZW` exactly. A tag that maps to nothing, a wildcard, an empty or malformed list MUST pass to English, never to
an error page.

| The browser's tag | Reads as |
|---|---|
| a code of LANG-001, in any letter case | that language, its region kept (`es-MX` stays Español (México)) |
| `en`, or `en` with any other region (`en-GB`, `en-AU`) | English (`en-US`) |
| `es` with a region in Latin America, or the United States (`es-PE`, `es-419`, `es-US`) | Español (México) |
| `es`, or `es` with any other region (`es-GQ`) | Español (España) |
| `pt`, or `pt` with any other region (`pt-PT`) | Português |
| `ko`, `ja`, `fr` or `it`, bare or with any other region (`fr-CA`, `ja-Latn-JP`) | 한국어, 日本語, Français or Italiano |
| any other language (`de`, `zh-CN`), `*`, or a tag that is not a language | skipped |
| nothing placeable in the whole list | English |

#### Scenario: a region with no catalogue of its own
- **GIVEN** a visitor who is not signed in, with no remembered language, whose browser asks for `es-PE, es;q=0.9, en;q=0.8`
- **WHEN** they open `/Welcome`
- **THEN** the page is in Español (México)

#### Scenario: an exact language ranked lower still wins
- **GIVEN** a visitor who is not signed in, with no remembered language, whose browser asks for `fr, es-MX;q=0.5`
- **WHEN** they open `/Welcome`
- **THEN** the page is in Español (México)

#### Scenario: a malformed list
- **GIVEN** a visitor who is not signed in, with no remembered language, whose browser sends `!!!;q=notanumber`
- **WHEN** they open `/Welcome`
- **THEN** the page is in English
- **AND** no error page is shown

### Requirement: LANG-007 The Language picker on `/Account` and `/Setup`
The Language field on `/Account` and on `/Setup` MUST list `Automatic` first, then the nine languages of LANG-001, and
MUST show the saved Language as LANG-004 reads it, or `Automatic` when none is saved. Choosing a language MUST save it
and reload the page through `GET Culture/Set`, so the page comes back in it; choosing `Automatic` MUST remove the saved
Language and reload through `GET Culture/Clear`, so the browser's languages decide again. `/Account` MUST come back to
`/Account?open=language`, and `/Setup` to the same `/Setup` address it was on, its sign-in return address (see
SETUP-009) kept, and a page's language MUST NOT change without that reload. These two are the only Language pickers, and
both are for signed-in players: a visitor who is not signed in MUST NOT be offered one.

#### Scenario: choosing a language
- **GIVEN** PlayerSeven is on `/Account` with no saved Language
- **WHEN** they choose 한국어 in the Language field
- **THEN** their saved Language is `ko-KR`
- **AND** `/Account` reloads in 한국어

#### Scenario: back to Automatic
- **GIVEN** PlayerEight's saved Language is Français and their browser asks for `it-IT`
- **WHEN** they choose `Automatic` on `/Account`
- **THEN** they have no saved Language
- **AND** `/Account` reloads in Italiano

### Requirement: LANG-008 `GET Culture/Set` and `GET Culture/Clear`
Anyone MUST be able to open both endpoints, and each MUST redirect to its `redirectUrl` when that names a page of
this site and to `/` otherwise. `GET Culture/Set` MUST remember the language its `culture` names when that is a
code of LANG-001, in any letter case, and MUST remember nothing otherwise; `GET Culture/Clear` MUST forget the
remembered language. Both MUST leave a saved Language unchanged.

| Request | Remembered language | Redirects to |
|---|---|---|
| `GET Culture/Set?culture=es-ES&redirectUrl=/Account` | Español (España) | `/Account` |
| `GET Culture/Set?culture=zz-ZZ&redirectUrl=/Account` | unchanged | `/Account` |
| `GET Culture/Set` with `redirectUrl` missing, empty, or naming another site | as `culture` says | `/` |
| `GET Culture/Clear?redirectUrl=/` | forgotten | `/` |

#### Scenario: a link to another site
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `GET Culture/Set?culture=ja-JP&redirectUrl=https://example.com/`
- **THEN** their browser remembers 日本語
- **AND** they land on `/`

### Requirement: LANG-009 A page names its language
Every page but `/Privacy`, the error page and the storybook MUST declare its language as the two-letter code of the
language it is written in: `en` for English and for Murloc, and `es`, `pt`, `ko`, `ja`, `fr` or `it` for the others.
The error page and the storybook (see STORY-009) MUST declare `en` whatever the language, and `/Privacy` MUST declare
none. A recap (see DECK-016) MUST declare the whole code of its language, such as `en-US`, or `en-ZW` for Murloc,
because its styles go by it.

#### Scenario: a Korean page
- **GIVEN** PlayerNine's saved Language is 한국어
- **WHEN** they open the home page
- **THEN** the page declares its language as `ko`

### Requirement: LANG-010 Numbers and dates follow the page's language
Numbers and dates on a page MUST be written in the format of the language the page is written in, except a date 30
days old or more on a comment row or the step chart's comment panel, which is written yyyy-MM-dd in every language
(see COMMENT-012, STEPCMT-009).

#### Scenario: a score in Spanish
- **GIVEN** PlayerTen's saved Language is Español (España)
- **WHEN** a page shows their score of 912,345 with digit grouping
- **THEN** it reads 912.345

### Requirement: LANG-011 A text with no translation shows in English
Every text a page or a bot reply draws from the language catalogues MUST show its English wording in a language
that has no entry for it, and every text written outside the catalogues MUST show as written, whatever the language.

#### Scenario: a toast written outside the catalogues
- **GIVEN** PlayerEleven's saved Language is Italiano
- **WHEN** they copy their user ID on `/Account`
- **THEN** the message reads "Copied to Clipboard!"

### Requirement: LANG-012 The bot answers in the saved Language
A saved Language that is a code of LANG-001 MUST be the language the PIU Scores bot answers its player's `/piu`
commands in, when their Discord account is linked to PIU Scores; otherwise the bot's own rules decide (see BOT-007).

#### Scenario: a reply to a linked player
- **GIVEN** PlayerTwelve's saved Language is Português and their Discord is set to English
- **WHEN** PlayerTwelve runs a `/piu` command
- **THEN** the bot's reply is in Português

### Requirement: LANG-013 The game terms each language keeps in English
Where a page draws the game terms below from the language catalogues, they MUST read as the table says in each
language. The 404 page's MISS is written outside the catalogues and stays in English in every language (see
PAGE-009).

| Term (English) | es-MX, es-ES, pt-BR, fr-FR, it-IT | ko-KR, ja-JP | Murloc |
|---|---|---|---|
| PUMBILITY, PIUGAME, BPM, NPS, LAMP, PF, CO-OP with its player count | English | English | English |
| Phoenix 1, NX | English | English | English |
| Fiesta, Prime, Exceed / Zero, Premiere / Prex | English | English | Murloc words |
| March of Murlocs, Limbo, World | English | English | Murloc words |
| Perfect, Great, Bad, Miss, each on its own | English | English, in capitals (PERFECT, GREAT, BAD, MISS) | Murloc words |
| Good, on its own | translated (es-MX and es-ES Bueno, pt-BR Bom, fr-FR Bon, it-IT Buono) | translated (좋음, 良い) | Murloc words |
| Perfects, Greats, Goods, Bads, Misses (the judgment counts) | English | ko-KR in Hangul (퍼펙트, 그레이트, 굿, 배드, 미스); ja-JP English with 数 (Perfect数) | Murloc words |
| Perfect Game | English | ko-KR 퍼펙트 게임; ja-JP English | Murloc words |
| Rough (the plate) | English | English | Murloc words |
| Hardmode | English | ko-KR 하드모드; ja-JP ハードモード | Murloc words |

#### Scenario: the judgment headers in French
- **GIVEN** PlayerThirteen's saved Language is Français
- **WHEN** they open the Phoenix Score Calculator's grade spreads (see PSCALC-016)
- **THEN** the judgment headers read Perfect, Great, Bon, Bad and Miss
