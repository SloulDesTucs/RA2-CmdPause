================================================================================
                  Command & Conquer: RA2 - CmdPause - README
================================================================================
TABLE OF CONTENTS

 No. | Section
-----+-------------------------------------------------
 1 | FEATURES
 a |----- Tactical pause
 b |----- Controls and hotkeys
 c |----- Display and widescreen
 d |----- Other features
 2 | INSTALLATION INSTRUCTIONS
 3 | OVERVIEW & HOW TO USE
 a |----- Launcher and game selection
 b |----- Tactical pause and menus
 c |----- Camera scrolling
 d |----- Display settings
 4 | COMPATIBILITY & TROUBLESHOOTING
 5 | CREDITS, RIGHTS & DISCLAIMER
 6 | Licenses


--------------------------------------------------------------------------------
1. FEATURES
--------------------------------------------------------------------------------
 a |----- Tactical pause
- Pause and resume a single-player battle with one configurable hotkey.
- Issue orders while the simulation is paused; queued commands execute when play resumes.
- Tactical pause works in Red Alert 2 and Yuri's Revenge.
- A small yellow "Paused" label appears at the top of the battlefield, just left
  of the building/training sidebar, and disappears when you resume.

 b |----- Controls and hotkeys
- Search and customize the game's hotkeys in the launcher.
- Remap Force Move: hold its key while left-clicking a target; it defaults to Alt.
- Force Move has a separate shortcut for each game edition. If its key is already
  assigned in that edition, choose whether to reassign the key or cancel.
- Restore defaults for the selected game and save keyboard changes through the launcher.
- CmdPause shortcuts act only while the selected game is in the foreground.

 c |----- Display and widescreen
- Integrate cnc-ddraw for widescreen display in Red Alert 2 and Yuri's Revenge,
  using separate settings profiles for each game.
- Select display mode, renderer, resolution, and child-window handling in the launcher.
- Choose the monitor's current resolution or another available resolution.
- Automatically configure the selected monitor resolution for the game on launch.
- Scale Red Alert 2 campaign cinematics to the selected resolution.
- Open advanced cnc-ddraw settings or restore the display defaults.

 d |----- Other features
- Delete selected saves from the Save or Load menu with the Delete key.
  A yellow hint and an in-game confirmation are provided in both games.
- Skip startup logos when launching either game (enabled by default).
- Save the selected game edition, installation folder, hotkeys, and display choices.
- Smooth Red Alert 2 keyboard camera scrolling with the included RA2-Camera helper.


--------------------------------------------------------------------------------
2. INSTALLATION INSTRUCTIONS
--------------------------------------------------------------------------------
Step 1: Extract the contents of this ZIP file into a normal folder. The launcher
        and Readme should appear immediately; there is no enclosing package folder.
Step 2: Close any running Red Alert 2 or Yuri's Revenge session.
Step 3: Open “RA2 - CmdPause.exe”. Select the game edition and installation folder.
Step 4: Choose display and hotkey settings, then click “Save & Play”.
Step 5: Keep CmdPause open while playing. Start a single-player campaign or
        skirmish and use the Tactical Pause shortcut shown in the launcher.


--------------------------------------------------------------------------------
3. OVERVIEW & HOW TO USE
--------------------------------------------------------------------------------
RA2 - CmdPause is a launcher and tactical-pause utility for Command & Conquer:
Red Alert 2 and Yuri's Revenge. It lets you pause a single-player battle, issue
orders during the pause, and resume to execute those orders.

A- LAUNCHER AND GAME SELECTION
------------------------------
- Select Red Alert 2 or Yuri's Revenge from the edition menu beside the game path.
  The selection controls the hotkey list, game executable, and display profile.
- The launcher remembers the selected edition, game folder, display options,
  and hotkeys for the next time it opens.
- The startup-logo option is enabled by default. It skips the Red Alert 2 logo
  or Yuri's Revenge's two logos.
- Click “Save & Play” to save current launcher settings and start the selected
  game. Keep the launcher open until the game exits so it can restore display files.

B- TACTICAL PAUSE AND MENUS
---------------------------
- The default Tactical Pause shortcut is Space. Click its key cell to assign a
  different shortcut. This shortcut is handled only while the game is in front.
- During a single-player battle, press the Tactical Pause shortcut to pause.
  Select units and issue movement or other commands while the simulation is held.
- Hold the Force Move key and left-click a target to order selected vehicles to
  move onto it. The default key is Alt; remap it in the launcher if desired.
- Press the shortcut again to resume; queued orders then run in the game.
- Press Esc (or the game's configured Options key) to open the game menu while
  tactically paused. The game can be resumed or quit from that menu without
  first unpausing through the launcher.
- In-game keyboard-file changes are saved only after clicking “Save changes”.
  Back up custom keyboard settings before changing or restoring them.
- Tactical pause and menu hooks target the supported single-player game builds.
  Multiplayer use is unsupported.

Deleting saved games:
- In either game, open Save Game or Load Game and select an existing save.
- Press Del. Confirm Delete to remove that save, or Cancel to keep it.
- The list updates immediately. Empty slots cannot be deleted.
- Deletion permanently removes the selected save file. Keep copies of saves
  you may want later. Keep the source folder beside the launcher.

C- CAMERA SCROLLING
-------------------
- The included RA2-Camera.dll smooths keyboard camera movement in Red Alert 2.
  It is not used by Yuri's Revenge.
- Camera scrolling continues during tactical pause. Yuri's Revenge uses its
  native camera controls while paused.
- Keep the launcher open while playing. The camera helper and pause controls are
  attached to the running game and removed or disabled when the session ends.

D- DISPLAY SETTINGS
-------------------
- The Display section controls display mode, renderer, resolution, and RA2 menu
  scaling. The menu labels are not titled; choose from the lists directly.
- “Monitor resolution” uses the current primary-monitor dimensions. That label
  adapts to each computer's display. The monitor resolution is the default.
- cnc-ddraw is enabled by default. Uncheck it to launch without the wrapper.
  With it enabled, the launcher temporarily installs the matching bundled
  wrapper and per-game INI settings, then restores the original files at exit.
- CmdPause provides the launcher integration and game-specific settings; the
  bundled cnc-ddraw binaries are unchanged.
- Advanced display settings opens the active game's ddraw INI for manual editing.
  Reset display settings restores the launcher's display defaults.
- Fullscreen or borderless fullscreen is recommended. Actual results depend on
  the game's edition, display driver, and monitor setup.
- See “source/Display settings guide.txt” for explanations of widescreen and INI options.
- Keep CmdPause open until the game exits. If Windows or the game is interrupted,
  close the game and start CmdPause again to recover backed-up display files.


--------------------------------------------------------------------------------
4. COMPATIBILITY & TROUBLESHOOTING
--------------------------------------------------------------------------------
Requirements:
- Windows and .NET Framework 4.x.
- A supported Red Alert 2 or Yuri's Revenge installation.
- Use the matching game edition and installation folder in the launcher.

Notes:
- The launcher does not permanently patch the game's executable. Tactical pause
  hooks are applied to the running process.
- Display wrapper files are restored after the game exits. Do not close the
  launcher while a game is still running.
- Single-player campaign and skirmish are the intended modes. Multiplayer is
  unsupported.
- If pause does not activate, confirm that a single-player battle is running,
  the correct edition is selected, and the launcher remains open.
- If the display wrapper does not restore after an interruption, close the game
  and reopen CmdPause to let it restore the saved originals.
- Modifying keyboard files inside Program Files may require Windows permissions
  that allow the launcher to write to the game folder.

Removal:
Close the game and launcher, then delete the extracted CmdPause folder. The
launcher stores per-user preferences under %LOCALAPPDATA%\RA2-CmdPause. Display
files are restored when the game exits normally.


--------------------------------------------------------------------------------
5. CREDITS, RIGHTS & DISCLAIMER
--------------------------------------------------------------------------------
Mod author: Sloul Des Tucs

THIRD-PARTY CREDITS
- FunkyFr3sh and contributors: cnc-ddraw, the display wrapper included in the
  package. See the included cnc-ddraw license notices.
- Microsoft Corporation: Microsoft Detours, included with cnc-ddraw.
- Lode Vandevenne: LodePNG, included with cnc-ddraw.
- OpenAI Codex: development assistance.

Command & Conquer, Red Alert 2, and Yuri's Revenge are trademarks or property
of their respective rights holders. This unofficial fan-made utility is not
affiliated with, endorsed by, or sponsored by Electronic Arts or Westwood Studios.
The package contains no game assets and requires a legally obtained game copy.

This modification is provided “AS IS”, without warranty of any kind. Use it at
your own risk. The author is not responsible for lost data, damaged files, or
other issues resulting from use. Keep backups of custom game settings.


--------------------------------------------------------------------------------
6. Licenses
--------------------------------------------------------------------------------
Third-party license notices for cnc-ddraw and its bundled components are
provided in the “cnc-ddraw” folder. Those notices apply to their respective
components. Red Alert 2 and Yuri's Revenge remain the property of their rights
holders.

Code signing policy: https://github.com/SloulDesTucs/RA2-CmdPause/blob/main/source/CODE_SIGNING_POLICY.txt
