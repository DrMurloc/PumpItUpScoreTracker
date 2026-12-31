---
prefix: CLINK
---
# Links in comments - what links, which sites are trusted, and the warning

## Purpose

A chart comment, a reply and a personal note are plain text: line breaks survive, nothing else is formatted, and a web
address the author types becomes a link. This spec says what counts as a link, which tracking parameters are taken off
a link when the text is saved, and which sites PIU Scores trusts. A link to a trusted site opens straight away; a link
to any other site is marked, and clicking it shows a warning naming the site before anything opens, because PIU Scores
knows nothing about that site and the author chose the link's address. The sites a link can lead to - YouTube, Reddit,
Pumpout, the official PIU site, PIU Center and the community tools - are other systems whose behavior is not described
here. Who may read and post comments, and how long a comment may be, are the chart comments spec's (see COMMENT-002,
COMMENT-009); how a comment is shown in a reader's language is CXLATE-007's, and how comments are moderated is the
comment moderation spec's.

## Requirements

### Requirement: CLINK-001 A comment is plain text
A comment, a reply, a personal note and an edit to any of them MUST be saved as plain text in the form below, and
when shown MUST keep its line breaks and MUST NOT interpret any other formatting: markdown, a heading mark, a bullet,
backticks or a `[label](address)` pair show exactly as typed, the address in such a pair linked like any other (see
CLINK-002).

| Text as typed | Saved as |
|---|---|
| a Windows or old Mac line ending | one line break |
| spaces at the end of a line | dropped |
| two or more blank lines in a row | one blank line |
| blank lines and spaces at the start or end of the text | dropped |

#### Scenario: a run of blank lines
- **GIVEN** PlayerOne types "one", six line breaks, then "two" in a comment on Baroque Virus S20
- **WHEN** PlayerOne posts the comment
- **THEN** the comment shows "one", one blank line, then "two"

#### Scenario: markdown is shown as typed
- **GIVEN** PlayerTwo's comment reads "**drill** at 2:01"
- **WHEN** a reader opens the chart's comments
- **THEN** the comment reads "**drill** at 2:01", asterisks included, with no bold text

### Requirement: CLINK-002 What counts as a link
A link in a comment MUST be a run of text that starts with `http://` or `https://`, in any letter case, and runs to
the next whitespace, `<`, `>` or `"`, trimmed as below; the trimmed run MUST become a link only when it reads as a
complete `http` or `https` web address, and otherwise MUST stay plain text. A link MUST show its address exactly as it
is saved. Text that does not start that way MUST NOT become a link: another scheme (`javascript:`, `data:`, `file:`), a
relative path or an address typed without `http://` or `https://` stays plain text. This one rule decides what a link
is everywhere a comment's links are read: when the comment is shown, when its trackers are taken off (see CLINK-003)
and when it is translated (see CLINK-009).

| At the end of the run, looked at again after each one is left out | Is |
|---|---|
| `.` `,` `;` `:` `!` `?` `'` | left out of the link, and shown as text after it |
| `)` when the run holds more `)` than `(` | left out of the link |
| `)` closing a `(` the run opened | kept in the link |

#### Scenario: a sentence ends with a link
- **GIVEN** PlayerThree's comment reads "Watch https://example.com/run."
- **WHEN** a reader opens the chart's comments
- **THEN** the link is "https://example.com/run" and the full stop shows as text after it

#### Scenario: a script address
- **GIVEN** PlayerFour's comment reads "javascript:alert(1)"
- **WHEN** a reader opens the chart's comments
- **THEN** the comment shows that text with no link in it

### Requirement: CLINK-003 Tracking parameters are taken off a link when it is saved
Posting, replying, saving a note and editing MUST remove each tracking parameter below from every link in the text,
in any letter case, keeping every other parameter in its order and keeping the part after `#`; a link left with no
parameters MUST lose its `?`. The text MUST be saved with the cleaned links, so the author sees them when they edit,
and the length limit counts the cleaned text (see COMMENT-009). Showing a comment MUST NOT rewrite its saved text.

| Parameter | Removed from |
|---|---|
| any parameter whose name starts with `utm_` | every link |
| `fbclid`, `gclid`, `dclid`, `msclkid`, `twclid`, `ttclid`, `igshid`, `yclid` | every link |
| `mc_cid`, `mc_eid` | every link |
| `si` | YouTube links only, on either YouTube address or its subdomains |

#### Scenario: a YouTube share link keeps its timestamp
- **GIVEN** PlayerFive writes a YouTube share link whose parameters read `?si=xyz&t=95`
- **WHEN** PlayerFive posts the comment
- **THEN** the link is saved with `?t=95` as its parameters

#### Scenario: a parameter not on the list stays
- **GIVEN** PlayerSix writes "https://example.com/p?ref=nav&size=20"
- **WHEN** PlayerSix posts the comment
- **THEN** the link is saved as "https://example.com/p?ref=nav&size=20"

### Requirement: CLINK-004 The trusted sites
A link MUST be trusted exactly when its site is one of those below, matched on the link's host alone: its scheme, port
and path do not matter, letter case is ignored and a trailing `.` on the host is ignored. For each service in the
table, the host MUST be the service's own address or a subdomain of it; a host that only ends in the same letters, or
that puts the service's address in front of another domain, MUST NOT be trusted. A listed community tool MUST be
trusted on the exact host of its link only, never on a subdomain or the domain above it (see CLINK-005).

| Site | Trusted hosts |
|---|---|
| PIU Scores | the site's own address and its subdomains |
| YouTube | the YouTube address and its short-link address, and their subdomains |
| Reddit | the Reddit address and its short-link address, and their subdomains |
| Pumpout | the Pumpout chart archive's own address and its subdomains, but not the domain it sits under |
| the official PIU site | its address and its subdomains |
| PIU Center | its address and its subdomains |
| a listed community tool | the exact host of the tool's link |

#### Scenario: a lookalike host
- **GIVEN** PlayerSeven's comment links to a host that is the YouTube address followed by `.example.net`
- **WHEN** a reader opens the chart's comments
- **THEN** the link is not trusted

#### Scenario: a tool's neighbor
- **GIVEN** a listed tool's link is on `tools.example.com`, and PlayerEight's comment links to `https://other.example.com/piu`
- **WHEN** a reader opens the chart's comments
- **THEN** the link is not trusted

### Requirement: CLINK-005 Which community tools' links are trusted
The tools whose links are trusted MUST be the tools listed in the Community Tools directory (see TOOLDIR-004), mapped as
below. The list MUST be read afresh once it is 10 minutes old, so a tool newly listed is trusted, and a tool that
leaves the directory (see REVIEW-008) stops being trusted, up to 10 minutes later.

| A directory tool's link | Becomes |
|---|---|
| a complete `http` or `https` address | its host, trusted exactly |
| blank or missing | nothing |
| any other scheme, or not a complete address | nothing |

#### Scenario: a tool is approved
- **GIVEN** a tool at `https://planner.example.com/` was approved and listed five minutes after the list was last read
- **WHEN** a reader opens a comment linking to `https://planner.example.com/sets` eleven minutes after that read
- **THEN** the link is trusted

### Requirement: CLINK-006 A trusted link opens straight away
Clicking a trusted link MUST open it in a new tab with no warning, and every comment link, trusted or not, MUST be
marked `rel="noopener noreferrer nofollow ugc"`.

#### Scenario: a video link
- **GIVEN** PlayerNine's comment links to a YouTube video
- **WHEN** a reader clicks the link
- **THEN** the video opens in a new tab with no warning

### Requirement: CLINK-007 A link PIU Scores does not trust is marked and warns before it opens
A link PIU Scores does not trust MUST be marked and MUST respond to a click as the table says for each surface, and
clicking it, with the middle button too, MUST NOT open the site. The warning MUST name the link's parsed host, never the
link's text, and MUST read "This link goes to a site I don't know anything about:", the host, then "Make sure you trust
it before you go.", with two buttons: "Stay here" closes the warning and opens nothing, and "Open anyway" opens the link
in a new tab and closes the warning. Clicking another such link while the warning shows MUST make the warning name that
link's host.

| Surface | Marked | Clicking it |
|---|---|---|
| the Comments tab of the chart details dialog | yes, with a caution sign before it | shows the warning in the comment, under its words; Escape closes it too |
| the step chart's comment panel | yes, with a "⚠" after it | shows the warning at the top of the panel |
| Reported comments (`/Admin/Comments`) | no, it shows like any other link | opens nothing and shows no warning |

#### Scenario: an unknown site
- **GIVEN** PlayerTen's comment links to `https://stepcharts.example.net/x`
- **WHEN** a reader clicks the link in the chart details dialog's Comments tab
- **THEN** no tab opens, and the warning in the comment names `stepcharts.example.net`

#### Scenario: opening anyway
- **GIVEN** the warning names `stepcharts.example.net`
- **WHEN** the reader presses "Open anyway"
- **THEN** `https://stepcharts.example.net/x` opens in a new tab
- **AND** the warning closes

### Requirement: CLINK-008 Trust is decided each time comments are read
A link's trust MUST be decided from the trusted sites as they stand each time comments are read (see CLINK-004, the
tools' list as CLINK-005 keeps it), never stored with the comment, and MUST be decided the same way for the author's own
words, for a translation of them, and for both the comment and "What the reporter saw" on Reported comments.

#### Scenario: a tool listed after the comment was written
- **GIVEN** PlayerEleven's comment from last month links to `https://planner.example.com/sets`, and the tool at `https://planner.example.com/` was listed in the directory last week
- **WHEN** a reader opens the chart's comments
- **THEN** the link is trusted

### Requirement: CLINK-009 A translation carries exactly the comment's links
A comment MUST go to translation with a marker in place of each link, so no link's address is ever sent to be
translated, and a marker-shaped string the author typed MUST NOT be mistaken for one. When a translation returns, each
language's text MUST have the links put back in place of the markers and MUST be kept only when it then holds exactly
the same set of links as the comment (see CLINK-002); a language whose text then holds a link the comment lacks, or
lacks one the comment holds, MUST be discarded, and the other languages kept.

#### Scenario: a word glued to a link
- **GIVEN** PlayerTwelve's comment reads "proof: https://example.com/run"
- **AND** the Korean text that comes back puts a word straight after the link's marker, with no space, while the French text keeps a space after it
- **WHEN** the translation is received
- **THEN** the French translation is kept
- **AND** the Korean translation is discarded, its link reading as a different address
