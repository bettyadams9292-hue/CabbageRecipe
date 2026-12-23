#!/bin/bash
# Wait until Unity has compiled and reloaded what was landed last.
for i in $(seq 1 100); do # Unity leaves an assembly alone when nothing it uses changed, so any of ours will do.
  for a in Sim Anim Game Editor; do [ Library/ScriptAssemblies/HardGraft.$a.dll -nt Temp/hg-landed ] && ok=1; done; [ -n "$ok" ] && { sleep 5; echo built; exit 0; }; sleep 1; done; echo "not built"; exit 1
