---
prefix: TOGGLE
claims:
  routes: [/Admin/Toggles]
---
# Feature toggles - unfinished features only the maintainer sees

## Purpose

A big feature reaches the site in several deploys, and players must not meet it half done. Each such feature has one
toggle, in one of three states: Dark, off for everyone; Semi-Dark, on for the maintainer alone, so they can try it on
the live site; and Live, on for everyone. The maintainer flips toggles on `/Admin/Toggles`, with no deploy and no
restart. Whatever the maintainer writes or makes with a feature while they try it is real, and every player sees it once
the feature is Live. This spec says who meets a feature in each state, what a hidden one leaves behind, and how a toggle
is flipped. What a feature does is its own spec's, written as if it were Live: no other spec says a feature has a toggle.

## Requirements

### Requirement: TOGGLE-001 Who a feature is on for in each state
A feature behind a toggle MUST be on for the viewers the table gives its state, and off for everyone else. A toggle
nobody has flipped MUST count as Semi-Dark.

| State | The maintainer | A signed-in player | A visitor who has not signed in | What has no viewer: a Discord post, a partner's webhook, the sitemap |
|---|---|---|---|---|
| Dark | off | off | off | off |
| Semi-Dark | on | off | off | off |
| Live | on | on | on | on |

#### Scenario: a feature that was just deployed
- **GIVEN** a feature's toggle has never been flipped
- **WHEN** the maintainer and PlayerOne each open the site
- **THEN** the feature is on for the maintainer
- **AND** it is off for PlayerOne

#### Scenario: switching a live feature off
- **GIVEN** a feature is Live
- **WHEN** the maintainer puts its toggle in Dark
- **THEN** the feature is off for everyone, the maintainer included

### Requirement: TOGGLE-002 A hidden page answers like an address no page has
The address of a page whose feature is off for the viewer MUST be answered as PAGE-009 answers an address no page
answers, and MUST NOT send anything of the page. A page whose feature is on for the viewer, and a page that belongs to
no toggle, MUST open as its own spec says.

#### Scenario: a player guesses the address
- **GIVEN** a page belongs to a feature that is Semi-Dark
- **WHEN** PlayerOne opens its address
- **THEN** the answer is not found, with the 404 page

#### Scenario: the maintainer tries the page
- **GIVEN** the same page
- **WHEN** the maintainer opens its address
- **THEN** the page opens

### Requirement: TOGGLE-003 Menus and pages leave a hidden feature out
A menu entry, a section or a button that belongs to a feature MUST NOT be drawn for a viewer the feature is off for, and
nothing in its place MUST say that something is missing.

#### Scenario: a menu entry
- **GIVEN** a menu entry belongs to a feature that is Semi-Dark
- **WHEN** PlayerOne opens the menu
- **THEN** the entry is not in it

### Requirement: TOGGLE-004 Only the maintainer flips a toggle, and going Live asks first
`/Admin/Toggles` MUST list every toggle with its feature's name, its state, and the day it was put there or "Never
flipped". The maintainer MUST be able to put a toggle in any state: Dark and Semi-Dark at one press, and Live only after
"Show it to every player?" is answered with "Yes, go Live". A flip asked for by anyone else, by whatever way, MUST be
refused and MUST leave the toggle as it was.

#### Scenario: going Live
- **GIVEN** the maintainer is on `/Admin/Toggles` and a feature is Semi-Dark
- **WHEN** they press Live
- **THEN** the page asks "Show it to every player?" and the feature is still Semi-Dark
- **AND** it is Live once they press "Yes, go Live"

#### Scenario: someone else asks
- **GIVEN** PlayerOne is signed in and a feature is Semi-Dark
- **WHEN** a flip to Live is asked for in PlayerOne's name
- **THEN** it is refused
- **AND** the feature is still Semi-Dark

### Requirement: TOGGLE-005 A flip holds from the next page opened
A flip MUST hold for every page opened after it, for every viewer, without a restart of the site, and MUST outlast one.
A page already open when a toggle is flipped MUST follow it by the next time it is opened.

#### Scenario: a player's next click
- **GIVEN** PlayerOne has the site open and a feature goes Live
- **WHEN** they open the next page
- **THEN** the feature is on for them
