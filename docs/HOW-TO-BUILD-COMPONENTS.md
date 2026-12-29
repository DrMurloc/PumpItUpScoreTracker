# How to build a component

The component library is `ScoreTracker.Components`. Its storybook, `ScoreTracker.Storybook`, shows every part at
`/Components`. A part reads no data, sets no render mode, and its styles reach nothing outside the library.

- **What a part has to do** is in its spec: [components.md](specs/shell/components.md),
  [game-components.md](specs/shell/game-components.md) and [storybook.md](specs/shell/storybook.md).
- **What it looks like** comes from a mock, which isn't in this repo. The tools in `tools/ComponentLibrary` bring its
  styles over and hold your page beside it ([README](../tools/ComponentLibrary/README.md)).
- **Copy `Button`:** it has every kind of thing in it. `Panel` shows what a playground can do.

## Which file goes where

In `ScoreTracker/`:

| What | File |
|---|---|
| A component | `ScoreTracker.Components/<Group>/<Name>.razor`, first line `@namespace ScoreTracker.Components` |
| An enum several share (`Kind`, `Tone`, `Size`, `Arrow`) | `ScoreTracker.Components/Vocabulary/`. The first value is the default |
| The look of a group | `ScoreTracker.Components/wwwroot/<group>.css`, then its name in `LibraryFiles.Styles` |
| The library's script | `wwwroot/piu.js`, or `<group>.js` and its name in `LibraryFiles.Scripts` |
| A script too big for every page | `wwwroot/<name>.js` and a name of its own in `LibraryFiles`, as `MapScript`. The part carries its address in `data-script`, and the group's script loads it when the part arrives |
| A color | `Palettes.LibraryColors`, or the mix's own palette. Never in a stylesheet or a component |
| An event the script sends the server | `ScoreTracker.Components/Events/`, see "How it tells the server" |
| A page | `ScoreTracker.Storybook/Pages/<Group>/<Name>Page.razor` |
| Its line in the menu, its lede and its search words | `ScoreTracker.Storybook/Stories.cs` |
| An example | `ScoreTracker.Storybook/Examples/<Name>/<Example>.razor` |
| Code that's only read | `Examples/<Name>/<Snippet>.txt`, shown with `<Snippet Of="Name/Snippet" />` |
| The component's tests | `ScoreTracker.Tests.Components/Library/<Name>Tests.cs` |
| What waits for a part that isn't there yet | the list in `ScoreTracker.Tests.Components/Storybook/WaitingListTests.cs` |
| What only a browser can show | `ScoreTracker.Tests.E2E/Storybook/LibraryTests.cs`, without Docker |
| What only shows when somebody opens, types, pulls or goes back | `ScoreTracker.Tests.E2E/Storybook/Lab/`, see "The lab" |

## The steps

1. **The component.** Each setting is a `[Parameter]` with `[Says("…")]`, code in backticks. `[EditorRequired]` makes it
   "required". Content and events get `[Says]` too and don't count toward the twelve settings a component may have. On
   the class, `[Says]` is the note, `[AnswersKey]` a row under Keyboard, `[ReadsVariable]` one under CSS variables.
   Anything else a page hands over goes on the element: `@attributes="More"`, first, so it can't overwrite what the
   component sets.
2. **Its look.** `bring.js <group>.css` brings the mock's stylesheet without its comments, and says which colors in it
   still need a token.
3. **Its script,** by hand, only what the component needs. Words come from the site, not from the script.
4. **Its words** go through `L[...]`, and land in all nine language files with the component
   ([LOCALIZATION.md](LOCALIZATION.md)). Only an epic that's still behind its toggle may wait: it lists its own folders
   and files in `WaitingForLanguages`. **A word the site has with another meaning gets an entry of its own,** with a name
   in front. `L["Clear"]` empties a box and `L["Table: Clear"]` lets go of a number, and most languages need two words
   for that. Its English is "Clear" all the same, and that's what your tests expect.
5. **The examples.** Their text is plain English, no `L`. A link goes to `#`. Players and scores are made up
   (STORY-008): take them from the `Sample…` classes.
6. **The page.** Sections are `<Section Title>`, with `<Example Of="typeof(Examples.Button.Sizes)" Row="true" />`
   inside. The looks are `Center`, `Row`, `Grid`, `Flush`, `Plain`, `Narrow`, `Phone`, `Tall` and `NoCode`. States are
   `<States>` and `<State Label>`, with `data-force="hover"`, `active` or `focus` to hold one still. Pairs are `<Duo>`,
   `<Do>` and `<Dont>`. Styles only this page needs go in a `<style>` at its top, with names that begin with `pg-`. The
   small picture for the Overview is `Picture`, at the end of the page.
7. **Live** only if it needs the server: `Live="true"` on the example. The rest is done: it's a grey shape of its own
   size until the connection is up, and nobody can press it before.
8. **What waits for another part** gets a line on the waiting list: the page, some of its words, and the names it waits
   for. When that part arrives, the test fails and says what to bring.
9. **Other pages stay as they are.** The site's menu loads the library on every page, so nothing of yours may start by
   itself where nobody uses it. `same-menu.js` compares the menu with your styles and without, and `same-pages.js`
   compares two dumps of the site's own pages.
10. **Compare.** `compare.js` lists every part that differs from the mock in size, color or font, and puts both pages in
    one picture. Look at 390 and 1280 pixels, in all five mixes, in both engines. It leaves out the small picture on the
    Overview, so look at that yourself.

## A playground

Three places:

1. On the page: `<Play />`.
2. In the page's `@code`: `internal static readonly Playground Playground = new(typeof(Button), new("Kind", "primary",
   "secondary", "quiet"), …);`
3. In `Stories.cs`, on its story: `Playground = ButtonPage.Playground`.

A knob is the name of a setting. Its type, and what it is when nobody sets it, are read from the component, and so is
what the code leaves out.

| You write | You get |
|---|---|
| `new("Kind", "primary", "secondary")` | The words side by side, or a list when they're many. It starts at the first, or at `Start`. "none" is not set |
| `new("Busy")`, when the setting is a `bool` | A switch. `Start = "true"` turns it on |
| `new("Count")` | A box to type in |
| `new("Width") { From = 240, To = 620, Start = "420" }` | A slider |
| `Label = "Full width"` | Its name on the page, when that isn't the setting's |

- **A knob that isn't a setting** (Panel's Heading, Body and Width) does its work in `Sets`, which says what is set as
  the knobs stand, or in `Around`, which draws what the component stands in.
- **What goes in a slot is an example file:** `("ChildContent", typeof(Examples.Panel.Words))`. It's drawn and printed
  from that file.
- **`new Named("Save")`** prints a name and hands nothing over. That's for `OnClick`.
- **`Wide = true`** puts the controls under it.

## What else a page can have

- **Classes in the settings part:** `Classes = LayoutPage.Classes` on the story.
- **Records in the settings:** `Records = [typeof(Fact)]` on the story, and `[Says]` on the record and each of its parts
  (`[property: Says]` in a primary constructor). A test asks for every record a setting names.
- **A service in the settings:** `[Says]` on its methods, and its class on the story.
- **Something closed, drawn open:** `Drawn="true"` on an `<Example>`, or `data-drawn` on a figure. `data-drawn="alone"`
  leaves out the button that opens it, and `data-shut` around a part keeps its boxes shut.
- **An example of one mix** names it. One that follows the reader's mix writes `Mix="Mix"`: it's drawn once for each of
  the five, and the bar shows one. In a page's own code that's `<EachMix Context="mix">`. In a playground it's `("Mix",
  Named.ReadersMix)` in `Sets`.
- **A picture that's lost:** `data-force="lost"` on it, or on everything around it.
- **A dialog of the storybook that has to be live** stands in a file beside its page, as
  `Pages/Overlays/KeyDialog.razor` does, drawn with `<LiveExample Name="…" @rendermode="…" />`.
- **`WorksWith` on the story** says at the foot of the page what the part needs: `TheBrowser`, `TheScript` or
  `TheConnection`. Without it, it says plain HTML.
- **An example that begins by itself:** `data-begins-by="<selector>"` around it presses that once it's live, and
  `data-begins="gar"` types that into its search. The page suite waits for the answers.
- **An example with a Save bar** stands in a `<div data-page>`, or the bar holds the storybook's own links.
- **The bar above the page.** A mix, a width, double text, no color and less motion work by themselves. For **long
  words**, a name or a song carries `translate="no"` and stays. For **no connection**, whatever works without the server
  says `data-local`.

## How something opens

The browser opens everything itself, on the press. The server only hears of it.

| You want | You write |
|---|---|
| A button that opens a dialog | `<Button Opens="filters">`, and `<Dialog Id="filters">` anywhere on the page. On a `<button>` of your own component: `commandfor="filters" command="show-modal"` |
| A button that closes the dialog it's in | `ClosesDialog="true"` |
| A small box or a menu under a button | `<Popover>` or `<Menu>`, with the button in `Opener` |
| A component of yours as that button | `[CascadingParameter] private BoxBeside? Box { get; set; }`, and `@attributes="@(Box?.OpenedBy(More) ?? More)"` on its `<button>`, as Button does |
| A dialog the page opens itself, when something has loaded | `@bind-Open="_open"` |
| A live piece in a row or a dialog that opens | `data-asks="name"` on the button, `data-slot="name"` where it goes, and one `<OnDemand>` on the page, in a small live component |

- **Never write `open` on a dialog in Razor,** or the next redraw writes it back. `Open` goes into the page as a wish
  with a number, `data-wish="open 3"`, and the script grants it once.
- **One dialog at a time.** When a button in a dialog opens another, the first makes way and waits. `OnBack` gives the
  second an arrow that leads back to it.
- **Words that would be lost:** `Closes="CloseRule.AskFirst"` is all. The script remembers every field when the dialog
  opens, and "Discard" puts the old values back with `input` and `change`, so `@bind` hears them.
- **On a phone** a dialog, a `Wide` box and a menu of eight rows or more come up from the foot and can be pulled down,
  without a line from you.
- **A dialog can stand in another one, in a small box or in a menu,** and opens on top of it. Every way out means the
  one on top. Escape closes the box first, then the dialog under it.
- **A box that's drawn only when it's asked for:** draw the `Popover` on the press, with the `id` the button names
  already, and `piu.js` opens it as it arrives. `OwnScore` does, or a list of 500 charts would carry 500 boxes.

### The step in the history

The first dialog that opens on a page puts one step into the browser's history, so Back closes the dialog and the reader
stays on the page. **The step stays when the dialog closes.** The next one takes it over, and a Back that finds nothing
open goes one further. Taking it back on closing would undo whatever the page did next.

- **A dialog with an address of its own** writes it into that step once it's open: `history.replaceState(history.state,
  '', address)`. Closing it puts the page's address back.
- **A page that's opened with such an address** first puts its own address there, then opens the dialog, then writes the
  dialog's.
- **Hand `history.state` on for a dialog's address only.** A page that writes its own hands over `null`.
- **The library's scripts come before `Blazor.start()`,** or Blazor hears every step and loads the page again.

`StepTests` in the lab holds this.

## How it tells the server

`PIU.tell(element, id, open)` sends the event `openchanged`. In C# it's `@onopenchanged="Heard"
@onopenchanged:stopPropagation="true"` on the component's outer element, and `Heard` gets an `OpenChangedEventArgs`.
What was said while the line was down is said again when it's back, so `Heard` has to bear the same news twice.

**An event of yours** takes three lines: a class for what it brings in `Events/`, its name in `EventHandlers.cs`, and
its name in `EVENTS` in `piu.js`. `EventsTests` fails when one is missing.

**`window.PIU` for your script:** `arrives(what, tell)` calls `tell` for every element there is and every one that comes
later. `openerOf(box)` finds the button that opened a box, and `place(box, by)` puts it beside that. `keep` and `kept`
store a setting in the browser, `closeUp(element)` closes a row up and hands the focus on, `calm()` is true for whoever
wants less motion, and `afterADrop(() => …)` is called once a lost line is back or given up. It's one object for all
scripts: look for a name before you give it out.

## On a page of the site

1. **The styles and scripts are there already,** because the site's menu loads them (`App.razor`).
2. **On the element around the parts:** `data-mix="@Palettes.SlugFor(mix)"`, with the mix of the page's theme, not the
   chart's. Not on `<html>`: some of the site's own colors would change with it.
3. **A page wraps what it draws in `<div class="piu-page">`.** The library's text base begins there. Nothing of
   MudBlazor's goes inside it: its parts would change size.
4. **The bubble's tag is `<ScoreTracker.Components.DifficultyBubble … />`,** because the site has one with the same
   name. A `HelpTip` with a picture needs the mix as a `<CascadingValue>`. A jacket among the first things on a page is
   `Eager`.

**A script may copy a row that Razor drew** and fill it. Copy it from a `<template>`, never from the page: a row on the
page may have lost its picture, and the copy would stay without one.

## What's there to use

**Lists, numbers and times**

- **A list that waits, is empty or failed.** `Load.First` draws grey shapes. Nothing in it is an `EmptyState`. Failed is
  a `Notice` with `Tone.Danger` and "Try again", in the list's place. No component shows its empty look while it waits
  (LIB-010).
- **The bar above a list is a `ListBar`** with a `FilterPanel` in it. The page does the counting and hands in words and
  numbers: no part of the bar sees the list. One list of `AppliedFilter` makes the chips, the number on Filters and the
  `EmptyState` that names the filter in the way. `Field` is a field's `data-field` in the panel, which opens there.
- **What takes a filter off is `EventCallback.Factory.Create(this, …)`,** so the page is drawn again. With `Href`,
  `SortHref` and `ClearHref` in place of handlers, all of the bar works on a plain page.
- **Filters and the order go into the page's `Dock` by themselves,** where a `PageFrame` is around both. Give the `Dock`
  only its `Main`.
- **A moment is a `Time`,** also in a row's note or a page head. The page hands over the `DateTimeOffset` and never
  writes a date. To see a page as somebody else, put it in `lang="ko" data-zone="Asia/Seoul"`.
- **What stays as it was left:** `RememberAs` on a Fold or a Notice. It's kept in the browser.

**Tables and graphs**

- **Numbers to compare or sort are a `Table<T>`** with a list of `Column<T>`. The first column stays, the others leave
  in the order of `Drop`, and the table works out when. Hand a number in as a number, `score => score.Number`: it gets
  its thousands, and one that's missing is a dash. A cell with more than words in it is `score => @<b>…</b>`.
- **A head that sorts is drawn by `Sorting`,** in a table and in a list of charts.
- **A graph stands in a `GraphCard` and tells it what it shows.** The card makes the table, the key and the line for one
  point from that, so nothing is typed twice. A point nobody has is `null`, and with too few of them the card's `TooFew`
  says what's missing.
- **A name finds its numbers by what it is, never by its place.** A line has its own name, and a key you hand in for it
  has the same one: with `On` it can be pressed. A piece of a bar finds its key by its color, so an empty piece can stay
  away. What no key names is called "Other".
- **What can't be matched is an error, not a guess:** more or fewer points than the axis has steps, days that aren't in
  their order, two keys of one color, and a bar in pieces that doesn't start at zero. Days stand as far apart as they
  are.
- **How an axis writes its numbers is a function:** `Written.Cents`, `Written.Place`, or one of yours. Without `From`
  and `To`, or where a number is past them, a line finds round numbers by itself.
- **A new kind of graph** inherits `GraphBase` and says its numbers in `NumbersWith`. The styles of a bar cut in parts
  and of a spread are in the mock already. `bring.js` leaves them out until somebody takes them off its `LATER`.
- **On a page of the storybook,** `data-reads-at="4"` on a card holds its fifth point, and `data-as="table"` shows its
  numbers.

**The game**

- **A chart, a song and a player are handed in as records:** `Chart` and `Song` from SharedKernel, `PlayerCard` from the
  library. The page fills them and leaves out what the reader may not see. In the storybook they're `SampleCharts`,
  `SampleSongs` and `SamplePlayers`.
- **One `ChartItem` for card, tile, row and list.** Everything that's true about the reader goes into `Yours`, and the
  part picks what it shows.
- **A line of a ranking is a record of the page's own,** `record WorldEntry(…) : BoardEntry(…)`, with the numbers its
  columns show. `Board`, `BoardRow` and `Column<T>` take it as their type.
- **What a mix has** comes from its profile: `HasTitles()`, `HasHardmode()`, `AwardsOf()`, `LadderFor(mix)`. What it
  doesn't have isn't drawn. `Mixes` has the order and the groups of the mixes.
- **`GamePictures` makes the pictures' addresses,** and nothing else does.
- **A picture that doesn't come shows its words.** They stand right behind the `<img>`, and `game.js` marks the picture
  with `data-lost`. The room it takes is a number the component knows (`PictureShapes`), so nothing moves.
  `LostPicturesTests` takes every picture away and compares.
- **`Gains` writes a gain,** cut and never rounded up.

**Messages and questions**

- **A message:** `@inject Toasts Toasts`, then `Toasts.Say(words)`, `.Undo(words, back)`, `.Go(words, label, href)` or
  `.Fail(words, again)`. Throw in `back` or `again` when it fails: it's logged, and the message says which one it was.
  So say in the first words what was done and to whom.
- **A question:** `<ConfirmButton Question="…" Yes="…" OnConfirm="…">Ban</ConfirmButton>`. Throw in `OnConfirm`, and it
  says that it didn't work, in its own place. It has to be live, also in an example nobody is meant to press.
- **Copying:** `CopyButton`, `ShareButton`, or `Copies` on a menu's row.
- **The focus after a row has gone** is on the next one. In a script of your own, `PIU.standing(button)` before the
  press remembers where it stood, and `PIU.goOn(place)` moves the focus to what's left there.
- **When the line drops,** whatever needs the server goes quiet half a second later, and words typed meanwhile are told
  to the server again. You write nothing for it.

**A box somebody types in**

- **A field's frame is `Field.Around(…)`.** It draws the name, "optional", the "?", what's wrong and the line under the
  box. Your part inherits `FieldBase` and hands over its box.
- **A box tells the server 300 ms after the last letter,** on leaving, on any click and before Enter, never letter by
  letter. `fields.js` does it.
- **Nothing is written into a box somebody types in.** From the first letter until the reader leaves or presses Enter,
  the component keeps the page's text aside (the event `writing`). Do it in the component, not in the script: putting
  the reader's text back afterwards moves the cursor and doubles a Korean letter.
- **`Typed<T>` holds what's in a box,** for every part somebody types in. Make it with how your value is written:
  `Take(Value)` in `OnParametersSet`, `Hear(text)` on the change, `Hear(writing)` on `writing`, `Tell(value)` right
  before you hand it to the page, and `Put(text)` for a text of your own. `Judge(words)` gets what's wrong right now.
- **An error waits until the reader has left.**
- **A `TextField` that's called a password says `autocomplete` itself.** A piugame login is `LoginFields`, which stays
  on the page while something runs: drawn anew, its password box is empty.

- **A box can send 16,000 letters, on a page anybody may open.** What you do with them on the server may cost no more
  than their length: nothing for each pair of words, nothing that's made again for each row.
- **What a box finds wrong by itself, the page never hears.** Its frame says `data-error="itself"` (from
  `IsWrongByItself`), and a Save bar stops there.

**A search**

- **One way of searching for every list:** `Finder<T>` asks after a pause and drops an older answer, and
  `Closest.Among(rows, words)` puts the closest first and marks the letters. `SearchPicker` and `Board` stand on the
  same two. They look at the first 100 letters, and that's what the page's own `Search` or `Find` gets.
- **A `Found<T>` with a `Why` is grey** and says it.

**One Save**

- **The `SaveBar` stands in a `PageFrame`'s `Foot`, and the page counts** the changes and the problems. `OnSave` is
  awaited: when it throws, the bar says so and keeps the changes. `OnUndo` puts your form back.
- **While there's a problem, nothing is saved.** Take it back when its field changes, not with the next save.
- **A way out that isn't a link** gets `data-leaves`, or goes through `PIU.mayLeave(pressed, go)`. Anything else the
  reader has to answer before a save gets `data-problem`.
- **A press that changes the form without an `input` or a `change` event** goes into `A_PICK` in `pickers.js`, or the
  bar doesn't ask right after it.
- **A `DangerForm` takes the tick back at any press on what there is to pick from.** Set `Loses` as soon as you know the
  pick, or say `Busy` while you count.

**A choice**

- **One answer is a `Choice<T>`:** a value, its words, and what a part has a place for. `Segmented`, `ChoiceChips`,
  `ChoiceCards` and `Select` take a list of them.
- **How a pick holds.** Inherit `ChoiceBase`. Put `data-picks="@Heard"`, `data-drawings="@Drawings"` and
  `@onpicked="Hear"` on the set, and `data-on` on each control, for what the server says holds. `choices.js` keeps what
  the reader picked through every redraw until the server has heard it. A refused pick then goes back by itself.
- **Tell the page with `TellAsync(_pick, picked, ValueChanged)`,** never by awaiting `ValueChanged` yourself in what an
  `Input…` calls: the framework throws that task away, so a save that breaks is heard by nobody. `PickTests` has a line
  for each part. Give yours one.
- **A choice that's a link** needs `:is(.piu-seg, .piu-tabs, .piu-chips) a[href]` around it, or `PIU.follow(link)` in
  your script. It shows the pick, waits for one frame and then lets the link go: Safari draws nothing more once the next
  page is on its way.
- **What stands around a control doesn't come and go with its pick,** or Blazor draws it anew and the focus is gone.

## The suite that opens every page

It finds your page by itself, in `Stories`, and opens it at 1280 and 390 pixels, in Chrome's and in Safari's engine. It
needs no Docker.

- **Run what your change touches:** `dotnet test ScoreTracker/ScoreTracker.Tests.E2E --filter
  "FullyQualifiedName~ThatTest"`. One page is `"DisplayName~%22Table%22"`, quotes and all: `Score` alone is in the name
  of every test. The whole suite runs at the end of an epic's run, and on `main`, split over three machines by the names
  in `azure-pipelines.yml`.
- **In another language:** `LOOK_IN=ko-KR` in front of the command. Do it once for each language when your component
  has new words, in Chrome (`&DisplayName~Chrome`). Its one false alarm is the mix picker's name in Japanese.
- **It says** "Button at 390 pixels in Safari's engine: a finger has only 20 by 30 pixels: `<button …>` “x”, under
  “Sizes”". The words are in `Look/`, which runs inside the page.
- **It looks for** errors, requests to the internet, live examples that never come up, what sticks out of its example or
  the window (use `@container`, not `@media`), words that are cut off, missing pictures, ids used twice, words under 11
  pixels, press areas under 24, what the keyboard doesn't get to and what has no name. In Chrome alone also contrast in
  five mixes, axe, and MudBlazor's styles beside the library's.
- **Never change what it skips or measures to get a page through.** What sticks out on purpose says `data-bleeds`. A new
  rule gets a line in `BrokenPageTests`, which breaks every rule on a page and wants each one named.
- **It sees a page as it opens.** Something your page opens is one line in `WhatOpens`: a name, the page and the button.
- **Whatever has a hand cursor needs a way in for the keyboard:** it's a control, or it holds one. `tabindex="-1"` is
  fine where an arrow key gets there from the one entry at `0`, and on a second way under `aria-hidden="true"`.
- **A name counts when its words show.** A button whose word goes away on a phone needs an `aria-label`, and that has to
  hold the words the control shows.
- **An example in the reader's mix is on the page five times,** and four are hidden. A selector in a test needs
  `:visible`.
- **The internet is made up** (`MadeUpInternet`), so a test needs no route for it. Every class runs beside others, with
  one storybook and one browser for each engine: say `: IClassFixture<StorybookFixture>`, and never count on being
  alone.

### The lab

Pages of the suite's own, where Blazor starts as it does on the site: `/Lab/Plain`, `/Lab/Live`, which has a server
behind it, and more for single subjects. They rest until the test asks. A test there derives from `LabTest`.

- **A new page** is a component that derives from `LabPart`, with `Drawn` somewhere on it, and one line in `LabPage`:
  `Draw.Live<Yours>()` under a name that starts with `Live`, `Draw.Part<Yours>()` without a server.
- **`RedrawAsync()`** waits until the page has heard everything so far, draws it again and waits until that shows. For a
  redraw in the middle of something, `TypeWhileItIsDrawnAgainAsync(words)`, or `Server.RedrawAsync()`, which doesn't wait
  for the browser. `WatchAsync(what, meanwhile)` writes down everything a part shows in between, frame by frame.
- **Its server answers at once.** What takes its time on the site says `await AnswerAsync()` in the lab page. After
  `Server.Waits()` it takes until `Server.Answers()`, and `Server.IsAskedAsync()` waits until the page has asked.
- **`OpenAsync("Live", engine, phone: true)`** opens the page behind a line that takes 75 ms each way. `Line.Cut()`
  takes the line away and `Line.Restore()` gives it back. `Line.Hold()` keeps everything on its way until
  `Line.LetGo()`: for what a reader does before the answer.
- **Put your component on `Shelf`** when a redraw could take something from it: what's open, what's typed, what has the
  focus. Give what changes there a fixed room. When a redraw moves a button while the mouse is down on it, the press is
  lost.
- **`StillAsync(box)`** waits until a box has its place and its animation is over.

**A browser test never counts on being quicker than the page.** Before you push one, put a pause of two seconds between
any two steps of it: it has to pass.

- **Pressing, then typing:** the page's answer to the press may come before the first key. Do first what the reader does
  first, and wait for what the page does before the next step.
- **Two looks with a wait in between:** something may finish loading between them. Take both in one go.
- **No milliseconds, and no wait without a limit.** Install `Page.Clock` and turn it yourself, or hold the line. Behind
  an `EvaluateAsync` whose promise may never come goes `.WaitAsync(LongerThanItEverTakes)`.

## Tests that fail by themselves

A component without a page, an example or words, or with more than twelve settings (`EveryComponentTests`). A component
that asks for a service not on the list (`ServicesTests`): a new one is a decision, not a fix. An example nobody shows,
a stylesheet that isn't loaded, a link to a page that isn't there. A part that looks like the row before it when a live
list uses it again: `NextRowTests` takes yours with two lines.

## Traps

**Razor and Blazor**

- **`class` on a library component is overwritten by its own.** Put an element around it.
- **The link is `<TextLink>`,** because `<link>` is an HTML element that can't hold anything.
- **Beside a named slot the rest needs its name too:** with `<Lead>` or `<Foot>` in a `GraphCard`, the graph goes into
  `<ChildContent>`.
- **Razor inside Razor goes one deep.** A column whose cell is `@<b>…</b>` can't be written in an attribute of something
  that's `@<…>` itself. Give the columns a line in `@code`.
- **A page of the storybook can't be called like its component,** or it draws itself. That's why it's `ButtonPage`.
- **`@media` and `@container` in a page's `<style>` are `@@media` and `@@container`.** `#000` in there trips the test on
  colors, and so does "#754" anywhere: write the place as a number of its own.
- **`data-x="@(value).When()"` prints "False.When()".** Write `@((value).When())`.
- **An empty `MarkupString` becomes a space on a live page.** Write `@if (x) {@IconArt.Draw(…)}`.
- **An attribute that's `null` takes away what came through `More` before it,** and `@attributes` can't stand twice on
  one element. Merge the two in C#, as `BoxBeside.OpenedBy` does.
- **An event the script doesn't register arrives empty,** without an error. In `[EventHandler]` both flags have to be
  on.
- **When your script reads something as the element arrives, put `@key` on that element,** with what it reads. Otherwise
  Blazor keeps the element, only changes its attributes, and the script never hears of it.
- **Scripts leave the elements Blazor drew alone.** They may set an attribute or add something behind them. If they swap
  or remove one, the next redraw fails.
- **What only changes its look stays one element.** With a grey shape in one branch and the number in another, Safari
  clips a row that's pulled to its end in between.
- **An `Action` in a record draws the page again only if it uses nothing but the page's own fields.** With a loop's
  variable in it, call `StateHasChanged()`.
- **A handler that's a method group needs the type:** `<Segmented T="View" … ValueChanged="Show" />`.
- **An example that waits in `OnInitializedAsync` holds up its whole page.** Ask `RendererInfo.IsInteractive` first.
- **A bUnit test that draws a page says which renderer it is:** `this.RenderInteractive()` makes the live examples live.
- **A link in a link, or a button in a button,** falls apart when the page comes from the server.
- **`href="#part"` leads to the home page,** because of `<base href="/">`. Write the page's address before the `#`.

**Styles**

- **One shape of rule is out:** `:has(…)` on the left and anything at all at the right end (`>*`, `>:not(…)`) makes a
  phone restyle the whole page whenever something appears. Give the right side a class or an attribute by name.
- **A grid that's aligned by its baseline keeps its old widths in Safari** when words change in place or the web font
  comes late. Align it at the start, or make it a flex row. `stale.js` finds such lines.
- **What a page centers in a grid needs `grid-template-columns: minmax(0, 1fr)`,** or the column grows with what's in
  it.
- **`grid-template-columns: subgrid` on something that isn't in a grid** gives it no width of its own in Chrome.
- **`.piu-choices` measures itself,** so in a parent as wide as its content it's as narrow as one letter. Give the
  parent a width.
- **Colors read right after a mix changes are the old ones,** because they fade. Turn transitions off first.
- **Only a closing may take part in a transition of `display` and `overlay`.** Shown again in the very moment that
  transition ends, something has no box in Chrome.

**Browsers**

- **Safari doesn't give a button the focus when it's pressed.** It goes to what's around it, the dialog or a pane with
  `tabindex`. Whatever closes when the focus leaves it has to ask whether what got the focus has it inside. Safari on
  GitHub's Linux doesn't show this.
- **One Escape can be two things.** With a `Select` open in a dialog the key belongs to the list, and Safari sends the
  dialog its `cancel` for the same key.
- **Safari's Tab key passes links by.** In a test, press Tab onto a button.
- **What scrolls needs `tabindex="0"`.** Chrome lets the keyboard into it by itself, Safari doesn't.
- **Changing a size while a `ResizeObserver` tells you about it** is an error in Safari's console. Do it in
  `requestAnimationFrame`.
- **A card with `content-visibility: auto` that Safari never had on the screen answers `@container` as if it were 0
  wide.**
- **A page scrolls by itself** when something above the reader grows. Before a script puts something away on scroll, it
  asks whether it's still beside what it belongs to.
- **A gesture belongs to the finger that began it.** Keep the `pointerId` of the `pointerdown`.
- **A password manager fills boxes the reader was never in,** and Android's keyboards send Go in the middle of a word as
  a plain Enter with `isComposing` true. An unfinished Korean or Japanese letter sends key code 229: that's the one to
  leave alone.

**Browser tests**

- **Styles and scripts are read from their source folders,** also by a run that's going on. Don't touch a `wwwroot`
  while one runs. A change in Razor needs a build.
- **Never wait for the `transitionend` of a closing:** Chrome sometimes says `transitioncancel` instead. Wait for the
  fades: `await Promise.allSettled(box.getAnimations().map(fade => fade.finished))`.
- **While a page is on its way, Playwright answers nothing in Chrome.** Let the page write down what it shows, in
  `sessionStorage`, and read it afterwards.
- **A `float` handed to the page by Playwright doesn't arrive as a number.** Cast it to `double`.
- **To type as a phone or in Korean,** use Chrome's DevTools, as `BoxTests` does.
- **A test that fails only on a busy machine** can be forced here with `one-core.ps1`.

**What GitHub checks**

- **CodeQL reads the scripts of every pull request** and doesn't want tags or comments taken out of HTML with `replace`,
  or a pattern with two ways to read the same thing.
