# Hard Graft: Living World Overhaul

Leeko's brief (28 Nov 2026) turns the game from one long road into a connected British town. He chose:

- **The world's shape:** keep the main road and add side streets. The long street stays as the town's main road, walked without a stop and streamed as before. Side streets leave it at junctions and come back onto it somewhere else.
- **Delivery:** one PR per stage (A to F), each tested and merged before the next starts.

This file is the audit, the plan and the checklist. Each line is marked **done**, **partial**, **not started**, **blocked** or **device** (needs a real phone or iPad to confirm).

## Audit: what the town is made of (28 Nov 2026)

| | Count | Where |
|---|---|---|
| Areas in all | 75 | `progress/Progress.ts` `AREA_IDS` |
| Main road, hand-built districts | 20 (20 district names) | `world/strip.ts` `STRIP`, `world/levels.ts`, `world/districts.ts` |
| Main road, generated towns east of Hale House | 24 (6 towns × 4) | `world/towns.ts` |
| Side streets | 10 (Stages A and B) | `world/sideStreets.ts` |
| Metro stations | 7 | `world/metroLevels.ts`, `travel/` |
| Interiors you walk into | 22 (shops, gyms, pub, casino, police, home, basement, properties, Ashcombe Park) | `world/interiors.ts`, `realty/`, `property/` |
| Hidden stashes | 23 | `pickups` of kind `secret` |
| Optional fights | 32 | `encounters` with `optional` |
| Things to search | 117 | `containers` |
| Jobs | 5 contacts, boards, chains, street jobs | `src/jobs/` |
| Day and night | the town's clock (Stage C step 1): `save.clock`, a day in about an hour of play (`CLOCK_RATE`, from walking pace and the map's scale), sleep to the morning, rides by the mile; the club's nights read it. Nothing else reads it yet | `world/clock.ts` |
| Opening hours | none (shops shut only after a robbery) | `Progress.isShopOpen` |
| NPC routines | passers-by, stair-goers and regulars; no schedules | `world/civilians.ts`, `World` |

Systems that are already there and are reused, not rebuilt:

- **The world graph** is the levels' exits. The map's router (`map/worldMap.ts` `route`, `nextExit`, `unlocked`, `lockReason`) searches it, Run there follows it, and the locks are on the exits (`requires`, `lockedText`).
- **Saves** use stable ids for every place (`save.area`, `save.visited`).
- **Streaming** of the main road is `GameRenderer.streamNeighbours`, with the background scheduler (`performance/scheduler.ts`).
- **The map** is a drawn street plan (`map/worldMap.ts`: `CITY`, warp, features).

## Stage A: world foundations (this PR)

| Item | Status | Notes |
|---|---|---|
| Audit and checklist | done | This file |
| Graph-based streets | done | The exit graph is the street graph. Side streets are areas joined to it by **junctions** (`ExitDef.junction`). Their ends are edges out to the junction on the street they join. |
| Street definitions | partial | Each side street is a `LevelDef` plus its two ends (`SIDE_STREETS`: street, x, lock). Class (`lane`, `towpath`), district and blurb are there. Population, traffic and lighting profiles, event spots and opening hours come with Stages B and C. |
| Junctions | done | A gap in the frontage (`city/street.ts`, like the subway stairwells), drawn as the lane's mouth by `LevelView.laneMouth`: setts, gable walls, the far wall with a door and a lit window, a lamp, and the street's name on a white plate. USE says "Turn into Mill Lane". You come out at the junction facing along the street. |
| Two-way traversal | done | Every street-to-street link has a way back (`tests/streetGraph.test.ts`). |
| No way round the story | done | A side street's end onto a locked street needs the same flag as that street's main-road seam. The test checks every stage of the story: the same places are open with or without side streets. |
| Loops, not dead ends | done | Each side street joins two streets the main road also joins. |
| First side streets | done | **Mill Lane** (back lane: Hollins Estate x 60 ↔ Back Alleys x 52, alleys end after the Gaffer). **The Canal Towpath** (Canal Side Works x 30 ↔ Canal Docks x 43, docks end after the Ratcatcher). Each has searchable bins, crates or a skip, a hidden stash, an optional fight and its own regulars. |
| Map | done | Side streets are drawn as roads behind the main road, from junction to junction, crossing nothing (`tests/stage9.test.ts`). The route finder and Run there use them: Hollins to the alleys goes by Mill Lane. |
| Discovery | done | Walking a side street the first time puts it on your map (`save.visited`). The notification says "New street: …". |
| Tutorial | done | Hint `junction` (Exploration) the first time you walk past a junction. |
| Streaming | partial | Side streets load like any area you walk into (the door fade). The main road's seamless streaming is unchanged. Preparing a junction's street in the background is Stage B (`prepareAround` already loads the models behind every door). |
| Save compatibility | done | New ids only. Old saves are untouched. A save on a side street loads there (test). |
| Shot pages | done | `&calm=1` takes a picture with the area's fights done, so any spot can be framed. |

## Stage B: the connected town

| Item | Status | Notes |
|---|---|---|
| More side streets | done | Ten in all, sixteen of the twenty hand-built districts with a junction (see the table below) |
| Every one a loop with the main road | done | `tests/streetGraph.test.ts` |
| No way round the story, keys and passes included | done | The stage test now runs every boss stage again with every key, pass and shortcut found, as the stadium key and the VIP pass open seams too |
| Clean cuts in the frontage | done | A junction leaves either nothing or at least 4 m of building either side (test), so no sliver of shopfront is stretched |
| Each street its own place | done | Its own frontage, props, a stash, things to search and an optional fight with regulars who fit it (kids on bikes, away fans, the night shift, a chop shop, Lenny's lookouts, shoplifters, door staff, Dunc's lads) |
| On the map, in the route finder, Run there | done | Drawn behind the main road between its junctions, crossing nothing |
| Preparing a junction's street before you get there | done (models) | `Game.prepareAround` already loads the models of everything an area's exits lead to, so a side street's kit and props are in before you turn in. Building its scene still happens behind the short fade, like any door. |
| Cab and drive stops on side streets | not started | Cabs and the car still stop on the main road; side streets are walked |
| Map filters for shortcuts | not started | |
| Districts with no junction yet | partial | High Street, Old Market, Market Square, the Deep Line and Hale House: their frontages are full of doors and shops (high street, city) or one long piece of scenery (market, platform, fortress) |

| Side street | Joins | Opens |
|---|---|---|
| Mill Lane | Hollins Estate x 60 ↔ Back Alleys x 52 | alleys end after the Gaffer |
| The Canal Towpath | Canal Side Works x 30 ↔ Canal Docks x 43 | docks end after the Ratcatcher |
| Tanner Footpath | Leisure Park x 73 ↔ Tanner Road x 3 | open |
| Terrace Walk | Kirkgate Ground x 30 ↔ Hollins Estate x 10 | ground end with the stadium key |
| Gasworks Road | Back Alleys x 33 ↔ Trading Estate x 54 | trading estate end after Sully |
| The Railway Arches | Trading Estate x 24 ↔ Ring Road Subway x 18.5 | open (both ends are past Sully) |
| Chandler’s Lane | Ring Road Subway x 51.5 ↔ Canal Docks x 24.4 | docks end after the Ratcatcher |
| Cooper’s Yard | Kingsway Precinct x 41.5 ↔ Multi-storey x 17 | open |
| Neon Alley | Riverside Centre x 42 ↔ Neon Mile x 78 | Neon Mile end with the VIP pass |
| Harrow Cut | Old Factory x 10 ↔ The Pit x 20 | open |

## Stages still to come

**C: the living world.** Step by step, each its own PR:

| Step | What | Status |
|---|---|---|
| 1 | The clock (`world/clock.ts`, `save.clock`): 08:00 Monday to start (old saves too); a minute of game time a second of play (a day is 24 minutes; since the clock-scale PR about 0.37 a second, a day about an hour, so walking is 5 km/h on the clock); sleep wakes you at 07:00 (eight hours in the daytime), a lie down is an hour, cabs, drives and lifts home about 3 minutes a mile; four parts of the day (morning 06–12, afternoon 12–18, evening 18–22, night 22–06). On the HUD beside your money and on the phone's status bar and lock screen. The fight club's nights read it (midday to midday); old saves' club dates move across. GraftWiki's Time of day, `clock` hint. `tests/clock.test.ts` | done |
| 2 | Lighting and streets by the time of day (`world/daylight.ts`): first light from 06:00, full day 07:30–17:00, dusk to 19:00, golden hour either side. Outdoors the sky and fog, each district's hemisphere, key and shadow lights (`LevelView.setDaylight`), the street lamps (`GameRenderer.applyDaylight`), the kit windows (`STREET_LIGHT` in the window shader: the odd room lit by day, sky in the glass) and the look (`PostFX.setDaylight`: a grey daytime sky in reflections, less of the night grade and glow) follow it; rooms keep their own light. Passers-by: as usual by day, three quarters in the evening, about a third at night, the Neon Mile and leisure streets busier (`crowdShare`). `?shot=…&clock=HH:MM`. `tests/daylight.test.ts` | done |
| 3 | Opening hours (`world/hours.ts`, `HOURS`): shops 08–20, jeweller and barber 09–19, car dealer and estate agent 09–18, tattoo 11–22, gyms 06–22, the pub 08–00, the casino 12–06, the Scrap Yard 20–04; everything else (home, property, police, Metro, streets, hatches and counters outside) always open. A shut door has a roller shutter down (`LevelView.buildNightShutters`), USE says when it opens, the shopfront glass shows the real hours, the map card says Open till / Shut, opens; cabs and drives won't drop you inside a shut place (`travelOptions`, `driveOption`). Nobody's thrown out at closing. `tests/hours.test.ts`; `tests/doors.test.ts` tries each such door open and shut | done |
| 4 | Events (`world/events.ts`, `EVENTS`, `save.events`): at most one a visit as you walk into a street, rolled from the street and trip (a reload keeps it), each with places, parts of the day or hours, a chance, a cooldown in game hours, and never twice running on the same street. Happy hour at Weatherspoons 17–19 (half price at the bar), a sale at JD Streets, H. Sterling or Cash Degenerator by day (20% off for three hours, `Progress.priceMult`), plain clothes about at night when you're carrying (punters twice as likely police), a scrap on the rough estates in the evening (lads come at you a few seconds in), chucking-out time on the night streets 23–02 (half the passers-by hard lads), a dropped wallet anywhere (£8–30 on the pavement). Said with a notification; none while you're learning or indoors. `tests/events.test.ts` | done (6 events) |
| 5 | Events, step 2 (`world/events.ts`, 14 in all): payday Friday on the shopping streets 12–22 (more people about, wallets twice as full), match day on Saturday afternoon on the High Street, City Centre, Old Market and Neon Mile (half again the crowd, nearly half of them hard lads, sometimes a scrap), Sunday mornings dead quiet (four in ten about), police on foot patrol by day off the rough estates (a mugging there is rung in more often and they're on you in 8 s), the gang's car cruising where they've got it in for you (gang heat 20+, evening and night: three lads), addicts out at night on the rough streets (nearly half the passers-by), a box off the back of a van on a shopping street (one stolen phone, earbuds, watch or glasses), bin bags split in the morning (a roll of the bin loot table). A weekday is the day count from Monday (`days` on an event). `tests/events.test.ts` | done |

Decided (Leeko, 28 Nov): the business clocks (the grow, the prep table, rent, gym recovery) and the cells stay on `save.playTime`, so the economy doesn't change; sleeping through the night doesn't grow a crop.

The full brief for C: a clock (morning, afternoon, evening, night) that drives lighting, opening hours (shutters, lit signs, hours on the map card), who's about, and police patterns. NPC schedules computed cheaply for unloaded streets. Recurring characters who remember you. A data-driven event system (street fights, shifts, markets, sales, broken-down vans) with cooldowns and no repeats on the same spot.

**D: activities and lifestyle.** Working shifts (done: bar work at Weatherspoons, van runs for Sofa So Good, door work at The Grand Gamble; `activities/shifts.ts`). Pool, darts and fruit machines in the pubs (done). Business ownership with running costs (done: five leases, `business/firms.ts`, the phone's Business app). Upstairs flats, rooftops and basements reached by stairs (first step done: the Weatherspoons cellar, Ray's spare room upstairs and the roof of No Chance Parking; `world/upstairs.ts`).

**E: discovery and progression.** Hidden places found through rumours, phone messages and exploring. District reputation feeding prices, greetings and access. Economy model updates for every new earner. (First step done: reputation per district with prices and greetings, `progress/reputation.ts`; rumours of unfound stashes by name, in Messages, the Heat app and on the map, `world/rumours.ts`; shifts, pub games and reputation printed by the economy model. Access by name: doors can want a name in a district (`ExitDef.rep`): Ray's spare room once you're Known on the High Street, his cellar once you're Respected.)

**F: production polish.** Art and audio passes, a performance pass over the bigger town (draw calls, memory over long sessions), and checks on a real iPhone and iPad (device). (Performance pass, first step done 3 Dec: no leak over long sessions, `tools/perf/soak.py`; casino and pub draw calls and triangles cut. Device checks are Leeko's.)

## Targets from the brief, and where they stand

| Target | Now | Notes |
|---|---|---|
| 8–12 districts | 20 hand-built + 6 towns | Already over: districts get deeper in B, not more numerous |
| 40–60 streets | 46 outdoor (20 + 24 + 2) | The generated towns' streets are thinner than the hand-built ones |
| 100–150 interiors | 22 kinds (properties are generated per listing) | D |
| 30–50 event types | 14 | C (steps 4 and 5) |
| 25–40 activities | about 12 (gyms, club, casino games, jobs, dealing, grow, mugging…) | D |
| 5–8 lifestyles | fighter, criminal, property; partly business | D |
| 20–30 hidden places | 23 stashes, no hidden places yet | E |
