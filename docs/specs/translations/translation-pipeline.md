---
prefix: XLATE
claims:
  routes: [/Admin/Translations]
  jobs: [submit-translation-batches, collect-translation-batches]
  events: [TextTranslatedEvent, TextTranslationFailedEvent]
---
# Translation pipeline - nightly batches, the spend ceiling and the Translations page

## Purpose

PIU Scores translates the text players write for each other - today, chart comments - so that readers of another
language can follow it. A text waits in a queue, goes to a language-model provider in nightly batches, first into
English and then from English into the other languages, and is collected hourly once the provider has finished; a
spend ceiling and a nightly count hold what each night sends, and without an API key the pipeline is parked and spends
nothing. The maintainer watches the queue and the spend on `/Admin/Translations`, runs a night's work early, retries
failed texts and re-translates everything after a change. The provider's own behavior is not described here. Which
comments are queued, and how a comment shows its translations to a reader, belong to the comment translation spec
(see CXLATE-001 and CXLATE-007); what counts as a link, and how links become markers and come back, belong to the
comment links spec (see CLINK-002 and CLINK-009).

## Requirements

### Requirement: XLATE-001 What the pipeline translates, and into which languages
Where the translation pipeline has its API key (`ClaudeApi:ApiKey`), public and community comments, private
communities included, MUST be sent to a language-model provider with their links replaced by markers; personal notes
MUST NOT be. Each text MUST be translated through English in two stages into at most the translations in the table,
and MUST NOT be translated into the language the first stage finds it written in, the region ignored; a text the first
stage finds in no language MUST get all five.

| Translation | Made by | Left out when the first stage finds the text in |
|---|---|---|
| en-US | the first stage, which detects the text's language and writes it in English | English |
| es-ES | the second stage, from the first stage's English | Spanish |
| fr-FR | the second stage, from the first stage's English | French |
| ko-KR | the second stage, from the first stage's English | Korean |
| pt-BR | the second stage, from the first stage's English | Portuguese |

#### Scenario: a Korean comment
- **GIVEN** PlayerOne's comment on a chart is written in Korean, and every translation passes the marker check
- **WHEN** its translation is collected
- **THEN** it has en-US, es-ES, fr-FR and pt-BR translations
- **AND** no ko-KR translation

#### Scenario: a Mexican Spanish comment
- **GIVEN** PlayerTwo's comment is written in Mexican Spanish, and every translation passes the marker check
- **WHEN** its translation is collected
- **THEN** it has en-US, fr-FR, ko-KR and pt-BR translations
- **AND** no es-ES translation

### Requirement: XLATE-002 Without an API key the pipeline is parked
Where the translation pipeline has no API key (`ClaudeApi:ApiKey` absent, empty or only spaces),
`submit-translation-batches` and `collect-translation-batches` MUST NOT send anything to the provider or read anything
from it: texts MUST still be queued and MUST wait, and batches already sent MUST stay open, unread, until the key is
back. The key and the `Translations` settings MUST be read when the site starts, so a change to any of them MUST take
effect from the next startup.

#### Scenario: a night with no key
- **GIVEN** no API key is set, and twelve comments are waiting
- **WHEN** `submit-translation-batches` runs
- **THEN** nothing is sent to the provider
- **AND** the twelve comments are still waiting

#### Scenario: a key removed with a batch out
- **GIVEN** a batch was sent last night, and the site has since restarted without the API key
- **WHEN** `collect-translation-batches` runs
- **THEN** the batch is not read
- **AND** it is still open

### Requirement: XLATE-003 One queue entry per text, replaced when the text changes
The queue MUST hold at most one entry per text, under the key its owner queued it with, and MUST keep it, whatever
its stage, until its owner discards it. Queuing a text that already has an entry MUST replace its words and start it
over from the first stage, whatever stage it had reached - waiting, in a batch, first stage done, Translated or
Failed - so the pipeline translates what the text says now, and a result that comes back for the words it replaced
MUST be ignored (see XLATE-008). A text longer than 1,000 characters, markers included, MUST NOT be queued and MUST
NOT be announced, and any entry already held under its key MUST stay as it was. A text its owner asks the pipeline to
discard (for a comment, see CXLATE-006) MUST lose its entry, whatever stage it had reached, so no later submit sends
it.

#### Scenario: an edit while the first stage is out
- **GIVEN** PlayerOne's comment was sent in last night's batch
- **AND** PlayerOne edits it before the batch is collected
- **WHEN** the batch is collected
- **THEN** the result for the old words is ignored
- **AND** the edited words are waiting

#### Scenario: a text too long to queue
- **GIVEN** a text of 1,200 characters, markers included, under a key the queue holds no entry for
- **WHEN** its owner queues it
- **THEN** the queue holds no entry for it
- **AND** no `TextTranslatedEvent` or `TextTranslationFailedEvent` is ever published for it

### Requirement: XLATE-004 The nightly submit, and why a text takes two nights
Where recurring jobs are not parked (`PreventRecurringJobs`), `submit-translation-batches` MUST run every day at
09:00 UTC. Where the translation pipeline has its API key (`ClaudeApi:ApiKey`), each run MUST first send texts whose
first stage is done on to the second stage, and then send waiting texts into the first stage, each stage as a batch of
its own and within the limits of XLATE-005 and XLATE-006. A text's first stage is collected after the submit that sent
it, so its second stage MUST go out on a later submit: the next night's at the earliest, unless Drain now runs one
sooner (see XLATE-016).

#### Scenario: a comment posted on Monday
- **GIVEN** recurring jobs are not parked, the API key is set, and a comment was posted at 14:00 UTC on 2026-11-23
- **AND** its first stage went out at 09:00 UTC on 2026-11-24 and was collected at 09:30 UTC
- **WHEN** `submit-translation-batches` runs at 09:00 UTC on 2026-11-25
- **THEN** the comment is sent to the second stage

### Requirement: XLATE-005 A spend ceiling and a nightly count hold the submit
Where the translation pipeline has its API key (`ClaudeApi:ApiKey`) and recurring jobs are not parked
(`PreventRecurringJobs`), comments MUST be translated in nightly batches under a spend ceiling, and a comment MUST
show in its original language until its batch is collected. A submit MUST send into the first stage only as many
waiting texts as the spend ceiling leaves room for, and none once the ceiling is reached, and MUST send into each stage
at most a set number of texts, the nightly count. A text whose first stage is done MUST go on to its second stage even
when the ceiling is reached.

#### Scenario: the ceiling is reached
- **GIVEN** the spend ceiling is reached, and three comments are waiting while one has its first stage done
- **WHEN** `submit-translation-batches` runs
- **THEN** the comment whose first stage is done is sent to the second stage
- **AND** the three waiting comments stay waiting

### Requirement: XLATE-006 A waiting text waits out a day since its last batch
A submit MUST NOT send a waiting text into the first stage when the submit that last sent it, at either stage,
started 24 hours or less before this one, however often the text was replaced in between; it MUST wait for a later
submit. A text whose first stage is done MUST go on to its second stage however recently it was sent.

#### Scenario: an edit the same morning
- **GIVEN** PlayerOne's comment entered a batch at 09:00 UTC on 2026-11-24, and PlayerOne edits it at 10:00 UTC
- **WHEN** Drain now runs a submit at 18:00 UTC on 2026-11-24
- **THEN** the edited comment is not sent
- **AND** it is still waiting

### Requirement: XLATE-007 The hourly collect
Where recurring jobs are not parked (`PreventRecurringJobs`), `collect-translation-batches` MUST run every hour at 30
minutes past, in UTC. Where the translation pipeline has its API key (`ClaudeApi:ApiKey`), each run MUST ask the
provider about every open batch; a batch the provider has not finished MUST be left open for a later collect, and a
finished one MUST have every result read (see XLATE-008 and XLATE-009), MUST be recorded as collected, and MUST record
what it cost (see XLATE-014).

#### Scenario: a batch still running
- **GIVEN** a batch went out at 09:00 UTC and the provider has not finished it
- **WHEN** `collect-translation-batches` runs at 09:30 UTC
- **THEN** the batch stays open
- **AND** none of its texts changes

### Requirement: XLATE-008 Reading a first-stage result
Each result of a finished first-stage batch MUST be matched by its custom id to its text, and read as the table says;
one text's failure MUST NOT fail any other text in the batch.

| Provider result | What becomes of the text |
|---|---|
| a custom id matching no text still in this batch | ignored (see XLATE-003); its cost still counts (see XLATE-014) |
| no result for a text of the batch | the text stays in its stage, with no open batch left to collect it |
| not succeeded (errored, canceled or expired) | Failed: "the model returned" and the result's type |
| succeeded, but stopped as a refusal | Failed: "the model returned refusal" |
| succeeded: its text blocks, joined in order | read as the JSON below |
| text that is not JSON | Failed, with a reason that begins "The pivot response was not JSON." |
| a field of the wrong kind: `entities` not a list, `formality_marked` not true or false, a text field not text | Failed, with the reader's own message |
| a text field given as null | read as empty |
| `source_language`, `english`, `register`, `formality_marked`, `tone`, `entities` (each with `surface`, `canonical`, `kind`) | all required; one missing fails the text, naming the field: "The pivot response has no 'tone'." |
| `english` failing the marker check (see XLATE-010) | Failed: "the pivot" and what the check found |
| everything present, `english` passing | first stage done: `source_language` kept as the text's language, the whole JSON kept for the second stage |

#### Scenario: a pivot that lost a link
- **GIVEN** PlayerOne's comment holds one link marker
- **AND** its first-stage result's `english` holds none
- **WHEN** the batch is collected
- **THEN** the comment is Failed with "the pivot carried 0 markers where the source has 1"
- **AND** it is not sent to the second stage

### Requirement: XLATE-009 Reading a second-stage result
A second-stage request MUST carry the first stage's result - its English, the language it detected, the register,
formality and tone it read and the names it listed - and not the queued text itself, and MUST ask for every
translation XLATE-001 leaves in except en-US, and for no other. Each result of a finished second-stage batch MUST be
matched, refused and read as the first eight rows of XLATE-008 say, "fan-out" standing for "pivot" in the reasons, and
its JSON read as the table says.

| Second-stage result | On the text's translations |
|---|---|
| `translations`, each entry's `locale` and `text` | one translation per entry; a missing field fails the text |
| a `locale` that is not one asked for, in its exact letter case | dropped |
| the same `locale` twice | the last one kept |
| a translation failing the marker check (see XLATE-010) | that translation dropped, the others kept |
| (none) | en-US is the first stage's `english`, unless the text is written in English |
| no translation left, which only an English text can reach | Failed: "every rendering failed the marker check" |
| at least one translation left | Translated, and `TextTranslatedEvent` is published (see XLATE-011) |

#### Scenario: one translation adds a link
- **GIVEN** PlayerTwo's comment is written in Korean and holds no link
- **AND** its second-stage fr-FR translation holds "https://example.com", while its es-ES and pt-BR translations pass the marker check
- **WHEN** the batch is collected
- **THEN** the comment is Translated with en-US, es-ES and pt-BR translations
- **AND** no fr-FR translation

### Requirement: XLATE-010 A translation keeps the text's markers, and adds no link
The first stage's English and each second-stage translation MUST pass the marker check before either is kept, and the
check MUST go down the table, the first row that applies deciding, whatever order the markers come in. A marker is ⟦,
any number of ·, a number, then ⟧, and every one in the queued text counts, one the author typed included; link-shaped
text is "http://", "https://" or "www.", in any letter case.

| The translation | Marker check |
|---|---|
| holds a different number of markers from the queued text | fails: "carried {N} markers where the source has {M}" |
| holds as many, but lacks one of the text's markers | fails: "lost marker" and the first of the text's markers it lacks |
| holds every one of the text's markers and as many in all, but some marker a different number of times from the text | fails: "repeated marker" and the first such marker in the translation |
| holds link-shaped text, where the queued text holds none | fails: "contains link-shaped text the source does not" |
| none of the above | passes |

#### Scenario: markers reordered by the grammar
- **GIVEN** PlayerOne's comment holds two link markers
- **AND** a translation carries both, in the other order
- **WHEN** the translation is checked
- **THEN** it passes the marker check

### Requirement: XLATE-011 TextTranslatedEvent carries the translations
When a text is Translated, `TextTranslatedEvent` MUST be published with the fields in the table, and nothing else.

| `TextTranslatedEvent` field | What it holds |
|---|---|
| `SourceKey` | the key the text was queued under, unchanged |
| `SourceText` | the queued words these translations were made from, markers in place |
| `SourceLanguage` | the language the first stage detected |
| `Translations` | each kept translation by its locale, markers still in place; no entry for a locale left out (see XLATE-001) or dropped (see XLATE-009) |
| `TranslatedBy` | the two stages' models and the path: "<first-stage model>+<second-stage model> via en-US pivot" |

#### Scenario: an English comment
- **GIVEN** PlayerOne's comment is written in English, and all four of its second-stage translations pass the marker check
- **WHEN** it is Translated
- **THEN** `TextTranslatedEvent` holds es-ES, fr-FR, ko-KR and pt-BR translations
- **AND** no en-US translation

### Requirement: XLATE-012 A failed text is announced and kept with its reason
Every way a text becomes Failed MUST publish `TextTranslationFailedEvent` with the text's `SourceKey` and nothing else,
and MUST keep the reason, cut to its first 400 characters. A Failed text MUST stay Failed, reason and all, until it is
queued again or retried (see XLATE-017), or discarded (see XLATE-003); Re-translate everything MUST NOT touch it.

#### Scenario: an errored item
- **GIVEN** PlayerOne's comment is in a batch whose result for it is errored
- **WHEN** the batch is collected
- **THEN** the comment is Failed with "the model returned" and the result's type
- **AND** `TextTranslationFailedEvent` is published with the comment's key

### Requirement: XLATE-013 What the provider is sent, and a run that fails
Each queued text MUST go to the provider as one request per stage, under an id of its own rather than its key, with
the stage's instructions and the required response shape kept apart from the message: the first stage's message MUST
be the queued text alone, for the model `Translations:PivotModelId` names, and the second stage's the first stage's
result alone (see XLATE-009), for the model `Translations:FanOutModelId` names. A submit the provider refuses MUST
leave that stage's texts where they were, to go on a later submit, and when the refused batch is the second stage's
the run MUST send nothing into the first stage either. A collect that fails before it has read a batch to the end MUST
leave that batch, and every batch it had not reached, open for a later collect. A run cut short by a restart MUST NOT
be picked up again: what it had not moved MUST wait for a later run, and a batch the provider had accepted before the
run recorded it MUST NOT ever be collected, its texts going again on a later submit.

#### Scenario: the provider refuses a submit
- **GIVEN** five comments are waiting and none has its first stage done, and the provider refuses tonight's batch
- **WHEN** `submit-translation-batches` runs
- **THEN** the five comments are still waiting
- **AND** no batch is recorded

### Requirement: XLATE-014 Spend is what the collected batches recorded
A batch's cost MUST be recorded once, when it is collected, from the usage of every result that came back with text,
results that were ignored included (see XLATE-008): input tokens at `Translations:InputPerMillionUsd` a million, cache
reads at a tenth of that and cache writes at a quarter more, and output tokens at `Translations:OutputPerMillionUsd` a
million. A result that did not succeed, or was refused, MUST add nothing. Every batch's record MUST be kept, and the
spend the Translations page shows MUST be made of these recorded costs, never of prices read again later.

#### Scenario: a result paid for but ignored
- **GIVEN** a batch holds PlayerOne's comment, which was edited while the batch was out
- **WHEN** the batch is collected
- **THEN** the result's usage is in the batch's recorded cost
- **AND** the comment is not changed by it

### Requirement: XLATE-015 The Translations page shows where the pipeline stands
`/Admin/Translations`, titled "Translations" with a breadcrumb back to `/Admin`, MUST be for the maintainer alone (see
NAV-017), and MUST show what the tables say, read afresh when the page opens and again on Refresh, after Drain now,
after Retry failed and after a confirmed re-translation. While the pipeline has no API key it MUST lead with "The
pipeline is parked: no Claude API key is configured. Queued comments wait; nothing is spent." The page's figures,
Retry failed and Re-translate everything MUST be refused to anyone but the maintainer, wherever they are asked for,
and a failure reading the figures or carrying out an action MUST bring up the error bar (see PAGE-008).

| Part | What it shows |
|---|---|
| Waiting | texts waiting for the first stage, those XLATE-006 holds back included, and "oldest {0}" with how long ago the earliest of them was first queued, while any wait |
| In flight | texts in a batch at either stage plus texts whose first stage is done, and "{0} mid-pipeline" with how many have their first stage done |
| Translated | texts translated |
| Failed | texts failed |
| the spend panel | a bar of the spent and committed amounts against the ceiling, full and in the error color once they reach it, a ceiling of zero or less leaving it empty, and "{0} spent, {1} committed in flight, against a {2} ceiling.", each amount in dollars to the cent |
| below the bar | "Up to {0} new texts a night. The ceiling is a fuse, not a budget — if it parks the pipeline, find the bug before raising it." and "Last submitted {0} · last collected {1}", each "Never" until it has happened |

| How long ago | Reads |
|---|---|
| under 2 minutes | "just now" |
| under 2 hours | "{0} min ago", in whole minutes, rounded down |
| under 2 days | "{0} h ago", in whole hours, rounded down |
| 2 days or more | "{0} d ago", in whole days, rounded down |

#### Scenario: a parked pipeline
- **GIVEN** no API key is set, and the maintainer is signed in
- **WHEN** they open `/Admin/Translations`
- **THEN** the page leads with "The pipeline is parked: no Claude API key is configured. Queued comments wait; nothing is spent."

### Requirement: XLATE-016 Drain now runs the night's work early
Drain now MUST start the work of `submit-translation-batches` and of `collect-translation-batches` at once, the collect
not waiting for the submit, exactly as their scheduled runs would do it, whether or not recurring jobs are parked
(`PreventRecurringJobs`), with the spend ceiling, the nightly count and XLATE-006 applying as they do every night, and
MUST say "Submit and collect are running. Batches can take up to an hour."; it MUST NOT wait for that work, and MUST
read the page's figures again at once. The page MUST offer Drain now only while the pipeline has its API key
(`ClaudeApi:ApiKey`) and none of Drain now, Retry failed and a confirmed re-translation is running.

#### Scenario: catching up after a key is set
- **GIVEN** the API key is set, and twelve comments are waiting
- **WHEN** the maintainer chooses Drain now
- **THEN** a submit runs as the nightly one would
- **AND** the page says "Submit and collect are running. Batches can take up to an hour."

### Requirement: XLATE-017 Retry failed queues every failed text again
While any text is Failed the page MUST list "Recent failures", the ten most recently failed, newest first, each with
its key, its reason and when it failed (see XLATE-015), beside Retry failed. Retry failed MUST queue every Failed text
again from the first stage, each still waiting out XLATE-006, and say "{0} texts re-queued. They spend against the
ceiling on the coming nights." with how many.

#### Scenario: retrying two failures
- **GIVEN** two comments are Failed
- **WHEN** the maintainer chooses Retry failed
- **THEN** both comments are waiting again
- **AND** the page says "2 texts re-queued. They spend against the ceiling on the coming nights."

### Requirement: XLATE-018 Re-translating everything is quoted first
Re-translate everything MUST first quote what it would re-queue as "Re-queue {0} texts, about {1} — confirm", the
count of Translated texts and that count priced at the per-text estimate (`Translations:EstimatedCostPerTextUsd`) in
dollars to the cent, beside Cancel, and MUST queue nothing until that quote is chosen; with nothing Translated it MUST
say "Nothing is translated yet, so there is nothing to re-translate." and quote nothing. Confirming MUST queue every
Translated text again from the first stage, each still waiting out XLATE-006, MUST announce nothing, so each text's
owner keeps its current translations until new ones are published, and MUST say "{0} texts re-queued. They spend
against the ceiling on the coming nights."; Cancel or Refresh MUST put Re-translate everything back without queuing
anything. Re-translate everything MUST be the only way every Translated text is queued again.

#### Scenario: the quote
- **GIVEN** 40 comments are Translated
- **WHEN** the maintainer chooses Re-translate everything
- **THEN** the page offers "Re-queue 40 texts, about" and the priced amount, "— confirm"
- **AND** no comment is queued yet
