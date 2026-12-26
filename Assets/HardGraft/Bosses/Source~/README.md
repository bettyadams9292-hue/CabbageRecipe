# The bosses' bodies

Hard Graft's own people, built by the web game's own character builder to the looks in `Resources/Data/bosses.json` (same
source as everyone in `Imported/People`; nothing new was brought in). `<id>.glb` and `.json`; `<id>_<n>` is who they are
from their nth phase on, for the ones who take something off.

To make them again: start the server, open `http://127.0.0.1:5198/?shot=area&id=alleys`, and in the page's console run
`await __bosses()`. Only `Bosses/Resources/Bosses` is written to.

    node <street-fight-uk>/node_modules/vite/bin/vite.js --config "Assets/HardGraft/Bosses/Source~/bosses.config.mjs"
