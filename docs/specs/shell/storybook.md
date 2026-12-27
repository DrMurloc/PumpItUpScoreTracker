---
prefix: STORY
claims:
  routes: [/Components, "/Components/{Name}"]
---
# The storybook - every component of the site, live, with its code

## Purpose

The storybook at `/Components` shows the components PIU Scores is drawn with: what each looks like, how it behaves, how
a page writes it and what can be set on it. It is for people who build the site, or a tool beside it, and anyone can
look. What holds for a component wherever it stands is in specs of its own (see LIB-001).

## Requirements

### Requirement: STORY-001 Anyone can open the storybook, and About leads to it
`/Components` MUST open for everyone, signed in or not, and `/About` MUST link to it beside the site's source code (see
WELCOME-014).

#### Scenario: a visitor finds it
- **GIVEN** a visitor who is not signed in is on `/About`
- **WHEN** they press Components
- **THEN** the storybook opens

### Requirement: STORY-002 Every component has a page at its own name
Every component, foundation and pattern MUST have a page at `/Components/{Name}`, where the name is the one the code
uses, in capital or small letters. A component that shares its page with another MUST be found at its own name too, and
a name nothing has MUST answer as not found (see PAGE-012).

#### Scenario: a name in small letters
- **GIVEN** the code has a component called `ChartCard`
- **WHEN** someone opens `/Components/chartcard`
- **THEN** its page shows

#### Scenario: a name nothing has
- **GIVEN** no component is called `BigRedButton`
- **WHEN** someone opens `/Components/BigRedButton`
- **THEN** the answer is not found
- **AND** the site's own 404 page shows, under the app bar

### Requirement: STORY-003 A page is whole in its first response
The first response MUST carry a page's words, its examples, their code and their settings. An example that needs the
live connection MUST show how it loads until the connection is up, and MUST NOT hold back anything else on the page.

#### Scenario: a reader that runs no script
- **GIVEN** a reader that runs no script requests `/Components/Button`
- **WHEN** the first response arrives
- **THEN** the buttons, the code under them and the list of settings are in the HTML

### Requirement: STORY-004 The storybook has a frame of its own
The storybook MUST carry neither the app bar nor the bottom nav (see NAV-001). Its own frame MUST hold what the table
says, and at 960 pixels wide and under its menu MUST wait behind a button.

| Where | What |
|---|---|
| The bar at the top | its name, and the search (see STORY-005) |
| The menu | every page, in groups, with the open one marked, and at the end a link back to the site |
| Beside the page, where there is room | the page's sections |
| Under the page | the page before it and the page after it |

#### Scenario: a phone
- **GIVEN** a browser 390 pixels wide
- **WHEN** someone opens `/Components/Button`
- **THEN** there is no bottom nav, and the menu is behind a button in the bar
- **AND** the menu ends with a link to the site's front page

### Requirement: STORY-005 Search finds a page by any of its names
The search MUST find a page by its title, by the name the code uses and by other words for the same thing, with a title
that starts with what was typed first. The `/` key MUST open it, unless a text box has the focus.

#### Scenario: another word for it
- **GIVEN** the page Toast also answers to "snackbar"
- **WHEN** someone presses `/` and types "snack"
- **THEN** Toast is in the list
- **AND** Enter opens it

### Requirement: STORY-006 The code under an example is the code that draws it
The code an example shows MUST be the text of the file that draws it, and Copy MUST copy all of it.

#### Scenario: copy a dialog
- **GIVEN** the code of the first example on `/Components/Button` is open
- **WHEN** someone presses Copy
- **THEN** the clipboard holds that example's file, from its first line to its last

### Requirement: STORY-007 A component's settings are read from the component
A component's page MUST list every setting it has, with its name, its type, what it is when nobody sets it, and what it
does, all read from the component itself. The seven words every field takes, such as its label and what's wrong with it,
MUST be listed on Field's page alone, and the other fields name them. A component MUST NOT have more than twelve
settings of its own.

#### Scenario: a setting is added
- **GIVEN** `Button` gets a new setting, with the words for it
- **WHEN** someone opens its page after the release
- **THEN** the new setting is in the list, and nobody wrote it there

### Requirement: STORY-008 Everything in it is made up, except the songs
The players, scores, communities and tools in the storybook MUST be invented, while its songs, their artists and levels
are real. It MUST NOT read or show anyone's data, whoever is looking.

#### Scenario: a signed-in player looks
- **GIVEN** PlayerOne is signed in and has 1,204 scores
- **WHEN** they open `/Components/ChartCard`
- **THEN** the cards show the same invented scores a visitor sees

### Requirement: STORY-009 Its own text is English, and the components speak the reader's language
The storybook's own text MUST be in English for every reader, and its pages MUST declare `en` (see LANG-009). The words
a component brings itself MUST be in the reader's language, and the example they stand in MUST declare that language.

#### Scenario: a Korean reader
- **GIVEN** PlayerNine's saved Language is 한국어
- **WHEN** they open `/Components/Loading`
- **THEN** the page's text is in English and the page declares `en`
- **AND** the words the component says by itself are in Korean, in an example that declares `ko`

### Requirement: STORY-010 Another mix recolors the storybook and nothing else
The bar MUST offer Phoenix 2, RISE, RISE Arcade, Phoenix and XX. Picking one MUST recolor the page at once and MUST be
remembered on the device, and MUST NOT change the mix the reader has in view on the rest of the site.

#### Scenario: a look at RISE
- **GIVEN** PlayerTwo has Phoenix 2 in view
- **WHEN** they pick RISE in the storybook's bar and then go back to the site
- **THEN** the storybook wore RISE's colors
- **AND** the site is still on Phoenix 2

### Requirement: STORY-011 An example can be seen as wide as a phone
The bar MUST offer three widths for the examples: all the room there is, a tablet's 768 pixels and a phone's 390. A
component that changes with its width MUST change with the one that is picked.

#### Scenario: a board on a phone
- **GIVEN** a window 1280 pixels wide on `/Components/Panel`
- **WHEN** someone picks the phone's width
- **THEN** every example is at most 390 pixels wide
- **AND** the page around them stays as it was

### Requirement: STORY-012 The hard cases can be put on every example
The bar MUST offer the cases in the table, and each one picked MUST show on every example of every page until it is
turned off.

| Case | What it does |
|---|---|
| Long words | every word gets about as long as in Spanish or French; names, songs and numbers stay |
| Text at double size | the text of the page is twice as big |
| No color | the examples are in grey |
| No jackets | the songs' pictures are missing |
| No connection | what needs the server goes quiet, as when the line drops |
| Less motion | nothing moves that doesn't have to |

#### Scenario: long words
- **GIVEN** Long words is on
- **WHEN** someone opens `/Components/Panel`, and then `/Components/Text`
- **THEN** the words in the examples of both pages are longer
- **AND** the bar says that one case is on

### Requirement: STORY-013 A playground shows a component as its settings are turned
Where a page has a playground, turning a setting MUST redraw the component, and the code under it MUST say how a page
writes what is shown, without the settings that are as nobody sets them.

#### Scenario: a disabled button
- **GIVEN** the playground on `/Components/Button` shows a Secondary button, the kind it is when nobody sets one
- **WHEN** someone turns Disabled on
- **THEN** the button is off
- **AND** the code names Disabled and not the kind
