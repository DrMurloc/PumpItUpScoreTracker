# ComponentLibrary

What helps while a part of the component library is built from its mock: bringing its styles over, holding its page
beside the mock's, and making sure nothing private comes along. How a part is built is in
[HOW-TO-BUILD-COMPONENTS.md](../../docs/HOW-TO-BUILD-COMPONENTS.md).

Nothing has to be installed. The scripts run on the Node that comes with Playwright's package, on Windows and Linux, so
restore the solution once. Playwright's browsers have to be there, as for the browser tests.

```sh
bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/<script>.js <arguments>
```

**Two things aren't in this repo.** Both lie in the epic's folder, `notes/epics/component-library`, beside the checkout.
`COMPONENT_LIBRARY=<folder>` says so when it's somewhere else.

- **The mock,** `mock/`. Serve it from that folder with `dotnet run serve.cs`, at `http://localhost:8123`.
- **`invented.json`,** the list of which invented score stands for which real one. It's private and never comes into
  this repo.

`<address>` is a served storybook. `throwaway/ZzServe.cs` serves it alone, and `throwaway/how.txt` says how.

## While you build

- **`bring.js press.css [another worktree]`** brings a stylesheet of the mock into the library, the same rules without
  the comments, and says which colors in it still need a token in `Palettes`. Then add it to `LibraryFiles`, in the
  order the mock loads them. A script is brought by hand.
- **`compare.js <address> <Name>=<mock page>[,…]`** holds pages of the storybook beside the same pages of the mock,
  `Button=button,TextLink=link`. It prints what differs, part by part, by size, colors, borders and font, and puts both
  in one picture, the mock on the left.
  - `--mix phoenix2,xx`, `--width 1280,390`, `--engine chromium,webkit`
  - `--api` compares the settings
  - `--tree <your worktree>` takes stylesheets and scripts from there, so a change shows without a build
  - `--out <folder>` for the pictures, or `--no-pictures`
- **`tokens.js <address>`** compares every token the mock names, in all five mixes.
- **`stale.js <address> Name,Name [webkit|chromium] [1280,390]`** makes every word on those pages longer, then shorter,
  and names what keeps its old size.
- **`pictures.sh <mock page> [phoenix2|rise|rise-arcade|phoenix|xx]`**, run with `bash`, takes a picture of every
  example on a page of the mock, for a desktop and a phone.

## Before you push

- **`invent.js <a file or a folder> --check`** says whether a real score is in it: a diff, a project. Compare with the
  common ancestor of your branch and `main`, or lines `main` has gained show up as yours. Without `--check` it puts the
  invented ones in.
- **`same-pages.js <folder before> <folder after>`** says which of the site's own pages changed, from two dumps made
  with `throwaway/ZzDumpPages.cs`.
- **`same-menu.js <address> <folder with the old files> [chromium,webkit] [1280] [phoenix-2,xx]`** says whether any part
  of the site's menu looks or stands otherwise with your stylesheets and scripts. The old files are `git show
  <base>:ScoreTracker/ScoreTracker.Components/wwwroot/<file>`, one each. Under 960 pixels the menu is the phone's sheet,
  so give `1280,390` for both.
- **`ildiff/`** compares two builds of the site's assembly, to show that a change to the project left the site's own
  code as it was: `dotnet run --project tools/ComponentLibrary/ildiff -- <base.dll> <head.dll> <out file> [more head
  dlls]`.

## When a browser test fails

- **`pipeline.js <pull request> [part of a job's name] [letters of each message]`** prints each failed test of its
  checks with what it says. `pipeline.js --who <part of a test's name> [how many builds]` says in which builds that test
  failed, on any branch.
- **`one-core.ps1`** forces what fails only on a busy machine, on Windows. Its first lines say how.
- **`suite-tries/`** has 73 pages, some with a fault the suite has to name and some without one, for whoever changes a
  rule of the suite that opens every page. `suite-tries/how.txt` says how.
