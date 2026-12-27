# Stages 1 to 3: before the run

Whatever is found out here can't surprise the run. Ask in the chat, numbered, each with a recommendation, and write the answer in `epic.md` when it comes.

## 1. Product scoping

What are we building, for whom, and what changes for them? It's never skipped; for a small fix it's one message.

- **Ideas,** when there's only a direction: two or three real ones, with what each gives up.
- **Today:** how it works now and what the data says, from the site, the specs and the local copy of production.
- **Mocks,** when players would notice the change; not for wording, color or spacing. One working HTML page in the site's own look, revised in place. Every mock is designed for, and shown at, three sizes: a phone (390 by 844), an unfolded phone (the squarish Galaxy Z Fold7, 750 by 740) and a desktop. Show it and stop. New fields are a list: name, what it holds, its values. An API answer or a Discord post is mocked as text. Save the approved one in the epic's folder: builders work from that file, and its words are final.
- **Languages,** for an epic, as the last step of mocking: once the English is approved, a translator for each language writes the texts, about as long as the English ([languages.md](languages.md)). They wait in the epic's folder until the last ticket. How they look is checked once, on the finished pages. A run of one leaves them to its builder.
- **Feature details:** the cases a picture can't show, numbered, each one something a person could check.

`epic.md` holds the goal in a sentence, what's in, what's out, the details, the decisions and the mocks.

## 2. Architecture

How does it fit what's here? Read the code it changes, `docs/ARCHITECTURE.md` and `CLAUDE.md`.

- **Recommend an ADR** for a new technology, a new project, a new link between verticals, or a big new feature: `docs/adr/ADR-NNN-<slug>.md`, about a page. It waits in the epic's folder, and the first ticket commits it. It guides this work only, and is never cited as a standing rule. Anything smaller gets a few lines in `epic.md`.
- **Settle, either way:** what's shared and what's copied on purpose; new tables and who owns them; how each part stays hidden, Discord, webhooks, API answers and jobs included; every change to stored data, and how to undo it.
- **Try the risky unknowns now:** a piugame page nobody has read, the shape of real rows, what a library does. A builder may still check something small mid-run, but the important ones are settled here.
- **Use the words** `docs/DOMAIN.md` has. A new one is a question.
- `docs/ARCHITECTURE.md`, the architecture part of `CLAUDE.md` and the UX guidelines change only if the owner says yes to the exact words.

## 3. Epic shape

Cut it into tickets. Each one works, merges alone and fits one builder. Order them by what they build on, riskiest first.

**New components come before all of them,** in a ticket of their own, so any other page that needs one gets it sooner. Look up every part the mock uses in `ScoreTracker.Components` and in the open tickets: what neither has goes into that first ticket, with its storybook page, and no page ticket makes one.

**The languages come after all of them:** the last ticket brings the whole run's into the code, and says so under "Done when". The first one lists the epic's new folders in `WaitingForLanguages` ([languages.md](languages.md), "Into the code, once").

> **T3 - what it gives a player**
> **Ask:** one or two sentences.
> **Done when:** numbered lines you can see or test.
> **Mock:** which file, which part.
> **Specs:** the requirements it brings in.
> **Goes in:** verticals, tables, what it reuses.
> **Hidden by:** the toggle, and where; or "a live fix".
> **Builds on:** T2. **Leaves out:** what someone might expect and won't get.

**Write the specs now,** from the mocks and the details, the way `docs/SPECS.md` says: every requirement the epic adds, changes or removes, ready to commit, sorted by the ticket that builds it. They wait in the epic's folder, and each ticket's pull request carries its own part, so `main` never describes something that isn't there. Each part passes the spec checks by itself: it names no requirement a later ticket brings. The owner reads them with the tickets.

**Save sample rows** when the run will be in the cloud, which has no copy of production: `sample.sql`, in the epic's folder. It goes on top of the base rows every cloud machine gets, which already hold songs, charts, and players with their scores: the README in Drive's "Cloud base" folder lists them. Bring only what the tickets need and the base lacks. Take its shape from the local copy: a few rows for every case a ticket names, the odd ones too (an empty field, an old mix, a player with nothing). A song it adds keeps its jacket's real address: without a picture, a chart card looks broken when it isn't. The people are made up: no real name, tag, email, token or login. Load it once into an empty, migrated database, after the base, to see that it goes in. Then put the whole folder in Drive, the mock's own files included: nothing else on this computer reaches the cloud.

**What could stop this run?** Settle each one, or cut the ticket that needs it:

1. a choice only the owner can make;
2. something someone else holds: a key, an account, a picture, an answer;
3. an unknown nobody has tried, or a local copy of production that's too old to show it or not running, or a case the sample rows don't hold;
4. a change to stored data that can't be undone;
5. money to spend, or a post to send: the budget, and where;
6. any touch of production;
7. something that can't hide behind the toggle;
8. a new project, package or link between verticals the ADR doesn't cover;
9. other open work in the same files, or too little of the weekly limit left.

Show the tickets as a table, then ask for "send it".
