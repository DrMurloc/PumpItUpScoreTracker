---
prefix: VIDEO
---
# Chart videos - a chart's video and which side it plays

## Purpose

A chart can have one video: a recording of the chart being played, banked against the chart and offered on the chart
page, on the similar-chart cards, in the chart details dialog and in a few Discord posts. Many singles videos film two
charts of one song side by side, so a video two singles charts share carries a stored side for each, and the chart
details dialog captions which half is the chart being viewed. The maintainer sets a chart's video on `/Admin/Charts`, a
chart added through Bulk Add Charts arrives with its video, and one an update brings with its own where it has one.
Where the song starts in the video is kept beside it, because many videos begin on the song select screen. The videos
are played in YouTube's embedded player; what YouTube does inside that player is not described here.

## Requirements

### Requirement: VIDEO-001 A chart has at most one video, offered where the table says
A chart MUST have at most one video, the same on every mix, and wherever a chart's video is offered it MUST be that
one; a chart with no video MUST offer no play control and no video link anywhere. A chart's video MUST be offered
only on the surfaces below.

| Surface | What it offers |
|---|---|
| The chart page's jacket | a play button over the jacket (VIDEO-002) |
| A card on the chart page's similar-charts shelf (see SIMILAR-006) | a play button over the card's art (VIDEO-003) |
| The chart details dialog | the video at the top of the dialog (VIDEO-004) |
| The Discord card for `/piu random`, `/piu suggest`, and the Weekly Charts lineup posted when a board rotates | a "Video" link after each chart that has one (VIDEO-005) |
| A tier list chart card, the similar charts on the chart details dialog's `Stats` tab (see SIMILAR-015), `/piu chart`, the Daily Step posts, the API | nothing |

#### Scenario: a chart with no video
- **GIVEN** a chart has no video
- **WHEN** a visitor opens its chart page
- **THEN** the jacket is shown with no play button

### Requirement: VIDEO-002 The chart page's jacket is the play button
On the chart page, a chart with a video MUST show its jacket as one button, labelled "Watch {song}" for screen
readers, and choosing it MUST replace the jacket and its difficulty bubble with the video, set to start at once, and a
✕ button labelled "Close video" that puts the jacket back. The jacket MUST appear once the page's live connection is
up (see CPAGE-008), and the video MUST NOT load until the button is chosen.

#### Scenario: watching from the chart page
- **GIVEN** Uh-Heung S22 has a video
- **WHEN** a visitor chooses its jacket on the chart page
- **THEN** the jacket gives way to the video, set to start at once
- **AND** a ✕ button labelled "Close video" is shown

#### Scenario: closing the video
- **GIVEN** a visitor is watching a chart's video on its chart page
- **WHEN** they choose ✕
- **THEN** the jacket and its difficulty bubble are back, and no video is shown

### Requirement: VIDEO-003 A similar-chart card plays its chart's video in place
A card on the chart page's similar-charts shelf (see CPAGE-019, SIMILAR-006) whose chart has a video MUST show its art
as a play button, labelled "Watch {song}" for screen readers, and choosing it MUST replace the art with that chart's
video, set to start at once, in the art's own place, with a ✕ button labelled "Close video" that puts the art back. The
card's link to its chart MUST stay a separate control, and a card's video MUST NOT load until its button is chosen. The
play button MUST work only once the page's live connection is up: until then the cards are the plain links the first
response carries (see CPAGE-008), and choosing a card's art MUST do nothing.

#### Scenario: watching a neighbour
- **GIVEN** the chart page for Conflict D21 lists a similar chart that has a video, and the page's live connection is up
- **WHEN** a visitor chooses that card's art
- **THEN** the card's art gives way to that chart's video, set to start at once
- **AND** the chart page does not change

### Requirement: VIDEO-004 The chart details dialog leads with the video
The chart details dialog MUST show the chart's picture with a play button in its middle at its top (see DETAILS-003),
a chart it has stepped into (see DETAILS-017) included. Pressing the picture anywhere MUST play the chart's video in
its place, set to start at once, and nothing of the video MUST load before that. Opened from a qualifier board
(`/Tournament/{TournamentId}/Qualifiers`), the dialog MUST play every video it shows by itself; opened anywhere else,
it MUST NOT. A chart with no video MUST show its picture with no play button.

#### Scenario: from a qualifier board
- **GIVEN** a tournament's qualifier board lists Uh-Heung S22, which has a video
- **WHEN** PlayerOne opens that chart's details from the board
- **THEN** the video plays

#### Scenario: from a tier list
- **GIVEN** Uh-Heung S22 has a video
- **WHEN** a visitor opens its details from a tier list
- **THEN** its picture stands at the top with a play button, and nothing was asked of YouTube

### Requirement: VIDEO-005 Discord posts link the video
In the Discord posts VIDEO-001 names, each chart that has a video MUST be followed by a link labelled "Video", in the
post's language (see BOT-007, FEEDS-009), to that chart's video, and a chart with none MUST carry no link. How the rest
of each post reads is stated elsewhere (see RANDAPI-010, BOT-016, FEEDS-013).

#### Scenario: a random draw
- **GIVEN** PlayerTwo's `/piu random` draws three charts, two of which have a video
- **WHEN** the bot answers
- **THEN** the two charts with a video each carry a "Video" link
- **AND** the third carries none

### Requirement: VIDEO-006 The chart details dialog captions which half of a shared video is this chart
When a chart's video is read with a side (see VIDEO-010), the chart details dialog MUST show a strip right under the
video, as wide as it and cut in the middle where the video is, each label standing in the middle of the half it names,
as the table says; a video read with no side MUST show no caption. A label MUST be the chart's type shorthand and its
level on the mix the dialog shows, so a change of mix relabels the levels but never swaps the halves. The caption MUST
be shown in the chart details dialog alone.

| Case | The caption |
|---|---|
| The left half | ▲ and then the label: `▲ S17` |
| The right half | the label and then ▲: `S22 ▲` |
| The viewed chart's half | lit, its label in the main text color and its ▲ in the mix's accent color |
| The other chart's half | the other chart's label, muted |
| The other chart is not on the mix the dialog shows | the viewed chart's half alone; the other half is empty |
| For screen readers | "This chart is on the left side of the video" or "This chart is on the right side of the video" in place of the row |

#### Scenario: the right half of a shared video
- **GIVEN** Uh-Heung S22's video is stored as its right half, shared with Uh-Heung S17
- **WHEN** a visitor opens Uh-Heung S22's details
- **THEN** the caption reads `▲ S17` on the left, muted, and `S22 ▲` on the right, emphasized

#### Scenario: a video only this chart holds
- **GIVEN** a chart's video is held by no other chart
- **WHEN** a visitor opens its details
- **THEN** no caption is shown under the video

### Requirement: VIDEO-007 A side is stored, and changes only when a video is registered
Which half of a shared video a chart plays on MUST be stored with the chart's video, and MUST change only at a video
registration, as VIDEO-008 says, never otherwise, so a side set by hand stays until a registration touches it. A
registration MUST happen when a chart is added with its video, by Bulk Add Charts or with an update (see BULKADD-011,
PATCH-009), and when Update Chart saves a video address other than the one the chart holds, a chart with no video
included; saving the same address again, with or without a new channel name, MUST NOT change any side.

#### Scenario: a channel fix
- **GIVEN** The Little Prince S13 and S16 share a video, S13 stored as the right half and S16 as the left
- **WHEN** the maintainer saves S16 under Update Chart with the same video address and a new channel name
- **THEN** S13 is still the right half and S16 the left

### Requirement: VIDEO-008 What a registration decides
A registration MUST change the sides as the table says, and no other chart's side.

| Chart | Its side after the registration |
|---|---|
| The chart whose video was set | cleared, then decided with the other chart on its new address as below |
| A chart of the same song left on the chart's old address | cleared |
| The two charts on the new address, when exactly two charts hold it, both of one song, both Single or both Single Performance, at different levels (see VIDEO-009) | the lower level the left half, the higher the right |
| Any other chart on the new address: a third chart, another song's chart, a Single and a Single Performance, two charts at one level, any other chart type | unchanged; the chart whose video was set stays without a side |

#### Scenario: joining a chart's video forms the pair
- **GIVEN** Amphitryon S7 has a video no other chart holds, and Amphitryon S11 has another
- **WHEN** the maintainer saves S7's video address on S11 under Update Chart
- **THEN** S7 is stored as the left half and S11 as the right

#### Scenario: moving one chart off a shared video
- **GIVEN** two singles charts of one song share a video with their sides stored
- **WHEN** the maintainer saves a different video address on one of them
- **THEN** neither chart has a side, and neither dialog shows a caption

#### Scenario: two songs on one video
- **GIVEN** a singles chart of one song holds a video
- **WHEN** a singles chart of another song is created with the same video
- **THEN** neither chart has a side

### Requirement: VIDEO-009 A pair's levels are compared on one mix
The two levels a registration compares MUST be the charts' levels on the first of Phoenix 2, Phoenix and XX that
holds both charts, and when none holds both, the level stored with each chart itself; levels from two different mixes
MUST NOT be compared.

#### Scenario: a pair only Phoenix holds
- **GIVEN** a song's S9 and S12 are both on Phoenix, and only the S12 is on Phoenix 2
- **WHEN** the two charts come to share a video
- **THEN** the sides are decided on their Phoenix levels, the S9 the left half

### Requirement: VIDEO-010 A stored side names its partner only while two charts hold the video
A chart's stored side MUST be read with the other chart on its video address as its partner only while exactly two
charts hold that address; with any other number, the side MUST be read with no partner, so the caption shows the
viewed chart's half alone. A stored side MUST be read as left or right with letter case ignored, and any other stored
value MUST read as no side, so only that chart's caption is lost.

#### Scenario: a third chart joins a paired video
- **GIVEN** Uh-Heung S17 and S22 share a video with their sides stored
- **WHEN** a third chart's video is set to the same address
- **THEN** S22's details caption only its own half, `S22 ▲`

### Requirement: VIDEO-011 Where a chart's video is set, and when a change shows
The maintainer MUST set a chart's video and its channel name with Change a chart's video on `/Admin/Charts` (see
ADMIN-015), called Update Chart here, and a chart Bulk Add Charts creates MUST arrive with the video its batch names
(see BULKADD-011), and one an update brings with its own where it has one (see PATCH-003). A video Update Chart saves
MUST show on every surface VIDEO-001 names from the next time it is read after the page says that it was saved, and
those videos as BULKADD-015 says. A video or a song start changed any other way MUST show once every chart's video is
read afresh: at once when the maintainer chooses Clear Cache (see CATALOG-013), and otherwise up to 14 days later or
after the site restarts. The channel name MUST be shown nowhere but Update Chart.

#### Scenario: a new video shows at once
- **GIVEN** the chart page for Uh-Heung S22 shows its jacket with no play button
- **WHEN** the maintainer saves a video for Uh-Heung S22 under Update Chart and the page says that it was saved
- **THEN** the next visitor to open that chart page finds the jacket playable

### Requirement: VIDEO-012 Where the song starts is kept with a chart's video
Beside a chart's video the site MUST keep the second of the video at which second 0 of the chart's step chart falls,
to a hundredth, or nothing when it isn't known. It belongs to the chart on its video, not to the video: two charts
that share one MUST each have their own. It MUST be set as the table says and never guessed.

| What happens | The song's start |
|---|---|
| a chart gets its first video | not known |
| Update Chart saves another video address on a chart | emptied, on that chart alone |
| Update Chart saves the same address again | unchanged |

#### Scenario: two charts, two starts
- **GIVEN** Uh-Heung S17 and S22 share a video, and S22's steps begin a second after S17's
- **WHEN** each chart's song start is read
- **THEN** S22's is a second later than S17's

#### Scenario: a better video
- **GIVEN** a chart's video has its song start at 12.40 seconds
- **WHEN** the maintainer saves another video address on it
- **THEN** its song start is not known

### Requirement: VIDEO-013 The dialog plays a video from where the song starts
In the chart details dialog a video whose chart has its song start (see VIDEO-012) MUST start there and not at its
beginning, to the second below, and a time of the song asked for (see DETAILS-019) MUST be played at that time after
the song's start: from the second below when the video starts with it, exactly when it's already playing. Without the
song's start the video MUST start at its beginning, and no time of the song can be asked for.

#### Scenario: past the song select screen
- **GIVEN** a chart's song starts 12.40 seconds into its video
- **WHEN** a visitor presses play in its details
- **THEN** the video starts at second 12

#### Scenario: not known
- **GIVEN** a chart's video has no song start
- **WHEN** a visitor presses play in its details
- **THEN** the video starts at its beginning
