---
prefix: DELIVERY
claims:
  jobs: [retry-webhook-deliveries, prune-webhook-deliveries]
---
# Webhook deliveries - what a tool's server receives and how retries work

## Purpose

A tool that reads a player's scores can ask to be told when that player's scores change. Each time a player's scores
are announced, PIU Scores sends a delivery - one POST - to every such tool's verified webhook URL: a bare notice in
Player ping mode, or the changed scores themselves in Score Push mode, a page of them with a link to the rest. This
spec says which tools receive a delivery, the request and body a tool's server receives, the delivery ids, how the
server's answer is read, the retries that follow a failure and the job that makes them, what a restart does to a
delivery, how many times one delivery can arrive, and how long deliveries are kept. When scores are announced, which
players a tool may read, how a maker sets up a webhook and verifies its URL, the session sent to a tool in PIUGame
session mode, and what the tool's page shows of each delivery have their own specs. What a tool's server does with a
delivery is the tool's own and is not described here.

## Requirements

### Requirement: DELIVERY-001 Which tools receive a delivery
Each time a player's scores are announced with at least one chart named (see BATCH-001), PIU Scores MUST send one
delivery to every tool that may read that player (see SHARE-001) and that meets every condition in the table. An
announcement that names no chart - the player removing scores, an undone session, broken records cleared - MUST send
no delivery to any tool. A delivery MUST be sent whether or not the session's Discord card is skipped (see BATCH-005),
and one tool's delivery failing MUST NOT stop another tool's.

| Condition | A tool that fails it |
|---|---|
| its webhook mode is Player ping or Score Push | Nothing: no delivery. PIUGame session: no delivery from an announcement; its session goes out during the official import instead (see PGSESS-001) |
| its webhook URL is verified (see HOOKS-013) | no delivery, and nothing is recorded |
| its Mixes name the announcement's mix, or name no mix (see HOOKS-014) | no delivery |

#### Scenario: a tool that picked another mix
- **GIVEN** PlayerOne shares their scores with Example Planner, a Score Push tool with a verified URL whose Mixes name only Phoenix 2
- **WHEN** PlayerOne's Phoenix scores are announced
- **THEN** Example Planner receives no delivery

#### Scenario: a player removing their scores
- **GIVEN** PlayerOne shares their scores with Example Planner, a Player ping tool with a verified URL and no Mixes picked
- **WHEN** PlayerOne deletes their Phoenix 2 scores and the announcement names no chart
- **THEN** Example Planner receives no delivery

### Requirement: DELIVERY-002 The request a tool's server receives
Every delivery and every retry of it MUST be one HTTP POST to the tool's verified webhook URL, with a JSON body written
in UTF-8 and the headers in the table.

| Header | Value |
|---|---|
| `Content-Type` | `application/json; charset=utf-8` |
| `X-PIU-Delivery-Id` | the delivery's id, the same as the body's `deliveryId` (see DELIVERY-007) |
| the tool's Request Header, `X-PIU-Scores-Token` | the value the tool's maker set, sent exactly as set; left off when the maker set none |

#### Scenario: a tool with a Request Header
- **GIVEN** Example Planner's maker set its Request Header, and its verified URL is `https://hooks.example.com/piu`
- **WHEN** PlayerTwo's scores are announced
- **THEN** `https://hooks.example.com/piu` receives a POST carrying `X-PIU-Delivery-Id` and `X-PIU-Scores-Token` with the value the maker set

### Requirement: DELIVERY-003 The body every delivery carries
A delivery's body MUST be one JSON object with exactly the fields in the table, named as the table names them, a field
with no value written as `null`. A retry MUST send the body exactly as it was first made.

| Field | Value |
|---|---|
| `deliveryId` | the delivery's id (see DELIVERY-007) |
| `schemaVersion` | `1` |
| `sentAt` | when the delivery was first made, by the server's clock and with its offset |
| `test` | `true` for a test delivery (see DELIVERY-006), `false` otherwise |
| `player.mix` | the announcement's mix, spelled as PIU Scores spells it, such as `Phoenix2` |
| `player.scoringModel` | the mix's scoring model, `phoenix` or `legacy` (see CATALOG-002) |
| `player.userId` | the player's PIU Scores id |
| `player.username` | the player's PIU Scores name |
| `player.gameTag` | the game tag on the player's account, or `null` when it has none |
| `sessionId` | the stored session the announcement belongs to (see BATCH-005), or `null` |
| `changes` | the changed charts, by webhook mode (see DELIVERY-004) |
| `next` | the link to the rest of the changes, by webhook mode (see DELIVERY-004) |

#### Scenario: a retried body
- **GIVEN** PlayerThree's delivery to Example Planner was first made at 14:21:55 UTC and failed
- **WHEN** it is tried again at 14:23:00 UTC
- **THEN** the body's `sentAt` still names 14:21:55 UTC

### Requirement: DELIVERY-004 What each webhook mode sends
A delivery's `changes` and `next` MUST be as the table says for the tool's webhook mode. Score Push MUST carry at most
100 changes in one delivery, and the changes past the first 100 MUST NOT be sent in any delivery: `next` names where a
tool reads them.

| Webhook mode | `changes` | `next` |
|---|---|---|
| Player ping | an empty list | `null` |
| Score Push, 100 charts or fewer named | one change for each chart the announcement names (see DELIVERY-005) | `null` |
| Score Push, more than 100 charts named | one change each for the first 100 charts the announcement names | `/api/v2/players/{userId}/scores?mix=<mix>`, the player's scores on the mix (see SCOREAPI-001), with `player.userId` and `player.mix` |

#### Scenario: a first import of 250 scores
- **GIVEN** PlayerFour shares their scores with Example Planner, a Score Push tool
- **WHEN** PlayerFour's first official import is announced, naming 250 charts on Phoenix 2
- **THEN** Example Planner receives one delivery with 100 changes
- **AND** its `next` is `/api/v2/players/{userId}/scores?mix=Phoenix2` with PlayerFour's id

### Requirement: DELIVERY-005 A Score Push change
Each change in a Score Push delivery MUST carry the fields in the table, read from the announcement's change for that
chart (see BATCH-005). The letter-grade fields MUST be `null` on every change, since only scores on a Phoenix-scored
mix are announced (see BATCH-001).

| Change field | Value |
|---|---|
| `chartId` | the chart's id (see CATALOG-005) |
| `isNewPass` | the announcement's `IsNewPass` |
| `oldScore` | the announcement's `OldScore`, the score the chart was raised from, or `null` |
| `newScore` | the announcement's `NewScore`, the chart's record score |
| `oldLetterGrade`, `newLetterGrade` | `null` |
| `plate` | the announcement's `Plate`, the plate's name such as `SuperbGame`, or `null` |
| `isBroken` | the announcement's `IsBroken` |

#### Scenario: an Upscore
- **GIVEN** PlayerFive raised their record on a Phoenix 2 D20 from 912,000 to 951,300 with a Superb Game
- **WHEN** the announcement reaches Example Planner, a Score Push tool
- **THEN** the delivery's change for that chart has `isNewPass` false, `oldScore` 912000, `newScore` 951300 and `plate` `SuperbGame`

### Requirement: DELIVERY-006 A test delivery is marked and carries the maker's own account
When a tool's maker sends a test (see HOOKS-015), PIU Scores MUST make, send, record and retry the delivery like any
other, with the differences in the table. A test MUST NOT be sent to a tool in PIUGame session mode, and MUST be
refused with "A test delivery needs a webhook mode that carries a body. Session mode has none — we never write that
body down, so there is nothing to send you out of band.", in English in every locale.

| Field | A test delivery's value |
|---|---|
| `deliveryId` | begins `test-` (see DELIVERY-007) |
| `test` | `true` |
| `player` | the maker's own account, on one of the mixes the tool's Mixes name, or on Phoenix 2 when they name none |
| `sessionId`, `next` | `null` |
| `changes` | Player ping: an empty list. Score Push: ten made-up changes, each with the all-zeros `chartId`, `oldScore` 900000, `newScore` 950000 and up by one per change, `plate` `FairGame`, `isBroken` false, and `isNewPass` true on the first and every third after it |

#### Scenario: a test from a Score Push tool
- **GIVEN** PlayerSix made Example Planner, a Score Push tool with a verified URL and no Mixes picked
- **WHEN** PlayerSix sends a test
- **THEN** the delivery's `test` is true and its `deliveryId` begins `test-`
- **AND** its `player` is PlayerSix on Phoenix 2, with ten made-up changes

### Requirement: DELIVERY-007 Each delivery has its own id, kept across retries
Every delivery MUST get a new id when it is first made, written as the table says in lowercase hexadecimal, and every
try of that delivery MUST carry the same id in `X-PIU-Delivery-Id` and in `deliveryId`.

| Delivery | Its id |
|---|---|
| a delivery from an announcement | `d-` followed by 12 hexadecimal characters |
| a test delivery | `test-` followed by 12 hexadecimal characters |
| a PIUGame session delivery (see PGSESS-007) | `s-` followed by 12 hexadecimal characters |

#### Scenario: three tries, one id
- **GIVEN** PlayerSeven's delivery `d-4f819c0e21ab` failed twice
- **WHEN** its third try is made
- **THEN** it carries `X-PIU-Delivery-Id` `d-4f819c0e21ab` and the body's `deliveryId` is `d-4f819c0e21ab`

### Requirement: DELIVERY-008 How a server's answer is read
Every try MUST be one request, sent on where the server's answer redirects it, MUST wait up to 10 seconds for the
answer and MUST record its outcome as the table says, together with the try's number and the HTTP status code when the server answered. Of the answer's body no
more than its first 500 characters MUST be read. A delivery MUST count as delivered on its
first try that is recorded as delivered, and every other outcome but `RefusedTarget` MUST count as a failure to retry
(see DELIVERY-010).

| What happened | Recorded as |
|---|---|
| the server answered with a 2xx status | delivered |
| the server answered with a status of 500 or above | `ServerError` |
| the server answered with any other status | `ClientError` |
| no answer within 10 seconds | `Timeout` |
| the URL's host name did not resolve | `DnsFailure` |
| the secure connection failed | `TlsFailure` |
| any other failure to connect or to read the answer | `InvalidResponse` |
| the target was refused (see DELIVERY-009, DELIVERY-016) | `RefusedTarget`, never sent |

#### Scenario: a server that takes too long
- **GIVEN** Example Planner's server takes 15 seconds to answer
- **WHEN** a delivery to it is tried
- **THEN** the try is recorded as `Timeout`, with no status code
- **AND** the delivery waits for its next try

### Requirement: DELIVERY-009 Where public webhook targets are not allowed
Where public webhook targets are not allowed (`CommunityTools:AllowPublicWebhookTargets`), every delivery, session
hand-off and verification to a target that is not local MUST be refused, as `RefusedTarget`, and a refused delivery
MUST be abandoned at once and never tried again.

#### Scenario: a public target refused
- **GIVEN** public webhook targets are not allowed, and Example Planner's verified URL is `https://hooks.example.com/piu`
- **WHEN** a delivery to it is made
- **THEN** nothing is sent, and the delivery is recorded as `RefusedTarget` and abandoned

### Requirement: DELIVERY-010 A failed delivery is tried five times in all
A delivery that fails MUST be tried again no sooner than the wait in the table, counted from the failed try, and the
fifth failed try MUST abandon it, with no further try. A retry MUST be made by the retry sweep (see DELIVERY-011), so it
goes at the first sweep at or after its time.

| Failed try | Next try no sooner than |
|---|---|
| 1st | 1 minute later |
| 2nd | 5 minutes later |
| 3rd | 15 minutes later |
| 4th | 40 minutes later |
| 5th | never: abandoned |

#### Scenario: the fifth failure
- **GIVEN** PlayerEight's delivery to Example Planner has failed four times
- **WHEN** its fifth try is answered with a 503
- **THEN** the delivery is abandoned and never tried again

#### Scenario: a server back after a deploy
- **GIVEN** PlayerEight's delivery failed at 14:00 UTC with a 503, and Example Planner's server is answering again
- **WHEN** `retry-webhook-deliveries` runs at 14:05 UTC
- **THEN** the delivery is tried again and recorded as delivered on its second try

### Requirement: DELIVERY-011 The retry sweep
Where recurring jobs are not parked (`PreventRecurringJobs`), `retry-webhook-deliveries` MUST run every five minutes,
on the minutes 00, 05, 10 and so on of every hour in UTC (see JOBS-002). Each run MUST take the deliveries whose next
try is due, earliest due first and at most 200 of them, and try each; the rest MUST wait for a later run. A delivery one
run has taken MUST NOT be taken by another run for 2,060 seconds unless its try records an outcome first, and one
delivery's try failing MUST NOT stop the run.

#### Scenario: two runs at once
- **GIVEN** a run of `retry-webhook-deliveries` has taken PlayerNine's due delivery and is still working
- **WHEN** the next run starts five minutes later
- **THEN** the next run does not take PlayerNine's delivery

### Requirement: DELIVERY-012 A retry goes only to a URL that is still verified
Before every retry, PIU Scores MUST read the tool again, and MUST NOT send the try when its webhook mode is Nothing or
its webhook URL is not verified, such as after the maker changed it. Such a try MUST record nothing: the delivery MUST
be taken again by the first run of the retry sweep at least 2,060 seconds later, so every 35 minutes, and MUST be sent,
with the body first made, the first time a run finds the tool's URL verified again while the body is kept (see
DELIVERY-015). Deleting a tool deletes its deliveries with it (see CONSOLE-017).

#### Scenario: a URL changed during the retries
- **GIVEN** PlayerTen's delivery to Example Planner failed, and its maker has since changed the tool's URL without verifying it
- **WHEN** `retry-webhook-deliveries` takes the delivery
- **THEN** nothing is sent to either URL
- **AND** the delivery's tries are not counted up

### Requirement: DELIVERY-013 The queue survives a restart
Every delivery from an announcement and every test delivery MUST be written down before its first try, and its retries
MUST wait in the database, so a restart MUST NOT lose a delivery waiting for a retry: the retry sweep takes it once its
time comes, as DELIVERY-011 says. A delivery whose first try was cut short before an outcome was recorded, by a
restart for one, MUST NOT be tried again by the sweep. A PIUGame session delivery is never written down, so it is never
retried (see PGSESS-008, PGSESS-009).

#### Scenario: a restart between tries
- **GIVEN** PlayerEleven's delivery failed at 09:00 UTC and is due again at 09:01, and PIU Scores restarts at 09:00:30
- **WHEN** the first run of `retry-webhook-deliveries` after the restart runs at 09:05 UTC
- **THEN** the delivery is tried again

### Requirement: DELIVERY-014 How many times a delivery may arrive
PIU Scores MUST send the same scores to a tool's server again in the cases the table names, and MUST NOT hold any
delivery back for having been sent before.

| Case | What arrives again | Its id |
|---|---|---|
| a try recorded as failed that the server did receive, such as a `Timeout` or an error status after its work was done | the same delivery, at its next try, up to five tries in all (see DELIVERY-010) | the same `X-PIU-Delivery-Id` |
| the maintainer's Rebuild Latest Sessions announces a player's latest session again (see BATCH-014) | a new delivery with the same scores | a new id |
| a PIUGame session delivery | nothing: it is made once (see PGSESS-009) | - |

#### Scenario: a timeout the server had already handled
- **GIVEN** Example Planner's server saved PlayerTwelve's delivery `d-9a01b2c3d4e5` but answered after 12 seconds
- **WHEN** the delivery's next try is made
- **THEN** the server receives `d-9a01b2c3d4e5` a second time

#### Scenario: a rebuild
- **GIVEN** PlayerTwelve's latest session was delivered to Example Planner as `d-9a01b2c3d4e5`
- **WHEN** the maintainer chooses Rebuild Latest Sessions
- **THEN** Example Planner receives a new delivery for that session's charts, with an id other than `d-9a01b2c3d4e5`

### Requirement: DELIVERY-015 What is kept, and for how long
Where recurring jobs are not parked (`PreventRecurringJobs`), `prune-webhook-deliveries` MUST run every day at 08:00
UTC, drop the body of every delivery first made more than 7 days before the run, and delete every delivery record first
made more than 14 days before it. Until then a delivery's body MUST be kept as the table says, and a delivery whose
body has been dropped MUST NOT be sent again.

| Delivery | Its body |
|---|---|
| waiting for its first try or a retry, or abandoned | kept until the run after 7 days |
| delivered, being at that moment the tool's newest delivery that still holds a body | kept until the run after 7 days |
| delivered, otherwise | dropped when it is delivered |
| a PIUGame session delivery | never written down (see PGSESS-008) |

#### Scenario: an abandoned delivery's body ages out
- **GIVEN** PlayerThirteen's delivery to Example Planner was first made on 2026-11-01 and was abandoned
- **WHEN** `prune-webhook-deliveries` runs at 08:00 UTC on 2026-11-09
- **THEN** the delivery's body is dropped, and its record is kept

#### Scenario: an old record deleted
- **GIVEN** PlayerThirteen's delivery to Example Planner was first made on 2026-11-01
- **WHEN** `prune-webhook-deliveries` runs at 08:00 UTC on 2026-11-16
- **THEN** the delivery's record is deleted

### Requirement: DELIVERY-016 Nothing goes to a private network
Where private webhook targets are not allowed (`CommunityTools:AllowPrivateWebhookTargets`), PIU Scores MUST look at the
address a webhook URL leads to each time it connects, for a delivery, a session hand-off and a verification alike, and
wherever the server's answer sends it on to. When that address is on a private network it MUST send nothing there, as
`RefusedTarget`, and a refused delivery MUST be abandoned at once and never tried again.

#### Scenario: a host that moved to a private address
- **GIVEN** private webhook targets are not allowed, and the host of Example Planner's verified URL now has a private address
- **WHEN** a delivery to it is made
- **THEN** nothing is sent, and the delivery is recorded as `RefusedTarget` and abandoned
