/**
 * Loads the recorded sound effects (src/assets/audioManifest.ts) through the
 * asset store, after the game is up, and hands each one to the audio engine.
 * Until a file arrives, or if it can't load, that sound stays synthesised.
 */
import { AUDIO_ASSETS } from '../assets/audioManifest';
import { assets } from '../render/characterModels';
import { fetchBytes } from '../performance/assetFetch';
import { PRIORITY } from '../performance/requests';
import type { AudioManager } from './AudioManager';

// Through the shared request limit and its timeout, like every other asset.
assets.register('audio', (entry) => fetchBytes(entry.url, PRIORITY.later, 60_000));

export function loadRecordedSounds(audio: AudioManager): void {
  const all = AUDIO_ASSETS.map((a) => a.id);
  // The sound effects and the title music now. The other songs (about 4 MB each) only when they're first wanted
  // (the streets' when you start playing, the boss's at the first boss), so the menu isn't downloading music nobody
  // is hearing yet. Until a song's in, that part of the game is quiet.
  const later = all.filter((id) => id.startsWith('sfx_music_') && id !== 'sfx_music_menu');
  const now = all.filter((id) => !later.includes(id));
  const load = (ids: string[]) =>
    assets.load(ids).then(() => {
      for (const id of ids) {
        const data = assets.get<ArrayBuffer>(id);
        if (data) audio.addRecorded(id, data);
      }
    });
  const asked = new Set<string>();
  audio.fetchSong = (id) => {
    if (!later.includes(id) || asked.has(id)) return;
    asked.add(id);
    void load([id]);
  };
  void load(now);
}
