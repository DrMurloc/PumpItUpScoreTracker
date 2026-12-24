# ADR-003: The component library and its storybook

Status: accepted by the owner, 23 December 2026. It guides this work only.

## Context

The site is drawn with MudBlazor: 3,143 tags in 224 files. This work builds the site's own components and one public page that shows them, the storybook. No page of the site moves onto them yet. That comes later, page by page, and MudBlazor goes with the last one.

- The approved mock is the design. Its look, names, words, styles and script are carried over, not drawn again. What it says to the owner is not (D14).
- Once pages start to move, old and new stand on the same page for a long time.
- A press travels to the server and back. A control under a finger can't wait for that (UX guidelines, rule 12).

## What was tried

On 23 December, in a small copy of this site's setup, with 150 ms of distance on the line and a page that redrew itself every 0.4 seconds:

- **A browser dialog survives the live connection.** It opens at once, stays open through every redraw, loses no typing, and still opens when the connection is gone. Menus and messages survive the redraws too.
- **The styles look the same beside MudBlazor's and without them.** I compared all 150,262 elements on 121 of the mock's pages, with the site's own theme in place, and found nothing anyone could see. It takes a reset of a dozen lines, because MudBlazor's text spacing and 22 of its rules reach elements that aren't its own.
- **The storybook can be tested alone,** with no database and no Docker. It starts in half a second.
- **The palette can move.** In a project that knows only SharedKernel it writes the same 132 lines for each of the five mixes, letter for letter.
- **Islands work in every shape.** A component was an island of its own, sat inside a plain dialog, and was drawn on demand inside a plain row. Two islands on one page heard of each other. A press made before the connection was up wasn't lost.
- **Three things broke,** and each is a rule below: a choice the server refuses stays picked, MudBlazor's lists open behind a browser dialog, and a plain page can hand an island only plain values, never content, a callback or a type.
- **The storybook can have a document of its own** inside the same app. It had nothing of MudBlazor's in it, its live examples worked, and an unknown name or a reader who isn't let in got the site's own 404 page.
- **The owner tried the mock on a phone, and it looks good.** The real one hasn't been on an iPhone yet.

Then an agent that hadn't seen the work checked this plan against the code. What it found is worked in.

## Decisions

**D1. Two new projects.** `ScoreTracker.Components` holds the components, their styles, their script and the palette. It references SharedKernel and nothing else of the site, so a component can't read data: the page hands it what it shows, and a function where it has to look something up. The framework offers more than a component should use, so a test holds the few services one may ask for. `ScoreTracker.Storybook` shows them and references only `ScoreTracker.Components`, so it uses what any page could. Web references both, and neither takes a package. The first ticket brings them under the tests and the pipeline rules that look only at Web today.

**D2. The storybook is a public page, `/Components`.** Each component has its own address there, `/Components/{name}`, and About links it beside the source code. Both addresses are one small page in Web, which carries the toggle and answers an unknown name with Not Found. It has a document and a frame of its own, as the mock draws it: no app bar, no bottom menu, nothing of MudBlazor's or `site.css`. Its menu ends with a link back to the site. It's plain HTML in the first response. Only the examples that need the server are live, and they show their loading shape until the connection is up. It never reads the database: its players and scores are made up, its songs are real.

**D3. Its own text is English only.** That's about 40,000 words for people who build. It's an exception to the rule for texts, so the page marks that text as English. The components' own words are in all nine languages.

**D4. What it prints is what runs.** An example is a file of its own, and the code shown under it is that file. The list of parameters is read from the component, and the words beside each are an attribute on it, because the code carries no comments. A test fails for a component without a page, without an example or without those words, and for one with more than twelve parameters.

**D5. The palette moves in with the components.** `MixThemes` stays the one everybody asks and gives the same answers, but it takes the colors from the library and adds only MudBlazor's theme. One color differs on purpose: the words on XX's pink are dark in the library, as the owner picked, and stay white on today's pages until they move. `ThemeScales` moves too, all but the one function that takes Domain's `PeerStanding`. A component reads CSS variables and never names a color. Copied on purpose: the three font files, and the mock's 197 icons. 193 of them are Google's, with their Apache 2.0 licence beside them, and four are brand marks.

**D6. Plain stylesheets, one for each group, with every name starting `piu-`.** Not Razor's scoped styles, because a component also styles what a page puts inside it. The library sets its own text size, line height and spacing where one of its pages or dialogs begins, and it touches no element that isn't its own. The styles and the script load on the storybook alone until the first page moves.

**D7. The browser owns what a finger does, and the server owns the data.** What's open, where a menu stands and what has the focus belong to the browser, so they answer at once and go on without a connection. A choice shows at once and the server hears of it. One it refuses goes back, because choices are built on the framework's own inputs. One script listens on the document, touches only what the browser owns, and tells the server with events of its own, which arrive in C# as typed values.

**D8. Nothing of MudBlazor's goes inside a new dialog.** Its lists and messages open behind it, where nobody can press them. A test holds that. So a dialog moves when everything in it has, and a page's messages move with its first dialog. The library's messages and its reconnect card stand inside the dialog that's open.

**D9. The components' own words live in the site's language files,** so they land in all nine languages like any text. A component asks for a plain `IStringLocalizer`, which Web points at `App`'s.

**D10. The names are the mock's, with no prefix.** The mock's `Link` is `TextLink` in the code, because `<link>` is an HTML element that can't hold anything. No component has a MudBlazor name. `Size` is MudBlazor's word on every page today, so before the first page moves the old pages say `MudSize`, in 518 lines, by search and replace. Seven components have the name of one the site already has, such as `DifficultyBubble`. Such a name changes hands on every page in one pull request.

**D11. The page decides what's live, never the component.** None of them sets a render mode, so the same one is plain on one page and live on another. 73 of the 99 never need the connection. The others work as islands, in both shapes the site has today. A planned island is a small component of the page's own, around the ones it needs, and it gets plain values. An island on demand is drawn when someone opens a row or a dialog. For that the library brings one component, `OnDemand`, in place of a script for each page. It has no look of its own, so the mock doesn't show it.

**D12. A choice can be a link.** On a plain page a callback does nothing, so a choice that belongs in the address takes addresses in its place. `Pager` and `Tabs` do that in the mock already. `Segmented`, `ChoiceChips`, `FolderPicker` and sorting get it too, because the Leaderboards pages work that way.

**D13. 97 of the 99 are built,** and the mock's seven foundations and ten patterns become pages beside them. `ResultCard` and `SessionResult` are new features, so they wait for the page that brings them. The mock's eleven whole screens are for the tickets that move those pages.

**D14. What the mock says to the owner stays in the mock.** That's how today's site does it, what a component takes over from, what's new, and every decision. Nothing in the storybook compares with today's site, names MudBlazor or mentions a decision, and a test reads every page for that. The mock's player is the owner. The storybook's is invented, and so are the scores.

**D15. The storybook is also the test bench.** One browser suite opens every page of it at a phone's width and a desktop's, in Chrome's engine and in Safari's: nothing errors, nothing sticks out, the keyboard reaches everything, a screen reader has a name for everything, and it looks the same with and without MudBlazor. It lives in `ScoreTracker.Tests.E2E` but starts the storybook alone, so it needs no Docker, and it answers every request for a picture itself. It takes one new package, for the tests only: axe, which checks accessibility. Safari's engine is the one Playwright installs, so the suite runs on Windows and in the pipeline.

## How it stays hidden

The toggle is `ComponentLibrary`. While it's off for somebody, `/Components` is Not Found and About doesn't link it. One thing would give the page away, so it comes with going live: its line in `robots.txt`. That line keeps crawlers off, so nobody who searches for a chart finds a made-up score. Moving the palette can't hide behind a toggle, so a test holds that every mix's colors stay exactly as they are. Nothing goes to Discord, to webhooks, into the API or into a job.

## What changes in the database

Nothing.

## What it costs

- 97 components are built before a page uses them, so some will change when the first page does. The mock's eleven screens are drawn with them, which makes that less likely.
- The mock's styles weigh 95 KB and its script 73, compressed. MudBlazor weighs 81. From the first moved page on, a first visit loads both, and it evens out only as MudBlazor goes and `site.css` shrinks.

## Not now

- **A test that stops MudBlazor from growing.** The owner holds off on it. Until pages move, other work goes on as it does today.
- **The site's pages.** They move one at a time after this, each with its own ticket.
