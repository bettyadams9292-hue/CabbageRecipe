#!/bin/bash
# Wait until Unity has compiled and reloaded what was landed last.
for i in $(seq 1 100); do [ Library/ScriptAssemblies/HardGraft.Editor.dll -nt Temp/hg-landed ] && { sleep 5; echo built; exit 0; }; sleep 1; done; echo "not built"; exit 1
