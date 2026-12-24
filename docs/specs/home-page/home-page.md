---
prefix: HOME
claims:
  routes: [/, /Home]
---
# Home page - your own pages of widgets

## Purpose

The home page is a signed-in player's own board: up to eight pages, each a grid of up to ten widgets the player picks,
sizes and arranges. A first visit offers a ready-made page of eight widgets to start from, and edit mode adds, moves,
resizes, renames, sets up and removes widgets, names each page, gives it a mix and marks one page as the one that
opens first. A page can be exported as a JSON document, rebuilt from one by import, and the Widget schema document
lists every widget type and its settings so a player can write such a document by hand or with an AI. Pages are
private: only their owner sees or changes them. This spec owns the page and the frame every widget wears; what each
widget shows, and what its own settings do, is stated by that widget's spec: Suggested Charts (see SUGGEST-001),
By-Level Breakdown (see BYLEVEL-001), the progress widgets (see PROGWID-001), the compete widgets (see COMPWID-001),
and Quick Record and Import Scores (see QUICKREC-001). A visitor who is not signed in is sent to
the Welcome page (see WELCOME-001), a chart chosen in a widget opens the chart details dialog (see DETAILS-001), and
the account purge deletes every page and widget an account has (see PURGE-004); a merge moves none of them to the
account kept (see MERGE-010).

## Requirements

### Requirement: HOME-001 The home page is for signed-in players
`/` and `/Home` MUST show a signed-in player their own home page, and a visitor who is not signed in and opens
`/Home` MUST be sent to `/Login` with no return address, so they land on the home page once signed in (see
SIGNIN-008); one who opens `/` is sent to `/Welcome` before any page is drawn, as WELCOME-001 says.

| Address | A visitor who is not signed in | A signed-in player |
|---|---|---|
| `/` | sent to `/Welcome` (see WELCOME-001) | their home page |
| `/Home` | sent to `/Login`, then the home page once signed in | their home page |

#### Scenario: a visitor opens /Home
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Home`
- **THEN** they land on `/Login`

### Requirement: HOME-002 A first visit offers the starting page
A signed-in player with no pages MUST see the heading "Home", the line "Build your home page from widgets you choose."
and a `Create` button, which MUST read "Creating Your Home Page" while it works and MUST then make one page named
"Home" in the page's language, the player's default page, holding the starting widgets (see HOME-003). Deleting
every page MUST bring this back.

#### Scenario: the first Create
- **GIVEN** PlayerOne is signed in, has no pages, and the page is written in Spanish
- **WHEN** they press `Create`
- **THEN** they have one page, named with the Spanish word for "Home"
- **AND** it is their default page

### Requirement: HOME-003 The starting widgets
The starting page MUST hold the widgets in the table, in its order, each following the page's mix and the page
following the mix in view, and MUST leave out every one whose type cannot render the mix in view when `Create` is
pressed (see HOME-009).

| Order | Widget | Size | Its settings |
|---|---|---|---|
| 1 | Account Stats | 1x2 | its defaults |
| 2 | Suggested Charts | 1x2 | the Pumbility Push goal |
| 3 | Import Scores | 1x1 | its defaults |
| 4 | Daily Step | 1x2 | its defaults |
| 5 | Highlights feed | 1x3 | its defaults |
| 6 | By-Level Breakdown | 2x2 | clears, as a breakdown, singles and doubles together, levels 1 to 29 |
| 7 | Weekly Charts | 1x2 | its defaults |
| 8 | Suggested Charts | 4x1 | the Title Hunt goal |

#### Scenario: a first page on Rise
- **GIVEN** PlayerTwo is signed in with no pages and Rise is the mix in view
- **WHEN** they press `Create`
- **THEN** the page holds all eight widgets, in the table's order

#### Scenario: a first page on XX
- **GIVEN** PlayerThree is signed in with no pages and XX is the mix in view
- **WHEN** they press `Create`
- **THEN** the page holds Import Scores and By-Level Breakdown

### Requirement: HOME-004 Pages and the one that opens first
A player MUST hold at most 8 pages, shown as a row of page names in their order, and choosing a name MUST show that
page. The home page MUST open on the player's default page, whichever page was shown before. In edit mode a
"+ New Page" button MUST follow the names while the player holds fewer than 8 pages, and MUST add a page named "New
Page" in the page's language, with no widgets and following the mix in view, at the end of the row and show it. A
page with no widgets MUST say "Add widgets to this page in edit mode.", with an `Add Widgets` button in edit mode.
Pages MUST NOT be reordered.

#### Scenario: the default page opens first
- **GIVEN** PlayerOne's pages are "Home" and "Session Day", "Session Day" is their default, and they last looked at "Home"
- **WHEN** they open `/` again
- **THEN** "Session Day" is shown

#### Scenario: no ninth page
- **GIVEN** PlayerOne holds 8 pages
- **WHEN** they enter edit mode
- **THEN** no "+ New Page" button shows

### Requirement: HOME-005 A page's Settings
In edit mode `Settings` MUST open the shown page's settings, as the table says; `Save` MUST apply the name, mix and
default choice together and `Cancel` MUST change nothing. `Delete` MUST delete the page and its widgets at once,
without asking, the remaining pages closing up in order; when the default page is deleted, the first remaining page
MUST become the default, and the default page MUST then be shown.

| Field | What it takes | On `Save` |
|---|---|---|
| `Name` | up to 64 characters | the page takes the name, spaces trimmed from its ends; left blank, the page keeps its name |
| `Mix` | "Follow current mix", or one mix, each mix listed by the name the Widget schema writes (`Phoenix2`) | the mix the page shows (see HOME-006) |
| `Default` | ticked or not | ticked, this page becomes the player's one default page; unticking the default page changes nothing |

#### Scenario: deleting the default page
- **GIVEN** PlayerOne's pages are "Home", "Doubles" and "Co-op" in that order, and "Home" is their default
- **WHEN** they press `Delete` in the settings of "Home"
- **THEN** their pages are "Doubles" and "Co-op"
- **AND** "Doubles" is their default and is shown

### Requirement: HOME-006 The mix a page shows
A page MUST show the mix its settings name, or the mix in view when it follows the current mix (see CURMIX-005), for
every widget on it, for the widgets the Add Widgets panel offers and for each widget's settings; a widget whose own
settings name a mix MUST show that mix instead, as its own spec says, and the page's mix MUST still decide whether the
widget can render (see HOME-012). The chart details dialog a widget opens MUST show the chart on the chart's own mix,
which is the widget's pinned mix when it has one (see DETAILS-002).

#### Scenario: a page pinned to Phoenix 2
- **GIVEN** PlayerOne's "Doubles" page names Phoenix 2 as its mix and holds a Weekly Charts widget naming no mix of its own, and Phoenix is the mix in view
- **WHEN** they open the page
- **THEN** its Weekly Charts widget shows the Phoenix 2 board

### Requirement: HOME-007 Edit mode
The `Edit` button MUST put the home page in edit mode and `Done` MUST leave it; every page load MUST open outside
edit mode. Edit mode MUST show the controls in the table, and only there; outside it a widget's chart MUST open the
chart details dialog with the To Do bookmark kept in step (see DETAILS-006), and in edit mode choosing a chart MUST
open nothing. What a widget adds to its own title bar - a chart it holds, a mix pill, a warning mark, its own buttons -
MUST show only outside edit mode; a refresh button a widget type carries, such as Suggested Charts' shuffle on every goal
but To Do (see SUGGEST-024), MUST show in both. The `Not a good suggestion?` button, through which a player tells Suggested Charts a chart does not suit them,
shows on a suggested chart only in edit mode (see SUGGEST-021).

| Where | Controls in edit mode |
|---|---|
| beside the page names | "+ New Page" (see HOME-004) |
| the page's toolbar | a menu holding `Export page`, `Import page` and `Widget schema` (see HOME-016 to HOME-018), then `Settings` (see HOME-005), `Add Widgets` (see HOME-008) and `Done` |
| each widget's title bar | the drag handle (see HOME-011), `Move earlier`, `Move later`, `Size`, `Configure`, `Rename` and `Remove` (see HOME-010) |

#### Scenario: a chart in edit mode
- **GIVEN** PlayerOne's page is in edit mode and holds a Daily Step widget
- **WHEN** they choose the Daily Step's chart
- **THEN** no chart details dialog opens

### Requirement: HOME-008 Adding a widget
`Add Widgets` MUST open a panel listing, under the headings "Progress", "Compete", "Play" and "Utility" in that order -
each only when it has a card - one card for each widget type that can render the page's mix (see HOME-009), or one card
for each of its presets when it has them, each with its name and description. Every heading, name and description MUST
be in the page's language. Choosing a card MUST add that widget at the end of the page at its type's default size, with
no title of its own and the card's settings. A page MUST hold at most 10 widgets; on a full page the panel MUST say
"This page is full." and choosing a card MUST add nothing.

#### Scenario: a Suggested Charts preset
- **GIVEN** PlayerOne's page holds 9 widgets and follows Phoenix 2
- **WHEN** they choose "Suggested · Fill Gaps" in the Add Widgets panel
- **THEN** a Suggested Charts widget set to the Fill Gaps goal is added last, at 1x2
- **AND** the panel says "This page is full."

### Requirement: HOME-009 The widget types
The home page MUST offer exactly the widget types in the table, each in the sizes, on the mixes and under the Add
Widgets cards listed. A size is written columns by rows, `2x1` being two columns wide and one row tall, and the first
size listed for a type is its default.

| Type | Name | Heading | Sizes | Mixes | Add Widgets cards |
|---|---|---|---|---|---|
| `competitive-level` | Competitive Level | Progress | 2x2, 3x2, 3x3 | Phoenix, Phoenix 2, Rise, Rise Arcade | Competitive Level |
| `pumbility` | Account Stats | Progress | 1x2, 1x1, 1x3 | every mix with PUMBILITY: Phoenix, Phoenix 2, Rise, Rise Arcade | Account Stats |
| `folder-levels` | Folder Levels | Progress | 2x2, 1x1, 2x1, 2x3 | Phoenix, Phoenix 2, Rise, Rise Arcade | Folder Levels |
| `by-level-breakdown` | By-Level Breakdown | Progress | 2x2, 3x2, 4x2 | every mix | Score Distribution, Singles vs Doubles, Grade Distribution, Plate Distribution, Clear Progress, Clear Progress by Grade, Co-Op Completion |
| `weekly-challenge` | Weekly Charts | Compete | 1x1, 2x1, 1x2 | Phoenix, Phoenix 2, Rise, Rise Arcade | Weekly Charts |
| `community-highlights` | Highlights feed | Compete | 2x2, 1x2, 2x1, 3x1, 4x1, 1x3 | Phoenix, Phoenix 2, Rise, Rise Arcade | Highlights feed, Rivals feed |
| `daily-step` | Daily Step | Compete | 1x1, 1x2, 1x3 | Phoenix, Phoenix 2, Rise, Rise Arcade | Daily Step |
| `suggested-charts` | Suggested Charts | Play | 1x2, 1x3, 2x1, 3x1, 4x1, 2x2 | Phoenix, Phoenix 2, Rise, Rise Arcade | Suggested · Title Hunt, Suggested · Score Push, Suggested · Fill Gaps, Suggested · Pumbility Push, Suggested · Hot Streak, To Do |
| `quick-record` | Quick Record | Play | 1x1 | every mix | Quick Record |
| `import-scores` | Import Scores | Utility | 1x1 | every mix | Import Scores |

#### Scenario: the panel on Prime 2
- **GIVEN** PlayerFour's page follows the mix in view, which is Prime 2
- **WHEN** they open the Add Widgets panel
- **THEN** it offers the By-Level Breakdown's seven cards, Quick Record and Import Scores, and nothing else

#### Scenario: Compete on Rise Arcade
- **GIVEN** PlayerFour's page follows the mix in view, which is Rise Arcade
- **WHEN** they open the Add Widgets panel
- **THEN** its Compete heading holds Weekly Charts, Daily Step, Highlights feed and Rivals feed

### Requirement: HOME-010 A widget's edit controls
In edit mode each widget's controls MUST act as the table says, each change saved at once (see HOME-015).

| Control | What it does |
|---|---|
| `Move earlier`, `Move later` | trades places with the widget before or after it; off on the first and the last widget |
| `Size` | a menu of the type's sizes; shown only for a type with more than one |
| `Configure` | opens the widget's own settings (see its spec); `Save` keeps them |
| `Rename` | `Name`, up to 64 characters, trimmed; left blank, the widget goes back to its type's name (see HOME-013) |
| `Remove` | removes the widget at once, without asking; the widgets after it close up |

#### Scenario: moving a widget later
- **GIVEN** PlayerOne's page holds Account Stats, Weekly Charts and Daily Step, in that order, in edit mode
- **WHEN** they press `Move later` on Account Stats
- **THEN** the page reads Weekly Charts, Account Stats, Daily Step

### Requirement: HOME-011 Dragging a widget
In edit mode on a screen 960 pixels wide or wider, a widget MUST be draggable by its handle with a mouse or pen, and
not by touch. Dropped on another widget of the same page, the two MUST trade places with every other widget left
where it was; dropped on the page's empty space, it MUST move to the end. The new order MUST be saved at once.

#### Scenario: a swap
- **GIVEN** PlayerOne's page holds Account Stats, Weekly Charts, Daily Step and Import Scores, in that order, in edit mode
- **WHEN** they drag Account Stats onto Daily Step
- **THEN** the page reads Daily Step, Weekly Charts, Account Stats, Import Scores, and is saved in that order

### Requirement: HOME-012 The grid
A page MUST lay its widgets out in order, row by row, on a grid whose column count follows the screen's width as the
table says, a widget spanning its size's columns and rows; a widget wider than the grid MUST span the whole row, and a
gap a wide widget leaves MUST NOT be filled by a later one. A widget MUST keep its place when the page's mix is one its
type cannot render, saying "Not available on {mix}." in place of its content.

| Screen width | Columns | Row height |
|---|---|---|
| 1280 pixels or more | 4 | fixed, 168 pixels a size row |
| 960 to 1279 pixels | 3 | fixed |
| 600 to 959 pixels | 2 | fixed |
| under 600 pixels | 1 | at least one size row, growing with the content; a two-row widget takes one row, a three-row widget still three |

#### Scenario: a widget on a mix it cannot render
- **GIVEN** PlayerFour's page follows the mix in view and holds an Account Stats widget
- **WHEN** they open it with Prime 2 as the mix in view
- **THEN** the widget keeps its place and says "Not available on Prime 2."

### Requirement: HOME-013 A widget's title
A widget's title bar MUST show the title the player gave it, else the name its type gives it, in the page's language
where that name has a translation (see LANG-011): three types name themselves after their settings - Suggested Charts
(see SUGGEST-001), the highlights feed (see COMPWID-001) and By-Level Breakdown (see BYLEVEL-003) - and every other type
by its name in HOME-009's table.

#### Scenario: a renamed widget
- **GIVEN** PlayerOne renamed their Weekly Charts widget "My board"
- **WHEN** they open the page
- **THEN** the widget's title reads "My board"

### Requirement: HOME-014 One widget failing never takes the page down
A widget that fails while loading MUST say "Something went wrong loading this widget." in its place, the rest of the
page working on; a widget of a type PIU Scores does not have MUST keep its place, titled with its type, and say "This
widget is no longer available."

#### Scenario: one widget fails
- **GIVEN** PlayerOne's page holds Weekly Charts and Daily Step, and the Daily Step's data cannot be read
- **WHEN** they open the page
- **THEN** the Daily Step widget says "Something went wrong loading this widget."
- **AND** the Weekly Charts widget shows its board

### Requirement: HOME-015 Every change is saved at once, for the player alone
Every change to a page or a widget MUST be saved the moment it is made, with no undo and no separate save of the
page. A player's pages MUST be seen and changed by that player alone, and a change aimed at a page or widget the
player does not hold MUST change nothing. PIU Scores MUST itself refuse a change past the limits of 8 pages, 10
widgets a page, 64 characters a page name or widget title and 2,000 characters of widget settings, whatever the page
sends, the page then showing the error bar (see PAGE-008).

#### Scenario: a resize sticks
- **GIVEN** PlayerOne's Weekly Charts widget is 1x1
- **WHEN** they pick 2x1 from its `Size` menu and reload the page
- **THEN** the widget is 2x1

### Requirement: HOME-016 Export page
`Export page` MUST show the shown page as a JSON document, read-only, with a `Close` button, written as the table says,
its widgets in the page's order.

| Field | Holds |
|---|---|
| `version` | `1` |
| `page.name` | the page's name |
| `page.defaultMix` | the page's mix by name, as the Widget schema lists it (`Phoenix2`); left out when the page follows the current mix |
| `page.widgets[].type` | the widget's type (see HOME-009) |
| `page.widgets[].title` | the title the player gave it; left out when none |
| `page.widgets[].size` | its size, as `2x1` |
| `page.widgets[].config` | its settings; left out when it has none or they cannot be read |

#### Scenario: a page that follows the mix in view
- **GIVEN** PlayerOne's "Home" page follows the current mix and holds one untitled Weekly Charts widget at 1x1
- **WHEN** they press `Export page`
- **THEN** the document's page holds the name "Home" and one widget, `weekly-challenge` at `1x1`
- **AND** it carries no `defaultMix`, `title` or `config`

### Requirement: HOME-017 Import page
`Import page` MUST take a pasted document of the shape HOME-016 writes and check it as the table says when `Import` is
pressed, listing every problem found - one at most for each widget - in English in every language. A document with any problem MUST NOT be imported.
A document with none MUST show "This import will replace this page's widgets." with its widget count, and a second
`Import` MUST then replace every widget on the shown page with the document's, in its order, in one step; rename the
page to the document's name, trimmed, when it is 1 to 64 characters, keeping the page's name otherwise; and set the
page's mix to the document's `defaultMix`, a document without one making the page follow the current mix. Field
names and mix names MUST be read with letter case ignored; a widget's settings MUST NOT be checked beyond their
length, a widget taking its default for a field its settings leave out and every default when its settings cannot be
read; and a widget whose type cannot render the page's mix MUST be imported all the same. Once a document has passed,
the second `Import` MUST import that document, whatever has been typed in the box since.

| The document | The problem listed |
|---|---|
| not JSON, or a value of the wrong kind, such as a mix name no mix has | "Invalid JSON: " and the reader's account of where it failed |
| `null` | "The document is empty." |
| a `version` other than 1, a missing one reading as 0 | "Unsupported version {version} — this build speaks version 1." |
| no `page` | "Missing 'page' object." |
| more than 10 widgets | "A page holds at most 10 widgets — this document has {count}." |
| a `type` no widget type has, letter case counting | "widgets[{index}]: unknown type '{type}'. Valid types: " and every type |
| a `size` its type does not offer, written lower-case `x` | "widgets[{index}]: size '{size}' isn't supported by '{type}' — supported: " and its sizes |
| a `title` over 64 characters | "widgets[{index}]: titles cap at 64 characters." |
| a `config` over 2000 characters of JSON | "widgets[{index}]: config caps at 2000 characters of JSON." |
| no `widgets` | no problem: the import empties the page |

#### Scenario: an unsupported size
- **GIVEN** PlayerOne pastes a document whose only widget is `quick-record` at `2x1`
- **WHEN** they press `Import`
- **THEN** the dialog lists "widgets[0]: size '2x1' isn't supported by 'quick-record' — supported: 1x1."
- **AND** the page's widgets are unchanged

### Requirement: HOME-018 The Widget schema
`Widget schema` MUST show a read-only JSON document, with a `Close` button, naming version `1`, the limits of 10
widgets a page and 8 pages a player, the name of every mix, and for every widget type of HOME-009 its type, its name
and description in English, its heading, its sizes, its default size, the mixes it renders and the fields of its
settings, each with its kind and, for a choice, every value it takes.

#### Scenario: writing a page by hand
- **GIVEN** PlayerOne opens `Widget schema`
- **WHEN** they read the `quick-record` entry
- **THEN** it lists `1x1` as its only size and every mix as its mixes

### Requirement: HOME-019 Widgets refresh after an import or new stats
A widget MUST reload on its own when the player's own official import finishes saving its scores, or when the player's
stats are recalculated, as the table says by type; events arriving close together MUST cause one reload about two
seconds after the last, and a reload due while the page is in edit mode MUST wait until `Done`. Every type but Quick
Record and Import Scores MUST show a spinner on its first load, and on every later load - such a reload, a refresh
button, or a change to its settings or to the page's mix - MUST keep its last content on screen, dimmed, until the
new content replaces it.

| Reloads when | Types |
|---|---|
| an official import finishes saving | Weekly Charts, Daily Step, Folder Levels, Suggested Charts, By-Level Breakdown |
| the player's stats are recalculated | Competitive Level, Account Stats, Suggested Charts |
| neither | Highlights feed, Quick Record, Import Scores |

#### Scenario: an import while the page is open
- **GIVEN** PlayerOne's page shows Weekly Charts and Quick Record, outside edit mode
- **WHEN** their official import finishes saving
- **THEN** the Weekly Charts widget reloads about two seconds later
- **AND** the Quick Record widget does not
