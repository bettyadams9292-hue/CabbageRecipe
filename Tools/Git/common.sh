# Shared by the two double-click files. Nothing in here can force, reset, clean, stash or delete a branch.
export LC_ALL=C
REMOTE=origin; BRANCH=leeko; OLD=real-world-immersion
OLD_AT=57e15f7ff5fabb9edf2a88cf30e699414d21e772; UPLOAD=af3e4601f9133922c8f3dae4f14325ad092cd687
G() { git -c gc.auto=0 -c maintenance.auto=false -c core.quotepath=off "$@"; }
say() { printf '  %s\n' "$*"; printf '%s\n' "$*" >> "$LOG"; }
gap() { echo; echo >> "$LOG"; }
stop() { gap; say "STOPPED. $1"; shift; for l in "$@"; do say "$l"; done; gap; say "Your files on this PC have not been touched."; say "Tell Claude: read $LOG"; exit 1; }
begin() {
    mkdir -p Logs/git; LOG="Logs/git/$1"; printf '=== %s  %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$2" > "$LOG"
    [ -d .git ] && [ -d Assets/HardGraft ] && [ -d ProjectSettings ] || stop "This isn't the Hard Graft project folder." "Keep this file in C:\\Users\\Kurt\\Hard Graft and run it from there."
    for c in awk comm cut grep mktemp sed seq sort stat tr xargs; do command -v $c > /dev/null || stop "Git on this PC is missing a tool these files need ($c)."; done
    git lfs version >> "$LOG" 2>&1 || stop "Git LFS is missing, and the big houses model needs it."
    [ -e .git/index.lock ] && stop "Git is busy, or something was closed while it was working (.git/index.lock is there)." "Close Unity and any other Claude chat using this folder, wait a minute, then try again."
    [ -e .git/MERGE_HEAD ] || [ -e .git/CHERRY_PICK_HEAD ] || [ -d .git/rebase-merge ] || [ -d .git/rebase-apply ] && stop "A merge is half finished in this folder."
    return 0
}
running() { tasklist 2>/dev/null | grep -qi "^$1"; }
