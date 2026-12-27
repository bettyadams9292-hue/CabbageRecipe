# Progress: The Real World Immersion Project

The brief is `prompt1.md`. Rules on top of it: work alone, local commits only (never push), finish one thing before the next,
nothing is "done" until it has been tested in Play mode.

## Batch rule (Leeko, 24 Dec 16:52)
At least **four substantial jobs** between full game tests. In between, only cheap checks: compile, Console, town check, model and
position checks, pictures already taken. Test at once only if something critical could break. Fix failures as a batch.

**Jobs since the last full test: 0 of 4** (batch 2 tested 24 Dec 17:17)

## Next step
Batch 3, four jobs then one full test: (1) the crumpled black doorways on the big sheds in the game's own streets (The Pit), (2) whatever is still wrong in `Logs/look/9-after` (130 of 511 sheets taken before batch 2), (3) old setts showing through terrace roads
and coloured doors in rows, (4) standalone build. Then Phase 9: photograph every street again (about 38 minutes) and the final report.

## Done and tested
- **Phase 1:** every street photographed in the running game: 511 sheets, 8 views each, `Logs/look/1-start/<sort of street>/`.
  In about the last 150, the first two views look at the ground (the player had been knocked out in the game); the other six are fine.
- Reference library started: `Docs/audit/REFERENCES.md`.
- **Traffic jam in the west:** cars waiting over 45 s went from 11 to 0, jams broken from 7 to 1.
- **Town check:** 27 of 27 clean with the 16 new park, school and cemetery gates in.
- **Street lights:** the light and its glow now sit in the lantern, found from each model's own shape. On main roads they were
  about 0.6 m too far out and 0.2 m too high, with the lantern itself dark. Columns on main roads are half as thick as they were.
  White light nearly everywhere, as in North Tyneside; a few streets still orange.
- **Lit windows:** 1,266 panes measured on 31 buildings. Rooms come on and go off by the hour; none by day.
- **Shop windows:** 16 painted displays, matched to the name over the door, lit in opening hours.
- **Gates (Phase 4):** walled, fenced or hedged fronts without a gate went from 1,748 to none left to add: the last 18 were corner shops, which now open
  straight onto the pavement. 9,119 gates, none in the wrong place, blocked or opening over a pavement. New kinds: flat-topped iron, slatted, framed, steel
  for works. Front gates 1.0 to 1.15 m, side gates as high as their fence, works 2.0 m to match the palisade. The melted gate is
  cut out of two house models as the game loads them; the model files are untouched. Every home's access: `Logs/town/garden-access.csv`.
- **Paving** laid square to its street and its house.
- Play test after the gates: 26 passed, 0 failed (24 Dec).
- **Street furniture (Phase 5):** see `Docs/audit/STREET-FURNITURE.md`. Telegraph poles with wires to the houses, green cabinets, grit
  bins, cycle stands, planters, boards outside shops. 3,842 pieces checked, none in the road or in the way.
- **Pavements** outside shops were 1.9 m, as on a house street: now 2.6 m, 3.2 m on the high street, 2.4 m at offices.
- **Lamps:** 95 more, filling dark stretches; none put within 13 m of another.
- **Melted slabs** on two shop models cut off as the game loads them, with clean stone steps instead.
- **Accidents (Phases 6 and 7):** people hit by a car or run into by you stagger or fall by how hard it was, lie clear of walls, get
  up shaken; someone nearby goes to help; drivers brake, wait and use the horn. Nobody was left on the ground.
- **Comparison reports (Phase 2):** 14, one for each sort of street, in `Docs/audit/compare/`.
- Town check with the new plan: 27 of 27 clean.
- **Full play test, 24 Dec 16:28: 139 passed, 4 failed.** The four were single tries that depend on luck (someone sitting down
  within 25 seconds, one car, one run at somebody); three had passed in earlier runs. The tests now get several tries; being run again.
- Tests run again after that: people and accidents 22 of 22, the living town 16 of 16.
- **Performance (24 Dec, 1080p, RTX 3060, in the editor):** 85 to 104 frames a second standing in five places, 101 on a one-minute
  walk from the estate to the market, worst single frame 38 ms, no errors. `Logs/perf-20261224-1648.json`. No earlier figure from this PC to
  compare with. The tool now runs without Node, which this PC doesn't have.
- **Batch 2 (24 Dec):** boarded-up houses are properly empty (298 of them: dark, no bins, washing, toys, cars, phone wire, and nobody
  answers); kerbs and pavements ease into the game's own streets over 7 m instead of jogging; street trees where houses have gardens,
  stone gate piers at villas, firms' names on works; For Sale boards, scaffolding, skips, and bins out on each street's bin day.
  Town check 27 of 27. Full play test: 141 passed, 2 failed, both from people starting too far off when you arrive on a street.
  Fixed (they may start from 25 m for the first two seconds); the people section then passed 9 of 9. Weeds on the eased pavement and a
  skip across a garden path fixed after the pictures: compiled and town-checked, not looked at yet.
- Quality dashboard (Hard Graft > Audit), 24 Dec: scale, properties, roads and performance find nothing wrong; no front garden without a
  gate; no dark gap on a street with houses.
- People on park benches have their feet on the ground. Four bus stops no bus could reach are gone.

## Made, not yet tested
- Bench seat moved back so nobody perches on the front edge.
- Person-for-scale view (Hard Graft > Audit).

## Problems found in the pictures, still to do
1. Whole rows of boarded-up council houses (one model). Left for the new buildings.
2. Corporation Street dropped to 32 frames a second in one reading at night. Look again.

## Decisions for Leeko
1. Commits go on a local branch, `real-world-immersion`, so `main` stays as downloaded. Undo: `git switch main`.
2. House models, roofs and brick are left alone, because 200+ new buildings are coming.
3. No dogs.
3a. **Leeko's rule, 24 Dec:** boarded-up, derelict and abandoned houses are never lit and never have curtains, a working door or anything lived-in.
4. Shop displays, windows and new street furniture are drawn by the game's own code or painted for it, so there are no licences to check.
