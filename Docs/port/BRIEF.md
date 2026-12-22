# Rules for everyone working on the port (read PORTING.md too)

- Web game (read only, never edit): `C:\Users\Derek\Desktop\HardGraft\street-fight-uk`. Never open supabase_password.txt.
- Read Docs/ARCHITECTURE.md first: it decides who owns what and how code lands (Drafts + Tools/check.mjs).
- Unity project: `C:\Users\Derek\HardGraft`. Edit ONLY the files your brief gives you. Need a change elsewhere? Put it
  in your report as an exact request. Do not commit, push, or switch branch: the main session does.
- One Unity editor is shared. Write whole, compiling files (write big new files in one go; never leave a reference to
  something you haven't written). If your file breaks the build, fixing it comes first. Batch your edits, then refresh
  once: every recompile stalls everyone.
- Unity tools: ToolSearch `select:mcp__unity-mcp__Unity_RunCommand,mcp__unity-mcp__Unity_GetConsoleLogs`. "Unity not
  detected" means it's importing or compiling: `sleep 30`, try again. RunCommand can't use System.Reflection,
  Newtonsoft, HashSet or Regex; GetInstanceID is an error.
- Play mode is shared as well and now ticks in the background. Use it only for a short check: look first
  (`EditorApplication.isPlaying`), keep it under a minute, always `ExitPlaymode()`. The player's save is
  `%USERPROFILE%/AppData/LocalLow/DefaultCompany/HardGraft/hardgraft_save.json`: copy it before you play and put it
  back after. Most checks don't need play mode: logic runs from RunCommand or edit mode.
- Never save the scene (Brack.unity) unless your brief says so. Destroy your temporary objects.
- Scratch and screenshots: `C:\Users\Derek\AppData\Local\Temp\claude\s\277570337850\scratchpad\<stream>\`. Look at your
  own screenshots before saying something looks right.
- Useful code: GameSystems.cs (your entry point), GameSession.cs (cash, xp, flags, inventory, toasts), Areas/ (fights,
  loot, doors), LevelData.cs, HGAssetLibrary.cs (models by role), FightWorld.cs, UI/GameScreen.cs + Hud.Open, HudModel.cs,
  PlayerInput.cs, CharacterLibrary.cs + HumanRigView.cs (people), Sim/ (combat), Anim/ (animator).
- Screens use the game's own look: classes in Assets/HardGraft/UI/*.uss (ported from src/ui/*.css), fonts and art there.
- The account has a usage limit that can stop you without warning. Work in finished slices, and keep
  `Docs/port/<stream>.md` current as you go (done, checked how, next), so you or someone else can carry straight on.
- Work economically: read what you need (grep first, then ranges), don't dump big files or logs, no narration.
- Report at the end in under 40 lines: what works now, how you proved it matches the repo, what's left, requests.
