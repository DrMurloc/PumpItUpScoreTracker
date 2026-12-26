# The languages, in the mock

For an epic, this is the last step of mocking: the owner has approved the English, and nothing is cut into tickets yet. A mock shows what a list of texts can't: where a word sits, what stands beside it, whether it fits. It costs no build, and every builder finds its words ready.

A run of one, or a round with only a few new texts, skips this. Its builder translates them as the last commit ([builder.md](builder.md)).

## You prepare it

1. **Copy the approved mock** to `<epic's folder>/languages/mock/`, and let the copy speak any language: every text goes through one look-up, its key the words players read, and numbers and dates are written the way the language writes them. The English must still look exactly as approved.
2. **Give every text a screen.** An empty board, one of something, signed out, an error, each game. What no screen shows, nobody checks.
3. **Say what the short ones mean,** a line each, and what every `{0}` holds. "About" is "approximately", "Plays" is a noun.

The first one, `piu-scores-leaderboards/languages/` in the notes, has the look-up, the checks and the step that copies the texts into the nine files, ready to reuse.

## One translator per language, all at once

> You put <feature> into <language>, the way somebody who plays Pump It Up there would say it. You work in the mock, not in code, and write only `<epic's folder>/languages/<locale>.json`.
>
> - **Read `docs/LOCALIZATION.md`,** "Every language" and your own. It wins over your taste.
> - **Settle your words first.** Look up how the site already says each one: the same thing has the same name on every page.
> - **Say what the English says,** no more and no less, in a sentence a player there would write. If one seems wrong, translate it as it stands and tell me.
> - **Look at every screen,** phone, unfolded phone and desktop, in the site's own font. What's cut off gets a shorter true word. If there's none, tell me.
> - **A word the site has already:** if it means something else here, this feature gets an entry of its own, `<Feature>: <text>`. If it's wrong wherever it's used, correct it. If players can live with it, leave it.
>
> Stop when you'd be happy to see it live. Report what doesn't fit, up to ten words a player might choose differently, and any English that isn't true.

## Then you

- **Read every line,** and look at the main screens in each language.
- **Settle what touches several languages:** the entries of their own, and any style that has to give a few pixels. Keep both few.
- **Take English that isn't true to the owner now,** while it's one line in a mock.
- **Give the owner the mock with a language menu.** They look at what they like, and nothing waits for it.
