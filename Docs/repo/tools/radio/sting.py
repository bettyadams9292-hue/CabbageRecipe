"""
CaliLabs FM's instrumental idents: short musical stings between segments (no voice: the presenter's spoken idents
are scripted in src/radio/clips.ts and still to be recorded). Rendered offline, original, in the station's grime
sound: a square-wave stab over an 808, a riser, a tape stop. Run from the repo root:  python3 tools/radio/sting.py
Writes public/audio/radio/jingles/sting_*.mp3, then run  python3 tools/radio/scan.py  to update the durations.
"""
import os, subprocess, tempfile, wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'public/audio/radio/jingles')
SR = 44100

def t(sec):
    return np.arange(int(sec * SR)) / SR

def env(n, a=0.005, r=0.2):
    e = np.ones(n)
    ai = max(1, int(a * SR)); ri = max(1, int(r * SR))
    e[:ai] = np.linspace(0, 1, ai)
    e[-ri:] *= np.linspace(1, 0, ri) ** 2
    return e

def square(f, sec, duty=0.5):
    x = t(sec)
    ph = (x * f) % 1.0
    return np.where(ph < duty, 1.0, -1.0) * 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * f * 1.003 * x))

def lowpass(x, cut):
    # One-pole, run twice: soft enough for a stab.
    a = np.exp(-2 * np.pi * cut / SR)
    y = np.zeros_like(x)
    for _ in range(2):
        acc = 0.0
        for i in range(len(x)):
            acc = (1 - a) * x[i] + a * acc
            y[i] = acc
        x = y.copy()
    return y

def kick808(sec=0.9, f0=52):
    x = t(sec)
    f = f0 + 90 * np.exp(-x * 30)
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.exp(-x * 3.2) * 0.9

def riser(sec):
    n = int(sec * SR)
    noise = np.random.default_rng(7).standard_normal(n)
    out = np.zeros(n); acc = 0.0
    for i in range(n):
        k = i / n
        a = np.exp(-2 * np.pi * (300 + 6000 * k * k) / SR)
        acc = (1 - a) * noise[i] + a * acc
        out[i] = acc
    return out * np.linspace(0, 1, n) ** 2 * 0.5

def place(buf, x, at):
    i = int(at * SR)
    end = min(len(buf), i + len(x))
    buf[i:end] += x[: end - i]

NOTES = {'E': 82.41, 'G': 98.0, 'A': 110.0, 'B': 123.47, 'C': 130.81, 'D': 146.83}

def stab(root, third, fifth, sec=0.32, oct=4):
    s = sum(square(NOTES[n] * oct, sec, 0.35) for n in (root, third, fifth)) / 3
    return lowpass(s, 1800) * env(len(s), 0.003, 0.15) * 0.55

def tape_stop(x, sec=0.5):
    n = len(x); m = int(sec * SR)
    head, tail = x[:-m], x[-m:]
    pos = np.cumsum(np.linspace(1, 0, m)); pos = pos / pos[-1] * (m - 1) * 0.5
    return np.concatenate([head, np.interp(pos, np.arange(m), tail) * np.linspace(1, 0, m)])

def master(x):
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.89
    return np.tanh(x * 1.2) / np.tanh(1.2)

def write(name, x):
    os.makedirs(OUT, exist_ok=True)
    with tempfile.TemporaryDirectory() as d:
        wav = os.path.join(d, 'x.wav')
        pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
        st = np.stack([pcm, pcm], axis=1)
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(st.tobytes())
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', wav, '-af', 'loudnorm=I=-16:TP=-1.5:LRA=7', '-ar', '44100', '-b:a', '160k', os.path.join(OUT, f'{name}.mp3')], check=True)

def sting_short():
    buf = np.zeros(int(3.2 * SR))
    place(buf, riser(1.0), 0.0)
    beat = 60 / 140
    for i, (c, at) in enumerate([(('E', 'G', 'B'), 1.0), (('E', 'G', 'B'), 1.0 + beat * 0.75), (('C', 'E', 'G'), 1.0 + beat * 1.5), (('D', 'G', 'B'), 1.0 + beat * 2.5)]):
        place(buf, stab(*c), at)
    place(buf, kick808(), 1.0)
    place(buf, kick808(0.8, 49), 1.0 + beat * 2.5)
    return master(tape_stop(buf, 0.45))

def sting_long():
    buf = np.zeros(int(5.4 * SR))
    beat = 60 / 140
    place(buf, riser(1.6), 0.0)
    seq = [('E', 'G', 'B'), ('E', 'G', 'B'), ('G', 'B', 'D'), ('A', 'C', 'E'), ('E', 'G', 'B'), ('D', 'G', 'B')]
    for i, c in enumerate(seq):
        place(buf, stab(*c, sec=0.26), 1.6 + i * beat * 0.75)
    for k in range(4):
        place(buf, kick808(0.7, 50), 1.6 + k * beat * 1.5)
    return master(tape_stop(buf, 0.6))

if __name__ == '__main__':
    write('sting_short', sting_short())
    write('sting_long', sting_long())
    print('wrote sting_short.mp3 and sting_long.mp3')
