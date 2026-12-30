# How to build a component

The component library is `ScoreTracker.Components`. Its storybook, `ScoreTracker.Storybook`, shows every part at
`/Components`. A part reads no data, sets no render mode, and its styles reach nothing outside the library.

- **Copy `Button`,** and `Panel` for a playground.
- **It looks like its mock.** The tools for that are in `tools/ComponentLibrary`
  ([README](../tools/ComponentLibrary/README.md)). Compare the two with `compare.js`, in all five mixes and both engines.

## Which file goes where

- **A component:** `ScoreTracker.Components/<Group>/<Name>.razor`. Its look and script: `wwwroot/<group>.css` and `.js`, named
  in `LibraryFiles`. An enum several share: `Vocabulary/`. A color: `Palettes`, never a stylesheet or a component.
- **Its page:** `ScoreTracker.Storybook/Pages/<Group>/<Name>Page.razor`. Its examples: `Examples/<Name>/`. Its line in the
  menu: `Stories.cs`.

## Writing one

- Each setting is a `[Parameter]` with `[Says("…")]`. `@attributes="More"` comes first on the element.
- **A word the site has with another meaning gets an entry of its own,** with a name in front: `L["Table: Clear"]`.
- The examples' text is plain English, no `L`. Players and scores come from the `Sample…` classes. `Live="true"` on an example,
  only if it needs the server.
- The site loads the library on every page, so nothing of yours may start by itself where nobody uses it.
- **A moment is a `Time`:** the page hands over the `DateTimeOffset` and never writes a date.
- **`GamePictures` makes the pictures' addresses,** and nothing else does.
- **A new box** inherits `FieldBase`, stands in `Field.Around(…)` and keeps its text in `Typed<T>`. Nothing is written into a
  box somebody types in.
- **Every search uses `Finder<T>` and `Closest.Among(rows, words)`.**
- **A choice inherits `ChoiceBase` and tells the page with `TellAsync`,** never by awaiting `ValueChanged` itself.

## How something opens

- The browser opens everything itself, on the press. The server only hears of it. What was said while the line was down is said
  again when it's back, so `Heard` has to bear the same news twice.
- **Never write `open` on a dialog in Razor,** or the next redraw writes it back.
- The first dialog that opens on a page puts one step into the browser's history, and it stays. A dialog's own address goes
  into that step once it's open: `history.replaceState(history.state, '', address)`.

## On a page of the site

- **Around the parts:** `data-mix="@Palettes.SlugFor(mix)"`, with the mix of the page's theme, not the chart's.
- **A page wraps what it draws in `<div class="piu-page">`,** with nothing of MudBlazor's inside.
- **The bubble's tag is `<ScoreTracker.Components.DifficultyBubble … />`,** because the site has one with the same name.

## The suite that opens every page

- **One page:** `dotnet test ScoreTracker/ScoreTracker.Tests.E2E --filter "DisplayName~%22Table%22"`, quotes and all. In
  another language: `LOOK_IN=ko-KR` in front of the command.
- What sticks out on purpose says `data-bleeds`. Something your page opens is one line in `WhatOpens`.
- **Pages of the suite's own,** where Blazor starts as it does on the site: `/Lab/Plain` and `/Lab/Live`. A test there derives
  from `LabTest`.
- **A browser test never counts on being quicker than the page.**
- **Don't touch a `wwwroot` while a browser test runs:** it reads styles and scripts from there.

## Traps

- **`class` on a library component is overwritten by its own.** Put an element around it.
- **When your script reads something as the element arrives, put `@key` on that element,** with what it reads.
- **`href="#part"` leads to the home page,** because of `<base href="/">`. Write the page's address before the `#`.
- **Never end a `:has(…)` rule in `>*` or `>:not(…)`:** a phone restyles the whole page whenever something appears.
