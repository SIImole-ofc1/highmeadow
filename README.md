# Highmeadow

A cozy farming game set on a grassy alpine meadow, below snowy mountain peaks.
Clear the meadow, grow crops through four seasons, sell your harvest, and make friends with Pebble the goat.

Written in C# with [MonoGame](https://monogame.net). Every picture, the font, the music and the sound effects are made by the code when the game starts, so there are no asset files.

## Installing

Download the newest `Highmeadow-<version>.dmg` from the [releases page](https://github.com/SIImole-ofc1/highmeadow/releases/latest), open it, and drag Highmeadow into Applications. It runs on Macs with Apple chips (M1 and newer).

The app isn't notarized by Apple, so the first time you open a downloaded copy, macOS says it can't check it. Open **System Settings → Privacy & Security**, scroll down, and click **Open Anyway** next to Highmeadow. You only need to do this once.

## Updating

Open **Settings** (on the title screen, or in the pause menu) and choose **Check for updates**. If there's a newer version, choose **Install**: the game downloads it, restarts, and opens the new version. The installed game also checks once each time it starts, and shows a note on the title screen when something new is out. Your farm and settings are kept.

You can also update from Terminal:

```sh
/Applications/Highmeadow.app/Contents/MacOS/Highmeadow --update
```

## Publishing a new version

Every commit gets its own version number (`1.0.<number of commits>`). To publish one:

```sh
git add -A && git commit -m "What changed"
scripts/release.sh
```

In VS Code you can run the task **Release new version** instead. The script runs the tests, builds the app and the installer, pushes the code to GitHub and creates a release with the commit messages as notes. Then **Check for updates** in the game finds it. To build the installer without publishing, run `scripts/build-mac.sh`; everything goes into the `build` folder.

## Running from the code

You need the .NET SDK (11 or newer).

```sh
dotnet run --project src/Highmeadow
```

In VS Code, press **F5** ("Play Highmeadow"). The second launch setting starts straight on the farm with a field of crops, for trying things out. That mode never saves. A copy started from the code can check for updates but can't install them: that only works in the installed app.

Run the tests with:

```sh
dotnet test --project tests/Highmeadow.Core.Tests
```

## Controls

| Key | Action |
|---|---|
| WASD or arrow keys | Walk |
| Space, or left click | Use the tool or item in your hand |
| E, or right click | Interact: harvest, ship, talk to Bruno, refill, pet Pebble, sleep |
| 1–0, -, = | Choose a hotbar slot |
| Q / Tab / mouse wheel | Previous / next slot |
| H | Show or hide the tips |
| Esc | Pause menu |
| M | Mute (volume is in Settings) |
| F11 or Alt+Enter | Fullscreen |

A gamepad works too. Hold Space (or the mouse button) to keep swinging, or to plant seeds as you walk.
With the mouse, you can aim at any tile next to the farmer.

## How to play

- **Farming.** Till grass with the hoe, plant seeds on the soil, and water them every day. A crop only grows on nights after it was watered. When it's ripe it sparkles: press E (or use the scythe) to harvest it.
- **Water.** The watering can holds 40 uses. Refill it at the well by the cabin or at the pond.
- **Selling.** Put things in the shipping bin next to the cabin (hold the item, press E). You're paid overnight.
- **Bruno's seed stall** is down the path to the east, open 9 am to 6 pm. His seeds change with the season.
- **Clearing the meadow.** The axe chops trees and stumps for wood, the pickaxe breaks rocks for stone, and the scythe cuts weeds. Forage (wild leeks, berries, chanterelles, pine cones) can be picked up and sold.
- **Energy.** Tools use energy. Eat hot cocoa, trail mix, goat milk or most forage to get some back, and sleep to refill it.
- **Days.** The clock runs from 6 am. Go to bed in the cabin to end the day: the game saves then. If you're still out at 2 am you pass out and lose a little gold.
- **Seasons.** Each season is 28 days. Crops that don't grow in the new season wither. Rain waters your crops for you, and in winter only frost kale will grow.
- **Pebble the goat** wanders the lower meadow. Pet her once a day. When she trusts you, she gives you milk.

### Crops

| Crop | Season | Days to grow | Seed price | Sells for |
|---|---|---|---|---|
| Radish | Spring | 4 | 15g | 40g |
| Potato | Spring | 6 | 40g | 80g |
| Edelweiss | Spring, Summer | 7 | 55g | 120g |
| Blueberry | Summer | 12, then every 3 | 80g | 50g ×3 |
| Sunflower | Summer, Fall | 8 | 45g | 95g |
| Carrot | Fall | 5 | 25g | 65g |
| Pumpkin | Fall | 13 | 100g | 320g |
| Frost kale | Winter | 8 | 60g | 140g |

## Where things are saved

The game saves to `~/Library/Application Support/Highmeadow/save.json` on macOS (settings go in `settings.json` next to it), `~/.local/share/Highmeadow/save.json` on Linux, and `%LOCALAPPDATA%\Highmeadow\save.json` on Windows.

## Project layout

```
src/Highmeadow.Core/   The rules: world, crops, items, clock, a day ending overnight, saving. No graphics.
src/Highmeadow/        The game window.
  Engine/              Drawing helpers, the pixel font, input.
  Art/                 Every sprite, painted pixel by pixel in code.
  Audio/               The synthesizer, the sound effects and the music composer.
  Play/                The meadow on screen: sky and mountains, world, weather, particles, HUD, menus.
  Scenes/              The title screen and the farm.
tests/                 Tests for the rules.
scripts/               build-mac.sh builds the app and installer; release.sh publishes a version.
packaging/             The Mac app's Info.plist.
```

## Options for development

These never touch your save.

```sh
# Screenshot a moment and quit:
dotnet run --project src/Highmeadow -- --shot out.png --scene play --hour 18.5 --season fall --demo
#   --weather rain|snow   --day N   --pos X,Y   --face 0-3   --hold ITEM
#   --menu shop|pause|settings|controls|sleep|summary|dialogue   --frames N

# Play six days automatically, through the same code as a real player, and print a report:
dotnet run --project src/Highmeadow -- --scene play --bot

# Write every sprite to labelled sheet pages:
dotnet run --project src/Highmeadow -- --sheet sprites.png

# Paint the app icon:
dotnet run --project src/Highmeadow -- --icon icon.png
```
