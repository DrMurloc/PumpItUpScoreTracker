# ComponentLibrary

What helps while a part of the component library is built from its mock: bringing its styles over, holding its page beside the mock's, and making sure nothing private comes along.

Nothing has to be installed. The scripts run on the Node that comes with Playwright's package, so restore the solution once, and Playwright's browsers have to be there as for the browser tests:

```sh
bash tools/ComponentLibrary/node.sh tools/ComponentLibrary/<script>.js
```

**Two things aren't in this repo.** Both lie in the epic's folder, `notes/epics/component-library`, beside the checkout. With `COMPONENT_LIBRARY=<folder>` it can be anywhere else.

- **The mock,** `mock/`. Serve it from that folder with `dotnet run serve.cs`, at `http://localhost:8123`.
- **`invented.json`,** the list of which invented score stands for which real one. It's private, and `invent.js` says so when it's missing.

## While you build

| Tool | What it does |
|---|---|
| `bring.js press.css` | Brings a stylesheet of the mock into the library, and says which colors in it still need a token. A script is brought by hand |
| `compare.js <address> Button=button` | Holds a page of the storybook beside the same page of the mock: says what differs, and puts both in one picture |
| `tokens.js <address>` | Compares every color and size the mock names, in all five mixes |
| `stale.js <address> Button` | Finds what keeps its old size when its words change in place |
| `pictures.sh button` | A picture of every example on a page of the mock, for a desktop and a phone |
| `throwaway/ZzServe.cs` | Serves the storybook alone, for the address the others ask for. `throwaway/how.txt` says how |

## Before you push

| Tool | What it does |
|---|---|
| `invent.js <a diff> --check` | Says whether a real score is in it |
| `same-pages.js <before> <after>` | Which of the site's own pages changed, from two dumps made with `throwaway/ZzDumpPages.cs` |
| `same-menu.js <address> <old files>` | Whether the site's menu looks or stands otherwise with your styles |
| `ildiff/` | Compares two builds of the site's assembly, to show that a change to the project left the site's own code as it was: `dotnet run --project tools/ComponentLibrary/ildiff -- <base.dll> <head.dll> <out file>` |

## When a browser test fails

| Tool | What it does |
|---|---|
| `pipeline.js <pull request>` | Each failed test of its checks with what it says, and with `--who <test>` where else it failed |
| `one-core.ps1` | Forces what fails only on a busy machine. Windows only |
| `suite-tries/` | 73 pages, some with a fault the suite has to name and some without one, for whoever changes a rule of the suite that opens every page |

Each file says at its top what else it takes.
