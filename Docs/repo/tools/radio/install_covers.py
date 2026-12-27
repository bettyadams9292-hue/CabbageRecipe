"""
Put Leeko's own song covers in the game (13 Dec 2026): reads an unpacked covers folder (its manifest.json lists
each song's title and its 512 px game cover), matches each to a song in src/radio/library.ts by title, and copies
the cover over public/art/radio/<id>.webp. Songs with Leeko's cover are listed in tools/radio/leeko_covers.txt,
which art.py reads so it never draws over them.
Run from the repo root:  python3 tools/radio/install_covers.py <unpacked folder>
"""
import json, os, re, shutil, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LIB = os.path.join(ROOT, 'src/radio/library.ts')
OUT = os.path.join(ROOT, 'public/art/radio')
LIST = os.path.join(ROOT, 'tools/radio/leeko_covers.txt')

def norm(s):
    return re.sub(r'[^a-z0-9]', '', s.lower().replace('*', 'u'))

def tracks():
    src = open(LIB, encoding='utf-8').read()
    out = {}
    for m in re.finditer(r"id: '([^']+)', title: (\"[^\"]*\"|'[^']*')", src):
        out[norm(m.group(2)[1:-1])] = m.group(1)
    return out

def main(folder):
    by_title = tracks()
    done = []
    for row in json.load(open(os.path.join(folder, 'manifest.json'), encoding='utf-8')):
        tid = by_title.get(norm(row['title']))
        if not tid:
            sys.exit(f"no song called {row['title']!r} in library.ts")
        shutil.copyfile(os.path.join(folder, row['cover']), os.path.join(OUT, f'{tid}.webp'))
        done.append(tid)
        print(f"{row['title']:32} -> {tid}.webp")
    old = set(open(LIST).read().split()) if os.path.exists(LIST) else set()
    with open(LIST, 'w') as f:
        f.write('\n'.join(sorted(old | set(done))) + '\n')
    print(len(done), 'covers in')

if __name__ == '__main__':
    main(sys.argv[1])
