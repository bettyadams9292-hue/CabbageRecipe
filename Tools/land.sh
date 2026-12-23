#!/bin/bash
# Land a draft stream: bash Tools/land.sh <stream>. Then refresh Unity; Tools/built.sh waits for it to finish compiling.
node Tools/book.mjs free 1 >/dev/null; node Tools/check.mjs "$1" --land; r=$?; node Tools/book.mjs take 1 "world rebuild" >/dev/null; touch Temp/hg-landed; exit $r
