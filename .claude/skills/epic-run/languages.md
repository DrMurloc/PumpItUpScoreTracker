# The languages

For an epic, this is the last step of mocking: the owner has approved the English, and nothing is cut into tickets yet. Every builder then finds its words ready. How they look is checked once, on the finished pages, in the final review ([review.md](review.md)).

A run of one, or a round with only a few new texts, skips this. Its builder translates them as the last commit ([builder.md](builder.md)).

## You prepare it

1. **List every text** in the approved mock, in the order it stands on the page: the words players read, the screen it's on, and whether it's a button, a heading, a label or a sentence. The ones the mock doesn't show count too: an empty board, one of something, signed out, an error, each game.
2. **Say what the short ones mean,** a line each, and what every `{0}` holds. "About" is "approximately", "Plays" is a noun.

The first one, `piu-scores-leaderboards/languages/` in the notes, has the word checks and the step that copies the texts into the nine files, ready to reuse.

## One translator per language, all at once

> You put <feature> into <language>, the way somebody who plays Pump It Up there would say it. You work from the list of texts, not in code, and write only `<epic's folder>/languages/<locale>.json`. To see where a text sits, read the approved mock's file: <path>.
>
> - **Read `docs/LOCALIZATION.md`,** "Every language" and your own. It wins over your taste.
> - **Settle your words first.** Look up how the site already says each one: the same thing has the same name on every page.
> - **Say what the English says,** no more and no less, in a sentence a player there would write. If one seems wrong, translate it as it stands and tell me.
> - **Keep each text about as long as the English,** as well as you can, above all on buttons, headings and labels. A Korean or Japanese character counts as two. Never bend the language for it.
> - **Don't open pages or take screenshots.** The final review looks at the finished pages in your language.
> - **A word the site has already:** if it means something else here, this feature gets an entry of its own, `<Feature>: <text>`. If it's wrong wherever it's used, correct it. If players can live with it, leave it.
>
> Stop when you'd be happy to see it live. Report the texts that stay clearly longer than the English, up to ten words a player might choose differently, and any English that isn't true.

## Then you

- **Read every line.**
- **Save the long texts** the translators reported, as `<epic's folder>/languages/long.md`. The final review starts with them.
- **Settle what touches several languages:** the entries of their own. Keep them few.
- **Take English that isn't true to the owner now,** while it's one line in a mock.
