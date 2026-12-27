#!/bin/bash
# Saves everything in the folder and sends it to the branch "leeko", and only there.
PIECE=${PIECE:-26214400}; LIMIT=104857600; WAIT=${WAIT:-10}
. Tools/Git/common.sh; begin save-log.txt "save my work"
at=$(git symbolic-ref --short -q HEAD); [ "$at" = "$BRANCH" ] || stop "The folder is on \"${at:-no branch}\", not \"leeko\"." "Run \"Switch to leeko\" first."
if running Unity.exe; then say "Unity is open. Press Ctrl+S in Unity to save the scene first."; read -r -p "  Then press Enter here to carry on... " _; gap; fi
if running blender.exe; then say "Blender is open. Save your file in Blender first (Ctrl+S)."; read -r -p "  Then press Enter here to carry on... " _; gap; fi
say "1 of 4  Checking GitHub..."
G fetch --no-tags $REMOTE "+refs/heads/$BRANCH:refs/remotes/$REMOTE/$BRANCH" >> "$LOG" 2>&1 || stop "Couldn't reach GitHub." "Check the internet, then run this again."
git merge-base --is-ancestor refs/remotes/$REMOTE/$BRANCH HEAD || stop "\"leeko\" on GitHub has work this PC hasn't got, so sending now could clash." "Nothing was saved or sent."
say "2 of 4  Looking for what's changed..."
G update-index -q --refresh >> "$LOG" 2>&1
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
G ls-files -z --deleted | sort -zu > "$T/gone"; G ls-files -z --modified --others --exclude-standard | sort -zu > "$T/both"
comm -z -23 "$T/both" "$T/gone" > "$T/here"
count() { tr -cd '\0' < "$1" | wc -c | tr -d ' '; }
gone=$(count "$T/gone")
if [ "$gone" -gt 20 ]; then
    say "$gone files have gone from the folder since the last save, such as:"; tr '\0' '\n' < "$T/gone" | head -8 | while read -r f; do say "  $f"; done; gap
    read -r -p "  If you meant to delete them, type DELETE and press Enter. If not, just press Enter: " a; [ "$a" = DELETE ] || stop "Nothing was saved or sent." "The missing files are still safe on GitHub."
fi
# what never goes to a public place, or can't
: > "$T/skip"; skip() { printf '%s\0' "$1" >> "$T/skip"; printf '%s  (%s)\n' "$1" "$2" >> "$T/why"; }
: > "$T/why"; : > "$T/sizes"; [ -s "$T/here" ] && xargs -0 stat -c '%s	%n' < "$T/here" > "$T/sizes"
while IFS=$'\t' read -r s f; do
    l=${f,,}; b=${l##*/}
    case "$b" in
        *.zip|*.7z|*.rar|*.unitypackage|*.tar|*.tgz|*.tar.gz) skip "$f" "a packed download: may be bought or not ours to share"; continue;;
        .env|.env.*|*.pem|*.key|*.pfx|*.p12|*.keystore|*.jks|id_rsa*|id_ed25519*|credentials*.json|*password*.txt|*secret*.txt) skip "$f" "looks like a password or key"; continue;;
    esac
    [ "$s" -gt $LIMIT ] && [ "$(git check-attr filter -- "$f" | sed 's/.*: //')" != lfs ] && skip "$f" "over 100 MB: GitHub won't take it as it is"
done < "$T/sizes"
if [ -s "$T/here" ]; then
    xargs -0 grep -lIZE 'gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{50}|AKIA[0-9A-Z]{16}|-----BEGIN ([A-Z]+ )?PRIVATE KEY-----|sk-[A-Za-z0-9_-]{32}|xox[abprs]-[0-9A-Za-z-]{20}' < "$T/here" > "$T/keys" 2>/dev/null
    while IFS= read -r -d '' f; do skip "$f" "has what looks like a password or key inside"; done < "$T/keys"
fi
sort -zu "$T/skip" -o "$T/skip"; comm -z -23 "$T/here" "$T/skip" > "$T/send"
if [ -s "$T/skip" ]; then
    G diff --cached --name-only -z | sort -zu > "$T/staged"; [ -z "$(comm -z -12 "$T/staged" "$T/skip" | tr -d '\0')" ] || stop "A file that shouldn't go to GitHub is already half saved in Git:" "$(head -3 "$T/why" | tr '\n' ' ')"
fi
new=$(count "$T/send"); cat "$T/send" "$T/gone" | tr '\0' '\n' > "$T/names"
name() { [ -s "$T/who" ] || { git config user.name > /dev/null && git config user.email > /dev/null && echo own > "$T/who" || echo stand-in > "$T/who"; }; if [ "$(cat "$T/who")" = own ]; then G "$@"; else G -c user.name="Leeko" -c user.email="leeko@localhost" "$@"; fi; }
if [ "$new" -eq 0 ] && [ "$gone" -eq 0 ] && G diff --cached --quiet; then say "        Nothing new to save."
else
    say "        $new new or changed, $gone deleted."
    # pieces of about 25 MB, because bigger ones have been cut off before
    tr '\0' '\n' < "$T/send" > "$T/list"; awk -F'\t' -v P="$PIECE" 'NR==FNR{s[substr($0,index($0,"\t")+1)]=$1;next} {if(n&&t+s[$0]>P){k++;t=0} t+=s[$0];n++;print k+0 "\t" $0}' "$T/sizes" "$T/list" > "$T/groups"
    last=$(tail -1 "$T/groups" | cut -f1); last=${last:-0}; msg="Logs/git/session.txt"; title="Leeko's work, $(date '+%d %b %Y %H:%M')"; [ -s "$msg" ] && { cp "$msg" "$T/msg"; title=$(head -1 "$msg"); } || echo "$title" > "$T/msg"
    say "3 of 4  Saving on this PC: $title"
    for i in $(seq 0 "$last"); do
        awk -F'\t' -v I="$i" '$1==I{print substr($0,index($0,"\t")+1)}' "$T/groups" | tr '\n' '\0' > "$T/part"; [ "$i" -eq 0 ] && cat "$T/gone" >> "$T/part"
        [ -s "$T/part" ] && { G --literal-pathspecs add -A --pathspec-from-file="$T/part" --pathspec-file-nul >> "$LOG" 2>&1 || stop "Git couldn't take one of the files."; }
        G diff --cached --quiet && continue
        [ "$last" -gt 0 ] && { sed "1s/\$/ (part $((i+1)) of $((last+1)))/" "$T/msg" > "$T/m"; } || cp "$T/msg" "$T/m"
        name commit -q -F "$T/m" >> "$LOG" 2>&1 || stop "Git couldn't save it."
    done
    [ -s "$msg" ] && mv -f "$msg" Logs/git/session-last.txt
fi
say "4 of 4  Sending it to \"leeko\" on GitHub..."
send=$(git rev-list --reverse refs/remotes/$REMOTE/$BRANCH..HEAD); total=$(printf '%s' "$send" | grep -c .); k=0
for c in $send; do
    k=$((k+1)); ok=; for try in 1 2 3; do
        say "        $k of $total: $(git log -1 --format=%s "$c" | cut -c1-70)$([ $try -gt 1 ] && echo "  (try $try)")"
        G -c http.postBuffer=125829120 push $REMOTE "$c:refs/heads/$BRANCH" >> "$LOG" 2>&1 && { ok=1; break; }; sleep "$WAIT"
    done
    [ -n "$ok" ] || stop "Your work is saved on this PC, but part $k of $total didn't reach GitHub." "Run this again to carry on from there."
done
mine=$(git rev-parse HEAD); theirs=$(git ls-remote $REMOTE refs/heads/$BRANCH | cut -f1)
[ "$mine" = "$theirs" ] || stop "GitHub isn't showing the same version as this PC (${theirs:0:8} there, ${mine:0:8} here)." "Your work is saved on this PC. Run this again in a minute."
gap; say "ALL SAVED. This PC and GitHub both have ${mine:0:8} on \"leeko\"."
if [ -s "$T/why" ]; then gap; say "LEFT OUT, still only on this PC:"; while read -r l; do say "  $l"; done < "$T/why"; fi
derek=$(grep -cE '^Assets/HardGraft/Scripts/(Game/People|Sim|Anim)/' "$T/names"); [ "$derek" -gt 0 ] && { gap; say "Heads-up: $derek file(s) in Derek's area (People, Sim, Anim) changed. Claude should note them in PROGRESS.md."; }
m=0; while IFS= read -r -d '' f; do case "$f" in Assets/*.meta) ;; Assets/*) [ -e "$f.meta" ] || m=$((m+1));; esac; done < "$T/send"; [ "$m" -gt 0 ] && { gap; say "Heads-up: $m new file(s) in Assets have no .meta yet. Open Unity once, then save again."; }
exit 0
