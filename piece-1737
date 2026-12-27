/**
 * Release posters for CaliLabs FM's songs, up round town like real ones (Leeko, 13 Dec 2026): on the bus shelters'
 * ad panels, flyposted on the building-site hoardings, in the subway's and the Metro's advert frames. Each one is
 * the song's own cover (public/art/radio, Leeko's artwork), its title and who it's by, and OUT NOW ON CALILABS FM.
 *
 * Which song goes where is fixed by the spot (`songAt`), not by a level's dice, so dressing a street with posters
 * changes nothing else about it, and every visit shows the same songs in the same places. The cover is fetched
 * through the shared request queue and painted in when it lands; the lettering shows straight away.
 */
import * as THREE from 'three';
import { TRACKS, type Track } from '../radio/library';
import { fetchBytes } from '../performance/assetFetch';
import { PRIORITY } from '../performance/requests';
import { canvas, toTexture } from './textures';

/** The songs on the station: what gets a poster. */
const ON_AIR: Track[] = TRACKS.filter((t) => t.radio);

const RED = '#c81620';
const INK = '#0c0c0e';
const DISPLAY = "'Big Shoulders', 'Big Shoulders Display', 'Arial Narrow', Impact, sans-serif";
const UI = "'Inter', 'Helvetica Neue', Arial, sans-serif";

/** A number for a spot in a level: its place, mixed with the level's name so each street has its own. */
export function spotKey(level: string, x: number, n = 0): number {
  let h = 2166136261;
  for (let i = 0; i < level.length; i++) h = Math.imul(h ^ level.charCodeAt(i), 16777619);
  return ((h >>> 0) % 100000) + x * 7.13 + n * 0.37;
}

/** The song for a spot: the same spot always shows the same song. */
export function songAt(key: number): Track {
  let h = Math.imul(Math.round(key * 1000) ^ 0x9e3779b9, 0x85ebca6b);
  h ^= h >>> 13;
  h = Math.imul(h, 0xc2b2ae35);
  h ^= h >>> 16;
  return ON_AIR[(h >>> 0) % ON_AIR.length];
}

/** Whether this spot carries a song's poster (about half of them; the rest keep their flyers and adverts). */
export function songSpot(key: number, share = 0.5): boolean {
  let h = Math.imul(Math.round(key * 997) ^ 0x27d4eb2f, 0x165667b1);
  h ^= h >>> 15;
  return ((h >>> 0) % 1000) / 1000 < share;
}

/** Covers once decoded, shared by every poster of that song. */
const covers = new Map<string, Promise<ImageBitmap | null>>();
function cover(t: Track): Promise<ImageBitmap | null> {
  let p = covers.get(t.id);
  if (!p) {
    p =
      typeof createImageBitmap === 'function'
        ? fetchBytes(t.art, PRIORITY.soon)
            .then((b) => createImageBitmap(new Blob([b])))
            .catch(() => null)
        : Promise.resolve(null);
    covers.set(t.id, p);
  }
  return p;
}

/** Fit a line of capitals into a width, from a starting size down. */
function fit(g: CanvasRenderingContext2D, text: string, weight: string, family: string, size: number, width: number): number {
  let s = size;
  g.font = `${weight} ${s}px ${family}`;
  const w = g.measureText(text).width;
  if (w > width) s = Math.max(12, Math.floor((s * width) / w));
  g.font = `${weight} ${s}px ${family}`;
  return s;
}

/** Posters already made, so the same song in the same shape is one texture. */
const made = new Map<string, THREE.CanvasTexture>();

/**
 * A song's poster: 'tall' (a portrait sheet: bus shelters, hoardings) or 'wide' (a landscape advert frame: the
 * subway and the Metro). Shared by every spot showing that song in that shape: mark it so nobody disposes it.
 */
export function songPosterTexture(t: Track, shape: 'tall' | 'wide'): THREE.CanvasTexture {
  const key = `${t.id}:${shape}`;
  const have = made.get(key);
  if (have) return have;
  const tall = shape === 'tall';
  const [c, g] = tall ? canvas(512, 720) : canvas(720, 448);
  const art = tall ? { x: 32, y: 56, s: 448 } : { x: 24, y: 24, s: 400 };
  const draw = (img: ImageBitmap | null): void => {
    g.fillStyle = INK;
    g.fillRect(0, 0, c.width, c.height);
    if (img) {
      // A blurred, darkened wash of the cover behind everything, like a printed poster's bleed.
      g.save();
      g.filter = 'blur(18px) brightness(0.35)';
      g.drawImage(img, -40, -40, c.width + 80, c.height + 80);
      g.restore();
      g.drawImage(img, art.x, art.y, art.s, art.s);
    } else {
      g.fillStyle = '#1c1c20';
      g.fillRect(art.x, art.y, art.s, art.s);
    }
    g.fillStyle = '#f0ece4';
    g.textBaseline = 'alphabetic';
    if (tall) {
      g.textAlign = 'center';
      fit(g, 'CALILABS FM PRESENTS', '700', UI, 18, 440);
      g.fillStyle = 'rgba(240,236,228,0.8)';
      g.fillText('CALILABS FM PRESENTS', 256, 38);
      g.fillStyle = '#f0ece4';
      fit(g, t.title.toUpperCase(), '900', DISPLAY, 62, 460);
      g.fillText(t.title.toUpperCase(), 256, 566);
      fit(g, t.artist.toUpperCase(), '700', UI, 24, 440);
      g.fillStyle = 'rgba(240,236,228,0.85)';
      g.fillText(t.artist.toUpperCase(), 256, 602);
      g.fillStyle = RED;
      g.fillRect(0, 630, 512, 62);
      g.fillStyle = '#ffffff';
      fit(g, 'OUT NOW ON CALILABS FM', '900', DISPLAY, 38, 470);
      g.fillText('OUT NOW ON CALILABS FM', 256, 674);
    } else {
      g.textAlign = 'left';
      const x = 448;
      const w = c.width - x - 24;
      g.fillStyle = 'rgba(240,236,228,0.8)';
      fit(g, 'CALILABS FM PRESENTS', '700', UI, 16, w);
      g.fillText('CALILABS FM PRESENTS', x, 64);
      g.fillStyle = '#f0ece4';
      // The title on up to three lines.
      const words = t.title.toUpperCase().split(' ');
      const lines: string[] = [];
      g.font = `900 54px ${DISPLAY}`;
      for (const word of words) {
        const last = lines[lines.length - 1];
        if (last !== undefined && g.measureText(`${last} ${word}`).width <= w) lines[lines.length - 1] = `${last} ${word}`;
        else lines.push(word);
      }
      let y = 130;
      for (const line of lines.slice(0, 3)) {
        fit(g, line, '900', DISPLAY, 54, w);
        g.fillText(line, x, y);
        y += 54;
      }
      g.fillStyle = 'rgba(240,236,228,0.85)';
      fit(g, t.artist.toUpperCase(), '700', UI, 20, w);
      g.fillText(t.artist.toUpperCase(), x, y + 8);
      g.fillStyle = RED;
      g.fillRect(x - 8, 352, c.width - x + 8, 72);
      g.fillStyle = '#ffffff';
      fit(g, 'OUT NOW', '900', DISPLAY, 40, w);
      g.fillText('OUT NOW', x, 386);
      fit(g, 'ON CALILABS FM', '800', UI, 18, w);
      g.fillText('ON CALILABS FM', x, 412);
    }
  };
  draw(null);
  const tex = toTexture(c);
  tex.wrapS = tex.wrapT = THREE.ClampToEdgeWrapping;
  // Lettering: kept as it is when rooms are drawn flat, and shared, so a level's clean-up leaves it alone.
  tex.userData.text = true;
  tex.userData.shared = true;
  made.set(key, tex);
  void cover(t).then((img) => {
    if (!img) return;
    draw(img);
    tex.needsUpdate = true;
  });
  return tex;
}

/**
 * For a spot that used to take a random flyer or advert: a song's poster on about half of them. `old` is the
 * texture the spot would have had (made anyway, so the level's dice roll as they always did); it's thrown away
 * when a song takes the spot.
 */
export function orSongPoster(old: THREE.CanvasTexture, key: number, shape: 'tall' | 'wide', share = 0.5): THREE.CanvasTexture {
  if (!songSpot(key, share)) return old;
  old.dispose();
  return songPosterTexture(songAt(key), shape);
}
