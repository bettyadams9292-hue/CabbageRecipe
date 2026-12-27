#!/bin/bash
# Once only: puts this folder on the branch "leeko" without changing a single project file.
. Tools/Git/common.sh; begin switch-log.txt "switch to leeko"
say "This moves the folder to your own branch, \"leeko\". Your files stay exactly as they are."; gap
at=$(git symbolic-ref --short -q HEAD); now=$(git rev-parse HEAD)
[ "$at" = "$BRANCH" ] && { say "Already done: the folder is on \"leeko\". Nothing to do."; exit 0; }
[ "$at" = "$OLD" ] && [ "$now" = "$OLD_AT" ] || stop "Expected \"$OLD\" at ${OLD_AT:0:8}, but found \"${at:-no branch}\" at ${now:0:8}."
for p in Unity.exe blender.exe; do running "$p" && stop "${p%.exe} is still open." "Save your work in it, close it, then run this again."; done
[ -z "$(G diff --cached --name-only | head -1)" ] || stop "Some files are already half saved in Git, so the switch could lose track of them."
say "1 of 4  Asking GitHub for \"leeko\"..."
G fetch --no-tags $REMOTE "$BRANCH:refs/remotes/$REMOTE/$BRANCH" >> "$LOG" 2>&1 || stop "Couldn't reach GitHub." "Check the internet, then run this again."
there=$(git rev-parse "refs/remotes/$REMOTE/$BRANCH")
[ "$there" = "$UPLOAD" ] || stop "\"leeko\" on GitHub has moved on since your upload (it's at ${there:0:8}, not ${UPLOAD:0:8})." "Someone has added work to it that this PC hasn't got."
if git show-ref --verify --quiet refs/heads/$BRANCH; then [ "$(git rev-parse refs/heads/$BRANCH)" = "$UPLOAD" ] || stop "There's already a different \"leeko\" on this PC."; else G branch --track $BRANCH $REMOTE/$BRANCH >> "$LOG" 2>&1 || stop "Couldn't make the branch."; fi
say "2 of 4  Moving the folder over..."
cp .git/index .git/index.before-leeko && cp .git/HEAD .git/HEAD.before-leeko || stop "Couldn't keep a copy of Git's records."
back() { cp .git/index.before-leeko .git/index; git symbolic-ref HEAD refs/heads/$OLD; stop "$1" "Everything was put back as it was."; }
git symbolic-ref HEAD refs/heads/$BRANCH || back "Couldn't change branch."
G read-tree -m -i HEAD >> "$LOG" 2>&1 || back "Couldn't read the new branch."
[ -e _RECOVERY ] || G restore _RECOVERY >> "$LOG" 2>&1 || back "Couldn't fetch the upload's record."
grep -qxF "/Switch to leeko.cmd" .git/info/exclude 2>/dev/null || echo "/Switch to leeko.cmd" >> .git/info/exclude
say "3 of 4  Checking every file against your upload. This can take a few minutes..."
G status --porcelain --no-renames -uall > Logs/git/switch-status.txt 2>> "$LOG" || stop "The switch worked, but the check didn't run."
cat Logs/git/switch-status.txt >> "$LOG"
new='^.. "?(CLAUDE\.md|PROGRESS\.md|\.gitattributes|Save my work to GitHub\.cmd|Switch to leeko\.cmd|Tools/Git/.*|Assets/HardGraft/Scripts/Editor/Validation/HandoverTools\.cs)"?$'
odd=$(grep -vE "$new" Logs/git/switch-status.txt); gap
say "4 of 4  The folder is on \"$(git symbolic-ref --short HEAD)\" at $(git rev-parse --short=8 HEAD)."
if [ -n "$odd" ]; then
    n=$(printf '%s\n' "$odd" | wc -l); gap; say "The switch worked, but $((n)) other file(s) have changed since the upload:"; printf '%s\n' "$odd" | head -15 | while read -r l; do say "  $l"; done
    gap; say "Nothing is lost. DON'T run \"Save my work to GitHub\" yet. Tell Claude: read $LOG"; exit 2
fi
say "Nothing has changed since your upload except tonight's new rules and these files."; gap
say "ALL DONE. Now double-click \"Save my work to GitHub\"."
