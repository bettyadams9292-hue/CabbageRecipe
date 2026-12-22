# Stream: shell (HUD, title, menus, settings, saves, tutorial, phone, shared screen look)

## Done
| Web (src/ui) | Unity |
|---|---|
| Hud.ts, notifications.ts (bars, trail, recoverable chip, notches, fatigue, VS, boss bar, story row, XP, objective, route, heat/weapon chips, needs badges, notifications, call-outs + painted titles, area banner, combo, damage floaters, red edge, prompt + key caps + submission bar, hotbar, top-right buttons, pussy-out button + shame, speech bubbles, edge markers, message log) | Scripts/Game/Hud.cs, UI/HudFeed.cs, UI/HgElements.cs (slanted bar / chamfered plate meshes), UI/HudModel.cs (extra HUD inputs), Assets/HardGraft/UI/Hud.uxml + Hud.uss + Theme.uss |
| hub.ts storyPauseMenu, outcome.ts, screens.ts controlsScreen, moveList.ts | UI/HudScreens.cs + Screens.uss (Hud.OpenPause, ShowOutcome, ShowKnockedOut, ShowControls, ShowMoves) |
| hub.ts panelScreen/shopRow, venue.ts kit, venueTheme.ts decorate, CharacterSheet.ts confirmScreen | **UI/ScreenKit.cs + UI/Kit.uss** (see below) |
| public/fonts (woff) | UI/Fonts/*.ttf: Inter, Inter Display as shipped; Big Shoulders / Stencil are variable fonts, baked to static 500/700/800/900 and 600/800/900 instances (Unity can't pick a weight axis) |
| public/icons/hg, icons/items, art/titles (webp) | UI/Resources/HG/{Icons,Badges,Items,Titles}/*.png (converted with Windows WIC), loaded with Hud.Art("Icons/bell") |

## ScreenKit (for every stream building screens)
```csharp
var g = new GameScreen();
var page = ScreenKit.Page(g, "The Crown", sub: "Sheila's behind the bar", wallet: ScreenKit.Wallet(), area: "pub"); // or theme: "garage"
page.Tabs(new[] { "Drinks", "Food" }, tab, i => { tab = i; Build(); });
page.Section("Drinks");
page.Row("Pint of bitter", "+5 health", "£4", "Buy", () => Buy(), icon: "Icons/pub");   // go null → grey tag, can't now
page.Note("Bought a pint.");            // feedback line; Note(text, bad: true) in red
page.Done();                            // after (re)building: picks up the choices
Hud.Current.Open(g);
```
Builders: Page(kicker/title/sub/wallet/logo/closeLabel/narrow, theme by name or by area/station as venueTheme.ts),
Section, Copy, Quote, Note, Row, Button (Tone.Primary/Cost/Danger/Quiet, go null = disabled), ActionButton (bottom row),
Tabs, Chips, Stats, Bar, Item (raised card), Grid + Tile (item icon tiles), Rebuild (clear body + choices),
ScreenKit.Confirm(title, body, yes, no, onYes, onNo), ScreenKit.Themes / VenueFor / Wallet.
Keyboard, pad and mouse focus come from Hud.Open (the focused element gets `.focused`; the kit draws its ring).

## Checked how
- Edit-mode preview without play mode: `HudPreviewWindow.Demo("roam" | "fight" | "pause" | "outcome" | "controls" |
  "moves" | "kit")` (editor only) draws the HUD over a render of the main camera; `HudPreviewWindow.Save(path)` grabs the
  screen (crop Rect(10, 80, 940, 529)). Compared with the web game at the same state (computed CSS values were read from
  the running web game with the same sample data).

## Next
1. HUD in the real game vs the web HUD (interact prompt shape, enemy bars, boss bar, banner, notifications, combo,
   bubbles, edge markers).
2. Title + main menu (screens.ts mainMenu, menuScene), new game → creator (CharacterCreator.ts, look via an interface),
   saves, settings (save/Settings.ts, applied), inventory, character sheet, profile, tutorial/*, phone shell (ui/phone/*).
