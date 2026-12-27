# CaliLabs FM and the music library

The game's radio station and Leeko's music, on your phone (through CaliPods earbuds) and on a radio you put in your house.

## How it works

| Piece | File | What it does |
|---|---|---|
| Songs | `src/radio/library.ts` | One line per song: id, title, artist, file, cover, genre, explicit, on the radio or not. |
| Talk and adverts | `src/radio/clips.ts` | Every presenter line, ident, announcement and advert, with its words, its file and when it may air. |
| File table | `src/radio/audio.generated.ts` | Length and loudness of every file on disk. Made by `python3 tools/radio/scan.py`. |
| Running order | `src/radio/schedule.ts` | `Broadcast`: the station's order of songs, stings, talk and ad breaks, made from a seed. `TrackPlay`: your own queue. Pure, no sound. |
| Save | `src/radio/state.ts` | `save.radio`: the radio clock, the seed, favourites, what's on the earbuds, each radio you own. |
| Sound | `src/radio/RadioEngine.ts` | Two channels (earbuds, room), each an `<audio>` element streaming the file into Web Audio: filter (muffling), gain, pan, then the Radio bus in `AudioManager`. |
| In play | `src/controllers/RadioController.ts` | The radio clock, what each channel should play, ducking, and the controls the screens use. `Game` gives it a small host. |
| Screens | `src/ui/phone/radioApp.ts`, `src/ui/radioUI.ts` | The phone app (Live, Library, Favourites, Now Playing) and a radio's own screen. |

**One timeline.** Everything reads `save.radio.clock`, which runs whenever a story is going (menus and the phone too, not the title screen). The station is a function of that clock and the save's seed, so moving between the earbuds and a radio, changing rooms or reloading never restarts a song: you hear wherever it has got to. Your own music is a queue with a start time on the same clock, so it carries on the same way; a radio playing your music while you're out has moved on when you're back.

**Rotation.** Songs come from a bag: none repeats until every song in the rotation has played, and never the same one twice running. Between songs: instrumental stings, presenter idents and links, and every 3 to 5 songs an ad break of one or two adverts. Only clips whose files are on disk are ever scheduled, so the station runs on songs and stings until the voices are recorded.

**No spoilers.** News, district and late-night lines have a `when` test on your game (`RadioWorld`: story flags, the hour, districts you've been to). They're swapped into talk slots at air time, each said once a session.

**Who hears what.**
- Earbuds: only with CaliPods in the Earbuds slot. Take them off (or sell or lose them) and playback stops.
- Radios: furniture at home. Louder nearer, panned to their side, muffled from the basement, silent anywhere else (nothing streams for a radio you can't hear).
- Your earbuds come first: a radio in the room is turned down for you while they play (it stays on).
- The game's street music steps aside while the radio is audible. In a fight the radio dips to half; at a boss, a club bout or when you're down it goes quiet.
- Settings → Audio: **Radio and music volume** (the whole radio) and **Presenters and adverts** (voices on top of it). **Music volume** is still the game's own music.

**Missing files.** A file that won't load is left out of the running order from then on (`RadioEngine` reports it; `RadioController` rebuilds the broadcast without it) and the station carries on.

**Performance.** Nothing is downloaded until something plays. Each channel streams the file it's playing; only the next file's header is fetched ahead; a channel that stops lets its file go after 20 s.

**iPhone.** Safari only lets sound start inside a tap, so the channels are primed in the game's first tap (`AudioManager.onUnlock`).

## Add a song

1. Put the mp3 in `public/audio/` as `song_<id>.mp3`.
2. Add its cover: a square webp in `public/art/radio/<id>.webp`. Leeko's own covers go in with `python3 tools/radio/install_covers.py <unpacked folder>` (by title, from the pack's `manifest.json`; listed in `tools/radio/leeko_covers.txt`). Without one, `tools/radio/art.py` makes a stand-in from a street painting with the title set in (add a line to `COVERS` and run it; it never draws over Leeko's). The song gets release posters round town by itself (`src/render/songPosters.ts`).
3. Add a line to `TRACKS` in `src/radio/library.ts`: id, title, artist, file, art, genre, explicit, and `radio: true` to put it in the station's rotation (it's in the phone's library either way).
4. Run `python3 tools/radio/scan.py` (measures its length and loudness).
5. `npx tsx tests/radio.test.ts` checks the file, cover and table.

A song with an intro or outro of its own: add clips with `track: '<id>'` in `clips.ts`.

## Add presenter clips and adverts

1. Write the line in `src/radio/clips.ts`: `V('<kind>', '<id>', 'words')` for Kilowatt, `AD('<id>', 'Brand', 'script', when?)` for an advert. Give it a `when` if it should only air once something's true in the game.
2. Run `npx tsx tools/radio/scripts.ts` to rebuild the recording script, `docs/radio/SCRIPTS.md`.
   Record it in Kilowatt's voice (see Recording).
3. Record it to the path listed there (`public/audio/radio/presenter/<id>.mp3` or `public/audio/radio/ads/<id>.mp3`).
4. Run `python3 tools/radio/scan.py`. It's on air from then on; nothing else to change.

Adverts are for made-up businesses only (the game's own brands), never real ones.

## Recording

All of Kilowatt's lines and all 14 adverts are recorded (3 Dec 2026; twelve song intros and six street-life jokes added 4 Dec). His voice is an original design made in Leeko's ElevenLabs account from Leeko's brief (East London MLE, naturally deep and husky, laid back, pirate-radio, not any real person): voice **Kilowatt**, id `nV6NdNKyR0e5kdnexCyI`, read with the `eleven_v4` model. He reads the adverts too.

They were recorded in batches, several lines a take with a pause between (`tools/radio/kilowatt_takes.json` lists each take's lines in order), and cut into one file per clip by `python3 tools/radio/split_takes.py <folder of downloaded takes> [take ids]` (cut where each `[pause]` starts when the take's word timings were saved in its `cuts`, otherwise at the longest pauses; trimmed, -16 LUFS, 44.1 kHz mono mp3). To redo a line: record it on its own in ElevenLabs with the same voice and model, save it over `public/audio/radio/<presenter|ads>/<id>.mp3`, and run `tools/radio/scan.py`.

Licence: the lines were made on ElevenLabs' free plan, which (as far as we know) doesn't cover commercial use. Fine while the game is a personal project; before selling it, re-record on a paid plan.

## Later

- **A car radio.** A vehicle is one more output: a channel like `room` (or reuse it) fed by the same `liveTarget` / `tracksTarget`, chosen in `RadioController.sync` while you're driving, with its own `RadioDevice` saved by the car's id.
- A worn earbud model on the character (characters are left alone until the new models arrive).
