# Hard Graft: the fixed facts

Look here before naming, writing or drawing anything a player can read or hear: signs, screens, badges, plates, posters, radio, street names. If it isn't here, look it up in the places below. If it isn't there either, ask Leeko. Don't make it up.

## Where the truth is kept

| What | Where |
|---|---|
| Anything Leeko has said | Wins over every file. Add it here the same day |
| The 3D town: streets, parks, car parks, river, canal, railway | `Assets/HardGraft/Resources/World/town.bytes` (read it with `Tools/Vehicles/workshop/brack.py`) |
| Districts, levels, bosses, side streets | `Assets/HardGraft/Resources/Data/levels.json` |
| Shop names and signs in the 3D town | `Assets/HardGraft/Scripts/Game/Town/TownShopSigns.cs` |
| The railway | `Docs/NETRO.md` |
| How the world must look | `HARD_GRAFT_ASSET_LIBRARY/12_LICENCES_AND_DOCUMENTATION/HARD_GRAFT_STYLE_BIBLE.md` |
| Everything from the original game: cars, bikes, brands, phone apps, songs, radio, property | the `street-fight-uk` repo: `src/property/catalogue.ts`, `src/property/carMods.ts`, `src/city/brands.ts`, `src/progress/phoneApps.ts`, `src/radio/library.ts`, `src/radio/clips.ts` |

## Never changes

- **Radio: Cali Labs FM 42.0, presented by DJ Kilowatt.** The only station in the game. It plays Leeko's songs, with their own titles and covers. (Leeko, 27 December 2026. The original game's files spell it "CaliLabs FM" and have no frequency.)
- **The town is Brack.** It is made up. It looks like Tyneside, but nothing on a map, screen or road sign names Newcastle or any other real place.
- **The railway is Netro.** Never the real Metro's name or badge.
- **The last boss is Micky W.** He replaces Victor Hale (Leeko, 25 December 2026).
- The game is by **Cali Labs**.
- Names are parodies of our own. No real makes, badges or logos.
- **Signs only where a real one would be** (Leeko, 31 December 2026). A business has one name on its own front. Houses never have a board. A block of flats has a small plate by its door.
- **Boarded-up and derelict houses** are never lit and never have curtains or a working door (Leeko, 24 December 2026).

## Cars

**Makes from the original game:** Vauxford, Mintie, Fordley, Bavaria, Lotte, Kestrel, Kiyo, Range, Landmark, Ironhill, Hornet, Velocita.

| Model | Kind |
|---|---|
| Vauxford Corvo 1.2 | hatchback, "first car of half the country" |
| Mintie Pixie Cooper | hatchback |
| Fordley Monarch | saloon, the minicab |
| Bavaria Regent 520 | saloon |
| Lotte Vixen S, Kestrel GT Roadster | sports |
| Kiyo Tundra, Range Sovereign | SUV |
| Landmark Warden 110, Ironhill Brute Pickup | 4x4 |
| Hornet RS Evo, Velocita Phantom V12 | performance |

- **Garage that sells cars and does the mods:** Arnold Shark, "New & used, finance arranged".
- **Bikes and scooters:** Halfrauds.
- **Pet shop:** Pets at Hyem (new, 31 December 2026; "hyem" is home). Three: Home Estate, Trading Estate, Neon Mile.
- **Hydroponics:** B&THC, from the original game. Three, in the same districts, and three Arnold Sharks.
- **Cabs:** Duber.
- **Mod names and prices** (paint, finish, alloys, tint, spoiler, kit, ride height, callipers, exhaust, plates, decals): `src/property/carMods.ts`. The new customisation system starts from these.
- **Joke plates:** GR4 FTY, H4 RDG, B055 MAN, L4D 5, K1 NGS, CAL 1B, GRAFT 1, N1 CKED, DO5 H, R3 DLN.

## The phone

Messages, Maps, Surf, CaliStore, Settings, CaliLabs, Photos, Me, Duber, Jobs, Crew, Heat, Spliffify (music and the radio), CaliHome, Business.

## Waiting for Leeko

- The make and model name for Car 1, the family hatchback. It has none yet.
- The tyre make moulded into the tyres (they say "MARRA GRIPWELL", which Claude made up).

## Firms on the works estates
Two to a trade, signs in `Tools/Signs/firms.py`: Why Aye Joinery, R. Dodds & Son; Wheely Canny Tyres, Stobbs; Sheet Happens, Gantry; The Pallet Cleansers, Tanpit; Brake Dancers, Rutter; Ferryside Plastics, Mould Spice; Pole Position, Collier; Staithes Cold Store, Chill, Man; Ink & Disorderly, Oxley Press; Pane in the Glass, Heslop; Haulway the Lads, Kielder; Can You Dig It?, Dodds Plant Hire; Scrap Happy, Basin Street; Sofa Surgery, Brack Upholstery; Pipe Dreams, Ferryside Plumbing. Letting agent: Elliot Commercial.

## Building sites
- **Belter Homes**, the house builder: deep green, cream and coral, two gables with a low sun behind them. Its estate by the canal is **Keelman's Reach** (Ironbridge Fields): Keelman Drive and Puddler Close. Lines: "Howay home.", "Your street, but finished."
- **HOWK**, plant maker, yellow with a red tooth: HX130 digger, HT 14-40 telehandler, HD 6T dumper. Hired from **Borrowed & Blue**. Skips by **Skip to My Loo**, insulation by **Warm & Bairn**.

## Places added 1 January 2027
- **Nether Brack**, a village off the Coast Road: Front Lane, Green Row, a chapel, a green with a stone cross. Its pub is **The Canny Ewe**.
- **Otter Bank**, a private road off Lock Road.
- **Brack Council** does the roads: navy, white and yellow, a bridge over two waves. Its dates are always crossed out.

## Brands on the shelves (1 January 2027, made up by Claude; labels in `Tools/Vehicles/workshop/goods_art.py`)
- **Food and drink:** Gannin Crispy crisps, Brack Cola, Howay Up energy, Pure Belta orange, Limey, Burn Water, Brack Brown ale, Radgie lager, Scrumpy Jackie cider, Hadaway Beans, Hinny's soup, Stottie Pride bread, Proper Brew tea, Dunkin' Hinnies biscuits, Bairn Flakes, Moo Canny milk, Churn Ower butter, Cheddar Gan, Reet Rashers, Hen Party eggs, Pot Scran, Penne Canny, Dollop, Hot Lot, Tommy Ket, Gaffer's brown sauce, Sweet as Owt, Self Raisin', Wide Awake coffee, Wor Juice, Crackas, Whey Aye Peas, Oven Chippers.
- **Sweets:** Choccy Marra, Double Dunter, Nutty As They Come, Jelly Bairns.
- **House:** Clarts Off, Nee Germs, Soft Lad, Bubble Man, Wash & Gan, Gnash, Minor Knocks, Bark & Scran. Scratch cards: Canny Win, Minted!
- **Papers:** The Brack Echo, Daily Clart, Radgie Post. Magazines: Modded, Good Dog, What's On.
- **Shed:** Bodgers tools, Nivver Dries paint, Slippy Git oil, Clarty Compost, Brack Gas.
- **Home:** Clattern washers, Het Up cookers, Tick & Son clocks, NE Telly, the job site Gis A Job; records by Coal Porter and by Ethel & the Stotts.
- **B&THC:** Canny Light Mix, All The Mix, Coco Bonny, Clarty Balls, Rock Wor; feeds Grow Man, Bloomin' Belta, Root Canny, Mag & Bone, Up Ya Go, Doon Ya Come; Scour Power, Hoy It Bugs, Sticky Wicket.
- **Pets at Hyem:** Puppy Scran, Proper Scran, Big Lad Scran, Good Lad, Nee Breath, Mucky Pup, Nee Flechs, Pick It Up, Squeaky.
- **Arnold Shark:** Shine On Marra, Nivver Runs, Smells Canny, Rollers, Rasp, Underglow, Limo Scran, Stoppers, Boom.
- **SPANNERS**, the hardware chain: tools, locks, mowers, timber, keys cut. Rough on the Home Estate (an old ironmonger's), done properly on the Trading Estate, the big one with a garden centre on the Neon Mile.
- **A pub in every district** (teammates are hired in them), each with its own name and painted sign (`Tools/Signs/pubs.py`): Kirkgate The Final Whistle, The Subway The Low Arch, The Pit The Winding Wheel, Hollins The Holly Bush, Deep Line The Last Train, Dunc's Territory The Crossed Keys, Home Estate The Canny Lad, Saltmere The Salt Ship, Ironbridge Fields The Iron Span, Crown Heights The Crown, High Street The Dodgy Arms, Back Alleys The Black Cat, Old Market The Barrow Boy, City Centre The Cracked Bell, Neon Mile The Lucky Dice, Leisure Park The Diving Duck, Trading Estate The Shop Steward, Riverside Centre The Ferry Boat, Kingsway The King's Heed, Multi-storey The Top Deck, Industrial Quarter The Hammer & Tongs, Canal Docks The Bent Anchor, Harrow & Lowe Works The Clocking Off, Hale The Golden Sheaf, Ashby Moor The Full Moon, Northgate The Farrier, Kingsbarrow The Barrow & Spade, Nether Brack The Canny Ewe.
- **Pubs, phones, games:** Black Affronted stout, Brack Brewery, CaliPhone, CaliPad, Playdaft, Tockwell watches, Munch Machine, Nudge Nudge.

- **Waste (1 January 2027):** the trade bins are Knacker & Sons, Brack; wheelie bins say Brack Council.
- **Alarm firms (1 January 2027):** Nebby Security ("We see owt"), Canny Lock, Howay Safe, and Dinger (gone bust; only the old boxes are left).
- **On machines and fittings indoors (1 January 2027):** Hefty (lifts and hoists), Gripper (tools and clamps), Heidleborough (printing presses), Suds & Change (launderette), Glowarm (boilers), Mended While You Wait (phone repairs).
