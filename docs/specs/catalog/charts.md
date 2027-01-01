---
prefix: CHARTS
---
# Favorites and To Do - the two lists of charts a player keeps

## Purpose

A signed-in player keeps two lists of charts, Favorites and To Do. This spec owns both, for every page that reads or
changes them. How the chart list finds what's on them is the filter's (see PQL-009), and what a chart on the To Do
list looks like among others is the component library's (see GAMELIB-004).

## Requirements

### Requirement: CHARTS-021 A player keeps two lists of charts, Favorites and To Do
Each signed-in player MUST have a Favorites list and a To Do list, each holding a chart at most once, readable and
changeable only by that player; a chart is kept by its identity, so it MUST stay on a list on every mix that holds it
(see CATALOG-005). The surfaces in the table MUST add a chart to a list and take it off again, and every other page MUST
only read them. An add or a removal MUST say so - "Added to Favorites!", "Removed from Favorites!", "Added to ToDo
List!" or "Removed from ToDo List!" - on every page but the home page, and MUST say nothing in the chart details dialog,
whose buttons show it. A merge MUST NOT move a merged-away account's lists to the account kept (see MERGE-010), and an
account's lists MUST be deleted when it is purged (see PURGE-004); Your Data offers no way to delete them alone.

| Surface | Toggles |
|---|---|
| the bookmark on a card of `/Charts` (see CHLIST-012) | To Do |
| the buttons at the foot of the chart details dialog (see DETAILS-016) | Favorites and To Do |
| each row of "Charts like this" in the chart details dialog (see SIMILAR-015) | To Do |
| a tier list's chart cards (see TIERS-016) | To Do |
| the chart lists of `/Pumbility`, `/Pumbility/Breakdown` and `/Pumbility/Pool` (see PMBPLAY-023, PMBBRK-018) | To Do |

#### Scenario: marking a chart To Do
- **GIVEN** PlayerOne is signed in and Conflict S20 is not on their To Do list
- **WHEN** they press its card's bookmark on `/Charts`
- **THEN** the page says "Added to ToDo List!"
- **AND** the card wears the To Do border

#### Scenario: the same chart on another mix
- **GIVEN** PlayerOne has Conflict S20 on their To Do list from Phoenix, and Phoenix 2 holds the chart too
- **WHEN** they open `/Charts` with Phoenix 2 in view
- **THEN** Conflict S20's card shows it on their To Do list
