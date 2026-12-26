# ADR-005: One panel for menu and search

Status: accepted, 24 December 2026. It guides this work only.

## Context

Every page carries six menus and a search box. The menus are written by hand in four files. The search finds charts and players, needs the live connection, and asks the server after every pause: up to 8 SQL statements for a signed-in player, 6 of them one after the other. Every link is a full page load, so it's dead at the start of every page. 70% of the visits are on phones.

The approved mock puts the search, the menu, your recent pages and a light import into one panel. It has to answer on the keystroke, before the connection is up.

## What was measured

- All of Phoenix 2, 686 songs and 4,940 charts with Korean names, artists, pictures and addresses, is 28 KB compressed. Phoenix is 26. The 106 destinations the search knows are 6 KB in English.
- An answer over all of it takes 1.4 ms in the browser.
- The live site compresses what it sends, pages and files both.
- No two songs of a mix share an address.
- An import's "Started" doesn't say whether PIUGAME took the password, so the menu's import asks PIUGAME first and keeps a password only after that.

## Decisions

**D1. One list of destinations,** `Services/Navigation/Destinations.cs` in Web, in C#. A destination has an id that never changes, an address, a group, an icon, a label, one line, its search words, the mixes that have it, whether it needs an account, its toggle, and the destination it belongs to. The panel, the phone's slots and the search read it, and nothing else names a menu entry. The three texts are `L["…"]` in the list itself, so the language test sees them. A word that's fine on its own page and clashes in the panel gets a key of its own, the way `Leaderboards: Official` has one. A test holds every page of the site to it, or to a reason why it's left out. It isn't called a place, because a place is a rank here.

**D2. The browser answers.** The panel's own links are in the page, so they work at once and without scripts. The rest is two files the browser keeps: the songs of a mix, and the destinations for one language, mix and kind of viewer. Their address holds a hash of what's in them, so they're fetched once and again only when something changed. They're asked for when the pointer or the cursor first reaches the box.

**D3. Only people come from the server,** over plain HTTP and not over the live connection, because a locked phone drops that. It's a POST, so a typed name is in no address, no log and not in Clarity. The queries are today's. They decide who may see whom, as today, and nothing of theirs goes into a file. People come late, so they never take the marked row from something that was there first. It has a rate limit, since an address is easier to scrape than a connection.

**D4. Razor draws the rows, the script fills them.** The page holds one empty row of each kind and one ball for each kind of chart, made with the site's own components: the difficulty ball, the jacket, the face, the player's name. The script copies one and puts in the text, the picture and the link. So a ball looks the same everywhere, and nothing is drawn twice.

**D5. One script does the matching,** with a table of 119 examples it has to pass, in all nine languages. Capitals, accents, spaces and signs don't count, hiragana finds katakana, a half-typed Korean syllable finds the whole one, and two kanji are enough inside a word. English always matches too. A country's community is found by the country's name in the reader's language, which the browser knows, so nobody translates 94 names. Chart pickers keep today's matching. That's two matchers for now, on purpose: theirs answers with one chart, this one with a song.

**D6. Recents stay on the device,** in the browser's storage, one list for each account and one for visitors. It keeps ids, never names: a destination's id, a folder's code, a community's name. The server says in the page which destination it is, by the list of D1, so an invite or a join link can't get in. Signing out and deleting an account clear it. Player settings would cost about four statements on nearly every page, and two open tabs would overwrite each other.

**D7. The light import is an island** inside the plain panel. What it does is what the home page's widget does, so both use one class: the login, the states and the words. Each draws it its own way, the widget as today and the panel with the library's parts. Its two fields are in the page only while the form is open, or a password manager would offer itself on every page. The panel around it never waits for it.

**D8. The look comes from the component library.** This is the first part of the site that uses it. The app bar, the search and the bottom menu leave the library's own plan, which has them as today's site does, and are built here from the approved mock.

**D9. Old and new stand side by side** behind the toggle `MenuPanel`, chosen once, in `App.razor`. Going live deletes the old one with its script and styles.

**D10. Searches are counted, never kept.** When a search ends, the browser adds one to a daily total: how it ended (a row was taken, left with answers, left with nothing found), a question or a short search, phone or desktop. Nothing typed, nobody's account, no finer time than the day. It's one statement that nobody waits for, and a lost one is lost quietly, the way `ToolActivity` counts what tools do. Those totals say later whether an assistant is worth paying for. Catalog owns the table, because it owns what the search knows about charts, and no other vertical is closer.

## What changes in the database

One small new table, `SearchTally`, at most 12 rows a day. It names no player, so deleting an account has nothing to do there. Nothing that's stored today changes.

## What it costs

- The library's styles and script load on every page from the first visible ticket on, beside MudBlazor's. ADR-003 puts that at 95 and 73 KB.
- Nothing has to be renamed first. The panel's own folder says which `Size` it means, and today's pages never see the library.
- 255 new texts in nine languages: 29 for the panel, a few labels, and one line and one list of search words for each of 106 destinations. They're written.

## Not now

Finding a button or a section inside a page, an assistant, pinned pages, recents that follow you to another device, one matcher for everything.
