"""
Cut Kilowatt's batch recordings (tools/radio/kilowatt_takes.json: which lines each ElevenLabs take holds, in
order, and its length) into one file per clip at public/audio/radio/{presenter,ads}/<id>.mp3.

  python3 tools/radio/split_takes.py <folder of downloaded takes> [generation ids: only those takes]

Each take is matched to its batch by length (±0.3 s). The lines were read with a pause between them, so a take of
N lines is cut at its N-1 longest silences. Each piece is trimmed, given 80 ms of air either side, loudness-
normalised (-16 LUFS, like the stings) and saved as 44.1 kHz mono mp3. Then run tools/radio/scan.py.
"""
import json, os, re, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
CLIPS_TS = os.path.join(ROOT, 'src', 'radio', 'clips.ts')

def duration(f):
    return float(subprocess.check_output(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', f]))

def silences(f, noise='-38dB', d=0.25):
    out = subprocess.run(['ffmpeg', '-hide_banner', '-i', f, '-af', f'silencedetect=noise={noise}:d={d}', '-f', 'null', '-'], capture_output=True, text=True).stderr
    starts = [float(x) for x in re.findall(r'silence_start: ([\d.]+)', out)]
    ends = [float(x) for x in re.findall(r'silence_end: ([\d.]+)', out)]
    return list(zip(starts, ends))

def path_of(cid):
    m = re.search(r"file: `?(/audio/radio/[a-z]+/)\$\{id\}\.mp3", open(CLIPS_TS).read())
    return None

def main(folder, only=None):
    batches = json.load(open(os.path.join(HERE, 'kilowatt_takes.json')))
    files = [os.path.join(folder, f) for f in os.listdir(folder) if f.endswith('.mp3')]
    lens = {f: duration(f) for f in files}
    for b in batches:
        if only and b['generation_id'] not in only:
            continue
        match = [f for f, l in lens.items() if abs(l - b['duration']) < 0.3]
        if len(match) != 1:
            sys.exit(f"take {b['generation_id']} ({b['duration']:.1f} s): {len(match)} files match")
        f = match[0]
        n = len(b['lines'])
        if b.get('cuts'):
            # Takes whose word timings were saved: cut where each [pause] starts.
            bounds = [0.0] + list(b['cuts']) + [lens[f]]
            cut(b, f, bounds, lens)
            continue
        sil = [s for s in silences(f) if s[0] > 0.3 and s[1] < lens[f] - 0.3]
        if len(sil) < n - 1:
            sil = [s for s in silences(f, '-34dB', 0.18) if s[0] > 0.3 and s[1] < lens[f] - 0.3]
        if len(sil) < n - 1:
            sys.exit(f'{os.path.basename(f)}: found {len(sil)} pauses, need {n - 1}')
        cuts = sorted(sorted(sil, key=lambda s: s[1] - s[0], reverse=True)[: n - 1])
        bounds = [0.0] + [(a + c) / 2 for a, c in cuts] + [lens[f]]
        cut(b, f, bounds, lens)

def cut(b, f, bounds, lens):
        for i, line in enumerate(b['lines']):
            sub = 'ads' if b['kind'] == 'ad' else 'presenter'
            out = os.path.join(ROOT, 'public', 'audio', 'radio', sub, f"{line['id']}.mp3")
            os.makedirs(os.path.dirname(out), exist_ok=True)
            a, z = bounds[i], bounds[i + 1]
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-ss', f'{a:.3f}', '-to', f'{z:.3f}', '-i', f, '-af',
                'silenceremove=start_periods=1:start_threshold=-45dB:stop_periods=-1:stop_threshold=-45dB:stop_duration=0.3,'
                'adelay=80|80,apad=pad_dur=0.08,loudnorm=I=-16:TP=-1.5:LRA=11', '-ar', '44100', '-ac', '1', '-b:a', '128k', out], check=True)
            print(f"{line['id']:<24} {z - a:5.2f} s  <- {os.path.basename(f)}")

if __name__ == '__main__':
    main(sys.argv[1], set(sys.argv[2:]) or None)
