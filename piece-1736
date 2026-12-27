/**
 * CaliLabs FM's talk: the presenter, the idents, the ads and the announcements, as a recording script. Every clip
 * has its words and the file it plays from; a clip goes on air only once its file is on disk (`RADIO_AUDIO`, made by
 * tools/radio/scan.py), so the station runs on songs and stings until the voices are recorded, and each recording
 * joins in on its own the moment it's dropped in. docs/RADIO.md has the voice brief and the list still to record
 * (`npx tsx tools/radio/scripts.ts` prints it).
 *
 * The presenter is Kilowatt (Kaleb Mensah): a fictional voice, British underground radio host, easy and sure of
 * himself, local slang, never shouting, never American radio. His voice is an original ElevenLabs design (voice
 * "Kilowatt", id nV6NdNKyR0e5kdnexCyI, Leeko's account), and he reads the adverts too, as a pirate station would;
 * the brackets in an advert are production notes, not read out. docs/RADIO.md (Recording) has how they were made.
 *
 * Announcements carry `when`: what has to be true in your game for them to be said, so the radio never mentions a
 * place you haven't been or a boss you haven't beaten (`RadioWorld`).
 */
import { RADIO_AUDIO } from './audio.generated';

export type ClipKind =
  | 'ident' // station identification (voiced)
  | 'sting' // instrumental ident
  | 'intro' // the presenter into a song (track-specific with `track`)
  | 'outro' // the presenter out of a song (track-specific with `track`)
  | 'chat' // general commentary
  | 'humour'
  | 'ad_in' // into a commercial break
  | 'ad_out' // back from one
  | 'late' // late at night only
  | 'district' // about a district you've been to
  | 'world' // a game-world announcement
  | 'ad'; // a commercial

export interface RadioWorld {
  has(flag: string): boolean;
  /** 0–23, the town's clock. */
  hour: number;
  /** Where you are (district name). */
  here: string;
  /** Been there. */
  seen(district: string): boolean;
}

export interface Clip {
  id: string;
  kind: ClipKind;
  /** What's said (for ads: the whole script with production notes in brackets). */
  text: string;
  /** Who records it. */
  voice: 'Kilowatt' | 'ad voice' | 'instrumental';
  /** Served path. */
  file: string;
  /** A song's own intro or outro. */
  track?: string;
  /** Only when this is true in your game. */
  when?: (w: RadioWorld) => boolean;
  /** For ads: the business. */
  brand?: string;
}

const V = (kind: ClipKind, id: string, text: string, extra: Partial<Clip> = {}): Clip => ({
  id, kind, text, voice: 'Kilowatt', file: `/audio/radio/presenter/${id}.mp3`, ...extra,
});
const AD = (id: string, brand: string, text: string, when?: Clip['when']): Clip => ({
  id, kind: 'ad', text, voice: 'ad voice', brand, file: `/audio/radio/ads/${id}.mp3`, when,
});
const night = (w: RadioWorld) => w.hour >= 22 || w.hour < 5;

export const CLIPS: readonly Clip[] = [
  // ---- idents: instrumental (made by tools/radio/sting.py) ------------------------------------------------
  { id: 'sting_short', kind: 'sting', text: '(Instrumental: riser, square-wave stab, 808, tape stop. About 3 s.)', voice: 'instrumental', file: '/audio/radio/jingles/sting_short.mp3' },
  { id: 'sting_long', kind: 'sting', text: '(Instrumental: riser into a six-stab grime figure over 808s, tape stop. About 5 s.)', voice: 'instrumental', file: '/audio/radio/jingles/sting_long.mp3' },

  // ---- idents: voiced --------------------------------------------------------------------------------------
  V('ident', 'id_locked', 'You’re locked into CaliLabs FM. No suits, no playlists from head office. Just proper tunes.'),
  V('ident', 'id_streets', 'Back on the streets, back on the airwaves. You already know what station you’re listening to.'),
  V('ident', 'id_sound', 'CaliLabs FM. The sound of the streets.'),
  V('ident', 'id_frequency', 'Wherever you’ve got us on, the phone, the kitchen, the van with the dodgy speaker, this is CaliLabs FM.'),
  V('ident', 'id_independent', 'Independent, underground, and still not paying for the aerial. CaliLabs FM.'),
  V('ident', 'id_brack', 'Brack’s own. CaliLabs FM.'),

  // ---- into a song: anything -------------------------------------------------------------------------------
  V('intro', 'in_next', 'Big up everyone out there putting the graft in. We’ve got another one coming straight through.'),
  V('intro', 'in_volume', 'Turn it up a notch for this one. Go on. Neighbours will cope.'),
  V('intro', 'in_runit', 'No chat, no messing. Run it.'),
  V('intro', 'in_selector', 'Selector’s been busy. Here’s what he’s found.'),
  V('intro', 'in_proper', 'This next one is proper. Don’t argue with me, just listen.'),
  V('intro', 'in_rewind', 'If this one doesn’t get a rewind I’m handing in my headphones.'),
  // ---- into a song: its own -----------------------------------------------------------------------------
  V('intro', 'in_hgpo', 'This is for anyone who’s ever done a double shift and still had to walk home. Leeko. Hard Graft Pays Off.', { track: 'hard_graft_pays_off' }),
  // Leeko's next twelve (4 Dec 2026).
  V('intro', 'in_no_handouts', 'Nobody’s giving you nothing round here. Leeko. No Handouts.', { track: 'no_handouts' }),
  V('intro', 'in_royalty', 'This one’s for the top floor kings. Council Estate Royalty, Leeko.', { track: 'council_estate_royalty' }),
  V('intro', 'in_trouble', 'Some man just can’t keep quiet. Mouth Full of Trouble.', { track: 'mouth_full_of_trouble' }),
  V('intro', 'in_whos_that', 'Knock at the door this late? Who’s That Then. Leeko.', { track: 'whos_that_then' }),
  V('intro', 'in_say_less', 'Don’t need to explain this one. Say Less.', { track: 'say_less' }),
  V('intro', 'in_last_bus', 'Missed it again, didn’t you. Last Bus Home, from Leeko.', { track: 'last_bus_home' }),
  V('intro', 'in_no_visitors', 'Curtains shut, phone off. No Visitors.', { track: 'no_visitors' }),
  V('intro', 'in_politics', 'Who runs the block, who runs their mouth. Estate Politics.', { track: 'estate_politics' }),
  V('intro', 'in_loose_talk', 'Careful what you say on the stairs, bruv. Loose Talk.', { track: 'loose_talk' }),
  V('intro', 'in_all_mouth', 'Big talk, no graft. You know the type. All Mouth.', { track: 'all_mouth' }),
  V('intro', 'in_christmas', 'Tinsel up, heating off. Bomboclaat Christmas, from Leeko.', { track: 'bomboclaat_christmas' }),
  V('intro', 'in_high_street', 'Every bench on the High Street’s got a story. High Street Stories.', { track: 'high_street_stories' }),
  V('intro', 'in_backstreet', 'Late one, wet pavements, hood up. Leeko with Backstreet Mood.', { track: 'backstreet_mood' }),
  // Leeko's next five (5 Dec 2026).
  V('intro', 'in_still_building', 'Still on the grind, still laying bricks. Leeko Still Building.', { track: 'still_building' }),
  V('intro', 'in_decca_plot', 'Somebody check on Decca. Decca’s Lost the Plot.', { track: 'deccas_lost_the_plot' }),
  V('intro', 'in_what_if', 'Decca’s thinking again. What If Though.', { track: 'what_if_though' }),
  V('intro', 'in_stack_ps', 'Count it twice. Stack P’s Cut.', { track: 'stack_ps_cut' }),
  V('intro', 'in_left_right', 'Last orders, one shoe on. Left Right Goodnight.', { track: 'left_right_goodnight' }),

  // ---- out of a song ----------------------------------------------------------------------------------
  V('outro', 'out_heavy', 'Heavy. Nothing else to say about that one.'),
  V('outro', 'out_madness', 'Madness. Absolute madness. Let it breathe a second.'),
  V('outro', 'out_text', 'Messages coming in already. Yeah, I know. I know.'),
  V('outro', 'out_respect', 'Respect to whoever made that. Genuinely.'),
  V('outro', 'out_hgpo', 'Leeko there. Hard Graft Pays Off. Doesn’t always, mind. Keep going anyway.', { track: 'hard_graft_pays_off' }),
  V('outro', 'out_backstreet', 'Backstreet Mood, from Leeko. Sounds like half past one on a Tuesday, in the best way.', { track: 'backstreet_mood' }),

  // ---- chat ----------------------------------------------------------------------------------------------
  V('chat', 'chat_keepmoving', 'Whatever you’re doing tonight, keep it moving. This is CaliLabs FM.'),
  V('chat', 'chat_kettle', 'Studio kettle’s finally died. Tragic. If anyone’s got a spare one, you know where we are. You don’t, actually. That’s the point.'),
  V('chat', 'chat_weather', 'Weather report: it’s grey. It was grey yesterday. Tomorrow? Grey. Wrap up.'),
  V('chat', 'chat_crew', 'Shout out to the lot down the Weatherspoons who’ve had us on all afternoon. Ray, turn it up for them.'),
  V('chat', 'chat_grind', 'No days off round here. Well. Some days off. You need your rest. Then back at it.'),
  V('chat', 'chat_texts', 'Keep the messages coming. Not the ones about my voice. The other ones.'),
  V('chat', 'chat_cabs', 'Getting a Duber home? Tell your driver to put us on. If he says no, get out at the lights.'),
  V('chat', 'chat_phone', 'You’re listening on a CaliLabs phone, aren’t you. Course you are. Everyone is.'),

  // ---- humour --------------------------------------------------------------------------------------------
  V('humour', 'joke_pigeon', 'There’s a pigeon on the studio window giving me proper eye contact. I think he wants a request.'),
  V('humour', 'joke_aerial', 'The aerial blew off the roof again, so if we sound a bit thin tonight, blame the wind. And Gary.'),
  V('humour', 'joke_nan', 'My nan listens to this show. Hi Nan. Turn it down, Nan, the walls are thin.'),
  V('humour', 'joke_licence', 'People keep asking if we’ve got a licence. We’ve got a lot of things. Next tune.'),
  V('humour', 'joke_fried', 'Had a Codfather for my tea. Sat in the studio now smelling like a chip pan. Living the dream.'),
  // Street life: muggings, the Old Bill, running off (4 Dec 2026).
  V('humour', 'joke_phone', 'Man got his phone nicked on the High Street. Still had us on. Respect to the thief, good taste.'),
  V('humour', 'joke_chain', 'If someone asks you the time and you’ve got a gold chain on, mate, just keep walking.'),
  V('humour', 'joke_sock', 'Hiding your wallet in your sock is not a plan, bruv. Everyone knows about the sock.'),
  V('humour', 'joke_bus', 'Heard a geezer got mugged, then the mugger missed his bus. Karma’s got a timetable.'),
  V('humour', 'joke_oldbill', 'Old Bill asked if I’d seen anything. I’m on the radio, mate. I’ve seen nothing.'),
  V('humour', 'joke_ranoff', 'Shout out to the man who ran off mid-scrap and dropped his cash. Hero to the pigeons.'),

  // ---- commercial breaks -----------------------------------------------------------------------------------
  V('ad_in', 'adin_bills', 'Quick break. Someone’s got to pay for the electric. Back in a minute.'),
  V('ad_in', 'adin_word', 'A word from the people keeping the lights on.'),
  V('ad_in', 'adin_kettle', 'Little break now. Go and put the kettle on. Not ours, ours is broken.'),
  V('ad_out', 'adout_back', 'And we’re back. CaliLabs FM.'),
  V('ad_out', 'adout_survived', 'You survived the adverts. Proud of you. Here’s your reward.'),

  // ---- late at night ----------------------------------------------------------------------------------------
  V('late', 'late_owls', 'It’s gone late. If you’re still up, you’re one of us. Stay safe out there.', { when: night }),
  V('late', 'late_buses', 'Night buses, kebab queues, taxis that won’t stop. CaliLabs FM is with you.', { when: night }),
  V('late', 'late_quiet', 'Streets go quiet about now. Not quiet enough, mind. Keep your wits about you.', { when: night }),
  V('late', 'late_neighbours', 'Volume down a touch, it’s late. Your neighbours have work in the morning. So do you, probably.', { when: night }),

  // ---- districts you've been to --------------------------------------------------------------------------------
  V('district', 'dist_tanner', 'Tanner Road, I see you. Smallest estate, loudest windows.', { when: (w) => w.seen('Home Estate') }),
  V('district', 'dist_high', 'Big love to the High Street. The pigeons, the bookies, the lads outside the kebab shop. All of you.', { when: (w) => w.seen('High Street') }),
  V('district', 'dist_hollins', 'Hollins, you’re always on the request line. Always. Some of you twice.', { when: (w) => w.seen('Hollins') }),
  V('district', 'dist_alleys', 'Anyone down the Back Alleys tonight, stick to the lit bits.', { when: (w) => w.seen('Back Alleys') }),
  V('district', 'dist_market', 'Market Square traders, packing up early again? Can’t blame you.', { when: (w) => w.seen('City Centre') }),
  V('district', 'dist_canal', 'Canal side, docks, the industrial lot. Graft never stops down your end.', { when: (w) => w.seen('Industrial Quarter') || w.seen('Canal Docks') }),
  V('district', 'dist_neon', 'Neon Mile, the night’s barely started for you lot. Hydrate.', { when: (w) => w.seen('Neon Mile') }),
  V('district', 'dist_riverside', 'Riverside Centre crowd, put the shopping bags down and have a dance.', { when: (w) => w.seen('Riverside Centre') }),

  // ---- the world: only once it's happened in your game -----------------------------------------------------
  V('world', 'news_gaffer', 'Word is the Gaffer’s gone quiet on the High Street. Can’t say I’ll miss him.', { when: (w) => w.has('boss_gaffer') }),
  V('world', 'news_metro', 'The Metro’s running again out of Tanner Road and the High Street. Mind the gap. Mind everything, really.', { when: (w) => w.has('boss_gaffer') }),
  V('world', 'news_club', 'Hearing about fights under the arches down Canal Side. Didn’t hear it from me.', { when: (w) => w.has('boss_sully') }),
  V('world', 'news_atms', 'Cash machines are back on in town. Califax, Lloyd’s THC. Don’t go mad.', { when: (w) => w.has('boss_sully') }),
  V('world', 'news_ratcatcher', 'Market Square’s breathing easier tonight, they reckon. Someone sorted the Ratcatcher out.', { when: (w) => w.has('boss_ratcatcher') }),
  V('world', 'news_lenny', 'Down the docks, they say Big Lenny’s had his day. Strange times.', { when: (w) => w.has('boss_docks') }),
  V('world', 'news_dunc', 'Big Dunc. Yeah. You’ve heard. Everyone’s heard. I’m not saying any more on air.', { when: (w) => w.has('boss_dunc') }),
  V('world', 'news_police', 'Lot of blue lights about tonight. Whatever you’re up to, don’t be.', { when: (w) => w.hour >= 20 || w.hour < 4 }),
  V('world', 'news_gyms', 'Gyms are open early. Kane’s on Canal Side, the dojo, Fists First. No excuses.', { when: (w) => w.hour >= 6 && w.hour < 11 }),
  V('world', 'news_morning', 'Morning, Brack. Kettle on, coat on, out the door.', { when: (w) => w.hour >= 6 && w.hour < 10 }),

  // ---- commercials: existing businesses only (city/brands.ts, money/atm.ts) ---------------------------------
  AD('ad_ladsbroke', 'LadsBroke', '(Casino jingle, coins.) Had a good week? Let’s see what we can do about that. LadsBroke. There’s always next payday. (Small print, fast:) Please gamble responsibly. We certainly don’t.'),
  AD('ad_codfather', 'The Codfather', '(Mandolin, chip-fryer sizzle.) An offer you can’t refuse. Large chips, battered sausage and absolutely no questions asked. The Codfather, High Street.'),
  AD('ad_califax', 'Califax', '(Soft piano, a cash machine whirring.) Your money. Your future. Our suspiciously complicated terms and conditions. Califax. Banking, basically.'),
  AD('ad_peaky', 'Peaky Barbers', '(Clippers buzzing, a bell over the door.) Walk in looking rough. Walk out looking wanted. Peaky Barbers.'),
  AD('ad_lloyds', 'Lloyd’s THC', '(Mellow beat, a lighter flicks.) Lloyd’s THC. We’re very relaxed about your overdraft. Very relaxed. About everything, really.'),
  AD('ad_spoons', 'Weatherspoons', '(Pint pulled, chatter.) Weatherspoons. Cheap pints, sticky tables and Ray. What more do you want? Don’t answer that.'),
  AD('ad_jd', 'JD Streets', '(Trainer squeak, bass drop.) New season, same tracksuit. JD Streets. Look like you’ve made it, even if you haven’t.'),
  AD('ad_kebabra', 'Abra Kebabra', '(Magic shimmer, sizzle.) Now you see it, now you’ve eaten it. Abra Kebabra. Open till three, unfortunately for your arteries.'),
  AD('ad_dodgy', 'The Dodgy Arms', '(Pub piano, glass breaking off-mic.) The Dodgy Arms. Karaoke Thursdays, fights most Fridays. Family run. Ask for Mick.'),
  AD('ad_sofa', 'Sofa So Good', '(Bright jingle, cushion thump.) Sofa So Good. Interest-free until you look at the paperwork. Sit down. Go on.'),
  AD('ad_duber', 'Duber', '(App ping.) Duber. A car to your door, a driver who won’t talk, and a price that changes while you’re reading it.'),
  AD('ad_wrongmove', 'Wrongmove', '(House-music bed, door chime.) Wrongmove. Find your dream home, then find out it’s next to a chicken shop. Wrongmove.'),
  AD('ad_grandgamble', 'The Grand Gamble', '(Roulette wheel, champagne pop.) The Grand Gamble on the Neon Mile. Dress smart, lose smart.', (w) => w.seen('Neon Mile')),
  AD('ad_cashdegen', 'Cash Degenerator', '(Till drawer.) Cash Degenerator, Market Square. We’ll give you something for it. Not much. Something.', (w) => w.seen('City Centre')),
];

export const CLIP: Readonly<Record<string, Clip>> = Object.fromEntries(CLIPS.map((c) => [c.id, c]));

export function clipLength(c: Clip | string): number {
  const d = typeof c === 'string' ? CLIP[c] : c;
  return d ? RADIO_AUDIO[d.file]?.duration ?? 0 : 0;
}

/** On disk (recorded), so it can go out. */
export const recorded = (c: Clip): boolean => clipLength(c) > 0;

/** Every clip still to record, for the voice session. */
export function toRecord(): Clip[] {
  return CLIPS.filter((c) => c.voice !== 'instrumental' && !recorded(c));
}
