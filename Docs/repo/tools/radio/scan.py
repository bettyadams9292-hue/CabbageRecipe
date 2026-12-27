"""
Measure every CaliLabs FM audio file: its length and how loud it is, so the radio can schedule it and play everything
at one level (-16 LUFS, the level the songs were mastered to). Writes src/radio/audio.generated.ts. Run from the repo
root after adding or replacing any file under public/audio/radio, or a song:  python3 tools/radio/scan.py
tests/radio.test.ts fails if the list is out of date.
"""
import json, os, re, subprocess

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PUB = os.path.join(ROOT, 'public')
TARGET = -16.0

def files():
    out = []
    for d, _, fs in os.walk(os.path.join(PUB, 'audio/radio')):
        for f in fs:
            if f.lower().endswith(('.mp3', '.m4a', '.ogg')):
                out.append(os.path.join(d, f))
    # The songs live with the rest of the game's music (the title screen and the streets play them too).
    for f in os.listdir(os.path.join(PUB, 'audio')):
        if f.startswith('song_') or f in ('music_menu.mp3', 'music_street.mp3'):
            out.append(os.path.join(PUB, 'audio', f))
    return sorted(out)

def measure(path):
    dur = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', path], capture_output=True, text=True).stdout.strip())
    r = subprocess.run(['ffmpeg', '-hide_banner', '-i', path, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr
    m = re.findall(r'I:\s+(-?[\d.]+) LUFS', r)
    lufs = float(m[-1]) if m else TARGET
    return round(dur, 3), lufs

if __name__ == '__main__':
    rows = {}
    for p in files():
        url = '/' + os.path.relpath(p, PUB).replace(os.sep, '/')
        dur, lufs = measure(p)
        gain = round(10 ** ((TARGET - lufs) / 20), 3)
        rows[url] = {'duration': dur, 'gain': min(2.0, max(0.4, gain))}
    body = ',\n'.join(f"  {json.dumps(k)}: {{ duration: {v['duration']}, gain: {v['gain']} }}" for k, v in rows.items())
    ts = ('/** Made by tools/radio/scan.py: every CaliLabs FM audio file on disk, its length in seconds and the gain that\n'
          ' * brings it to -16 LUFS. Don\'t edit by hand: add the file, then run the script. */\n'
          'export const RADIO_AUDIO: Readonly<Record<string, { duration: number; gain: number }>> = {\n' + body + ',\n};\n')
    with open(os.path.join(ROOT, 'src/radio/audio.generated.ts'), 'w') as f:
        f.write(ts)
    print(f'{len(rows)} files')
