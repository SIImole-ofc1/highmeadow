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

Every commit gets its own version number: `1.0.0` to `1.0.99`, then `1.1.0` to `1.1.99`, then `1.2.0` and so on, counting commits. To publish one:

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
| WASD or arrow keys | Walk (hold Shift to run) |
| Space | Jump: over bushes, rocks, logs, fences and narrow streams, and down or up a ledge. Night monsters can't touch you in the air. Press it again in the air for a magic **double jump**, high enough to sail over trees, boulders and big rocks (never buildings or walls) |
| F | **Super swing**: the farmer whirls round in a cartoon cloud of dust, the sword flashing out of it and stars flying off, hitting every monster close by (twice your best sword's damage, at least 6). Once every 30 seconds: the flaming button right of the hotbar fills back up and chimes when it's ready |
| Ctrl / Command | Dodge roll: a quick tumble two tiles forward (the way you're walking, or facing). Blows pass over you mid-roll |
| Mouse | Aim at any tile up to 4 tiles away |
| C, or left click | Use the tool or item in your hand. Hold it with a sword to keep slashing |
| E, or right click | Interact: harvest, ship, talk, open doors and chests, pet animals, sleep |
| Hold C or E with the watering can | Water every dry patch in reach, one after another |
| Hold right click | Action wheel: interact, backpack, craft, build, clothes, sit, wave, menu, and your starred items |
| F in the backpack | Star an item for the action wheel |
| T | Raise or lower the torch in your other hand |
| K | Level-up tree: spend skill points on perks |
| Tab or I | Backpack: your bag, crafting, decorations, building and clothes (1-5 or Q/E switch tabs) |
| 1–0, -, = | Choose a hotbar slot |
| Q / mouse wheel | Previous / next slot |
| H | Show or hide the tips |
| Esc | Pause menu (save, achievements, level-up tree, settings, controls, quit) |
| M | Mute (volume is in Settings) |
| F11 or Alt+Enter | Fullscreen |

A gamepad works too. Hold C (or the mouse button) to keep swinging, to plant seeds as you walk, or to place fences one after another.

The game fills your screen at any size. **Settings → Zoom** makes everything, the HUD included, bigger or smaller.

**Settings** has five tabs (switch with Q and R, Tab, or a click):

- **Sound:** master volume, music, music style, now playing, effects, ambient sounds (wind, rain, fire), menu sounds, and whether the game goes quiet when its window isn't in front.
- **Screen:** fullscreen, zoom, brightness, night light (lifts the dark at night), lighting, vsync, frame rate (30, 60, 120 or no limit), an FPS counter, screen shake (off to strong) and how many particles.
- **Game:** night monsters, boss entrances, hit pause, always run (Shift then walks), how closely the camera follows, pausing when the window isn't in front, and shorter loading screens.
- **Interface:** minimap, 24-hour clock, the game's own pointer (a white mitten, with sparks where you click), click sparks, and damage numbers.
- **Updates:** check for and install new versions.

Every list in the game (worlds, shops, crafting, waystones, settings) scrolls smoothly, with a scroll bar on its side you can drag.

## How to play

- **Title screen.** You're in a dim, cosy room. On the left stands a tall bookshelf. On its top shelf is the game's name, **Highmeadow**, in big cream pixel letters with "a cozy farm in the mountains" underneath; it tilts slowly from side to side and now and then swells and settles. Below it the menu is a row of books on compact shelves, and ordinary shelves of books fill the rest of the case (Continue, Worlds, New world, Settings, Quit): the one you point at slides out and its title glows. On the right, a wide window looks out on the valley, and on its sill candles flicker beside a sleeping cat and a pot plant. Some days it's raining out there, with beads of water gathering on the glass and drops running down it; some days it's snowing, and frost creeps across the panes. The game's icon is the Highmeadow logo.
- **Worlds.** On the title screen, **New world** asks for a name and a seed (leave it, type your own or roll one), then how the world plays, then lets you choose how your farmer looks and a starter outfit. How the world plays:
  - **Season to begin in:** spring, summer, fall or winter. You start with seeds that grow in it.
  - **Gold to begin with:** from 0 to 5,000g (500g is the usual start).
  - **Difficulty:** *Relaxed* (monsters hit half as hard and come out less, work tires you a quarter less, fainting costs no gold), *Normal*, or *Hard*. On Hard, monsters hit twice as hard, take more beating, move a quarter faster and come out in twice the numbers from dusk. Every kind comes from the very first night, and a torch in your hand doesn't scare them. About one in seven is a champion (see below). Sleep mends only half your hearts, the shipping bin pays four fifths, work tires you a quarter more, and fainting costs a fifth of your gold, up to 1,000g.
  - **Keep items when you faint:** on, you wake at home with everything; off, all you carried is left in a satchel (or two) where you fell, shown pink on the minimap. Open it to take your things back; empty, it crumbles away.
  - **The valley** (the next page): the **length of a day** (10, 15, 20 or 30 real minutes from 6 am to 2 am), **crop growth** (Slow: crops sometimes skip a night; Fast: watered crops often grow two steps), **selling prices** (50% to 150% of the usual; Hard takes a fifth off on top), **rain and snow** (seldom, normal or often), the **starting kit** (Basic, or Handy: a copper hoe and watering can, 30 wood and 30 stone), and **monsters grow with you** (on by default: see Night monsters).
  - **Worlds** lists every farm you've made; **Continue** opens the last one you played.
- **Saving.** The game saves each night when you go to bed. You can also save any time from the pause menu, or **Save and quit**.
- **Farming.** Till grass with the hoe, plant seeds on the soil, and water them every day. A crop only grows on nights after it was watered. When it's ripe it sparkles: press E (or use the scythe) to harvest it.
- **Water.** The watering can holds 40 uses. Refill it at the well by the cabin or at any water. Hold the button and the can walks through the field by itself: each dry patch in reach gets watered once, and wet soil is skipped.
- **Selling.** Put things in the shipping bin next to the cabin (hold the item, press E). You're paid overnight. Almost everything sells, including tools, swords, staves and clothes (only watering cans and fishing rods don't). Better tools fetch more: old ones a few gold, gold ones a few hundred. A tool or a weapon asks first: use the bin a second time to ship it.
- **Bruno's seed stall** is down the path to the east, open 8 am to 6 pm. His seeds change with the season. Once you've built a coop or a barn, he also sells chicks, lambs and calves.
- **Travelling merchants** ride the road along the bottom of the map every few days with a horse and a wagon. They sell clothes you can't get anywhere else (66 pieces in all: caps, beanies, straw hats, flower wreaths, headscarves, Alpine felt hats, berets and rarer hats; tunics, sweaters, embroidered linen shirts, overalls, laced bodices, dresses, robes and jerkins; trousers, shorts, skirts and long skirts; boots and wooden clogs; and cloaks), plus curios and next season's seeds. Press E to see their wares; clothes can be tried on before you buy. The wagon rolls in at a steady walk and eases to a stop: its wheels turn with the road, the horse clops along in a four-beat walk, and the merchant drives from the front seat, hops down to set up shop, and climbs back up to leave at dusk. While it stands, the horse grazes and the wagon's stove smokes.
- **The world.** Every new world is a valley grown from its seed, 50 tiles from the peaks to the bottom and endless from west to east. Meadows, pine and birch woods, oak groves, lakes, flower fields, highlands and stony quarries follow each other along a winding road, with terraces and stairs up the slopes. Walk towards either end and the valley keeps growing ahead of you, 160 tiles at a time, with new land, lakes, quarries and villages (with new villagers) along the same road. Now and then a valley has a river: it rises under the terrace cliff and winds down to the bottom of the valley, with a bridge wherever the road or a path crosses it (about one new valley in three, and one stretch in five as the valley grows). Little animations everywhere: a felled tree tips over slowly, then faster, and crashes down in a puff of dust; food is raised to the mouth and bitten away with crumbs flying; crops come up out of the earth in a puff of soil; jumps and landings kick up dust; and rocks crack apart in clouds of stone dust. More variety everywhere: six kinds of bush (two green, lilac, white-flowered, holly with red berries that keep through the snow, and golden); hens that come white, brown or black, sheep white, black or fawn, and cows black-and-white, brown or red; sparrows, robins and blue tits hopping about; villagers and travellers with curls, bobs and mohawks and the odd dyed head of blue, rose or green hair (all of which you can pick for your farmer too); and castles with dining rooms and statue galleries, crypts with bone-lantern shrines. Three newer lands turn up along the valley too: **marshes**, full of little ponds, reeds and rushes under weeping willows, with the grass a deeper, bluer green; **maple woods**, where the maples are red and orange all year, fallen leaves lie in the grass and red leaves drift down around you; and **blossom groves** of pink cherry trees, with petals drifting on the air from spring to fall. Each land's trees seed themselves there, and felling one sends its own leaves flying. The same seed always grows the same valley, and everything you build stays where you left it. Worlds made before version 1.0.7 keep their original map; later worlds start growing at both ends from version 1.0.25.
- **Villages.** Little villages of two rows of cottages, and the odd lone cottage, sit along the road. Each village is built in the style of one part of Europe, and next-door villages are never the same: **German** half-timbered houses with steep red roofs, **Ukrainian** whitewashed cottages under thatch with blue trim, **Polish** highland log houses with tall shingled roofs, **Dutch** brick houses with stepped gables and striped shutters, **Nordic** red or ochre timber cabins with white corners and turf roofs, **Alpine** chalets with wide eaves, balconies and flower boxes, and **Mediterranean** pale stucco houses with terracotta tiles and arched doors. Every style comes in two colourings, mixed along the street, and all of them get snow in winter. Each household keeps its own odds and ends by the front wall (a woodpile, barrels and crates, a flower planter, a water butt and bucket, sacks of grain, a chopping block with the axe still in it), and some have a washing line flapping beside the house on fine days. Smoke curls up from the chimneys in the mornings and evenings, and all day once the weather turns cold or wet (from your own cabin too). The road changes as it goes: cobbled through the villages, flagstones over the highlands and quarries, churned mud and puddles through the marshes, and two worn cart ruts everywhere else. Where one surface meets another they blend over a ragged edge, with a few loose stones straying across, rather than a hard line. New villages take names from their region (Lindenbach, Kalynivka, Jodlowa, Molendam, Fjellvik, Edelbach, Olivella and many more), shown under the village name as you walk in ("A Nordic village"). Villages in older worlds keep their names and are rebuilt in a region's style when the world loads. Villagers leave home in the morning, wander about, and go in at dusk (most stay in on rainy days). Press E to talk: the first chat each day makes you better friends, and good friends sometimes have a small gift. Bakers, smiths, florists, fishers and traders sell their own things and pay more than the shipping bin for what they like. They keep real shops at home: the **bakery**, **smithy**, **flower shop**, **tackle shop** and **general store** each have a striped awning over the shop window, their goods set out on the counter (loaves, pies and buns with the steam still rising; ingots and horseshoes; pots of flowers; fish laid out; jars, crates and sacks), a painted sign hung out on a bracket and a chalkboard by the door. Shops are open from 8 am to 5 pm, rain or shine, with the shopkeeper behind the counter; after closing the awning is rolled up and the board turned to bare wood. Walk up close and the shop's name and hours show over the sign. Every town has a bakery (older worlds get one too, opened by a neighbour), with bread, buns, cookies, flour and sugar always in, and four of the day's bakes that change every morning: tarts, cakes, strudel, waffles, pies, pizza, sandwiches, and seasonal things like strawberry cake in spring, pumpkin pie in fall and hot cocoa in winter.
- **Land.** You can till and build only on your own land: the homestead around the cabin to start with. Each village elder sells more. Choose the plot with the arrow keys (Shift + arrows resizes it) or drag it with the mouse; H jumps next to land you already own. Wild land costs 18g a tile, land near a village 30g. Your land shows as a dotted gold outline while you build.
- **The action wheel.** Hold the right mouse button to open it, point at a choice and let go: interact with what you were pointing at, open the backpack, craft, build, change clothes, sit down (or stand up), wave hello (villagers nearby wave back), or open the menu. A quick right click still talks, harvests and opens things. In the backpack, press F over an item to star it: up to eight starred items sit round the outside of the wheel, and choosing one puts it in your hands.
- **Taking it easy.** Press E at a bench or a chair to sit on it, and any key to get up. Stand still for a while and the farmer sits down: on the grass outdoors, or on the floor at home (the action wheel's **Sit** works anywhere). They blink, crouch to pick crops and plant seeds, kneel to scoop water from a lake, and pour a stream from the watering can. Things you pick up fly into their hotbar slot.
- **Getting about.** Each time the game starts, and each time you open or make a world, a loading screen shows one of 58 paintings of the valley (dawn over the peaks, golems with burning red eyes, the hollow king rising in fury, villagers by their cottages, dragons, castles in thunderstorms, blossom groves, campfire suppers and many more), painted fresh while you wait: leaves and boughs framing the scene, light glowing through, dust, fireflies or embers drifting in the air, all laid on in small pixel dabs. It fills the right of the screen with no frame, drifting slowly closer and melting softly into the dark on its left. There, under a big orange **Tip:**, is one of 119 tips (another comes in if the wait is long), and along the bottom the little farmer walks the white progress bar, tapping a foot, looking about, yawning and sitting down for a nap whenever the loading stalls, and jumping for joy when it's done. The screen waits for you: press any key (or click) to go on. Going through a door fades to a short card naming where you're headed, and walking into a new place (a village, a pine forest, your own land) shows its name at the top of the screen.
- **Waystones.** A standing stone with a glowing rune waits beside your cabin, and more can be made at the workbench (20 stone, 2 copper bars, 2 coal) and set anywhere outdoors. Press E at any waystone to open the list of them all: starred stones come first, then from west to east, with how far each one is. Choose one to travel there: the farmer rises away in a column of light, the screen flashes pale with the stone's name, and they step out beside the other stone. In the list, R renames a stone, F stars it, and Delete takes it back into your backpack. New stones are named after the place they stand in.
- **Clearing and mining.** The axe chops trees and stumps for wood, the pickaxe breaks rocks for stone, coal and ore, and the scythe cuts weeds for fiber. Coal and copper turn up in the highlands; iron, gold and crystal are up in the quarry, and need a copper or iron pickaxe. Mined ore grows back where it was after a few nights (3 for coal and copper, 4 for iron, 5 for gold and crystal), and highlands mined bare slowly fill up again, so mining never runs dry.
- **Jumping.** Press Space while walking into something low (a bush, a rock, a log, a stump, a fence, a chest) and the farmer hops over it to the other side; a stream a tile or two wide can be cleared the same way. Jump toward a cliff edge to drop down it, or jump at the foot of one to scramble up onto the ledge, so the stairs aren't the only way between the terraces. Trees, walls, buildings and wide water still stop you. Land on tilled soil with nothing planted in it and you tread it back into grass.
- **A lively backpack and hotbar.** The backpack springs up when you open it, its pictures popping in one after another, and drops away when you close it; tabs slide in from the side. Move the mouse over the slots and the items swell under it, like a dock on a Mac. Anything you move glides to where it goes and lands with a little bounce, and a stack you pick up follows the mouse smoothly. The hotbar works like a dock too: its slots grow as the mouse passes over them, nudging their neighbours aside, with the item's name above the one under the mouse, and the selection frame slides from slot to slot. Anything new you pick up is framed in gold: in the hotbar it twinkles for two seconds as it lands, and in the backpack its slot keeps a still gold frame (after two seconds of twinkling when you open it) until you close the bag, so new finds are easy to spot.
- **Torches.** Torches live in the torch slot, just left of the hotbar (and in the backpack under your farmer, as the "torch hand"). With one there, the farmer lights a torch in their other hand at dusk and puts it away at dawn (from the side they hold it out in front, lighting the way), so both tools and light are at hand; sparks drift up from the flame and night slimes keep their distance (gnomes and skeletons are bolder). Press T to raise or lower it yourself until the light next changes. Press G to set a torch from the slot down on the tile you're aiming at, where it burns all night to light your way or keep slimes off your crops. Tap a set-down torch with the axe or pickaxe to put it back in the slot.
- **Crafting.** Open the backpack and go to **Craft**. Torches, fences, gates, chests, a campfire, a workbench and a furnace are made by hand. Smelt 5 ore and a coal into a bar at the furnace. Stand by the workbench for better tools, swords, a fishing rod, lamp posts and furniture, and by a campfire to cook. The chips under the recipe list (or Left and Right) sort it: all recipes, food, tools, magic, home or materials.
- **Better farm tools.** At the workbench: a copper hoe (2 copper bars, 5 wood) tills two patches in a row the way you face, an iron hoe three; a copper watering can (3 copper bars) waters two in a row, an iron can three (both work with the Wide Can perk too); the iron scythe cuts the patch you aim at and all eight around it, weeds, flowers and ripe crops alike. Gold axes and pickaxes (3 gold bars, 5 wood) are the strongest yet, and a gold sword (4 gold bars and an iron bar) hits for 8. Smiths sell the copper hoe and can.
- **Cooking and sweets.** Grind 2 wheat into flour by hand, and boil sugar cane into sugar at a campfire. Then cook bread, tomato soup, beet soup with a swirl of cream, potato dumplings, pancakes, garden salad, porridge and fisher's pie, or make sweets: sugar candy, toffee, cookies, honey cake, strawberry jam and strawberry cake, pumpkin pie, candied hazelnuts, snow cream (fresh snow, milk and sugar), syrup waffles, berry strudel, sweet buns and panna cotta. Recipes that need milk take goat milk too. Milk makes cheese, and with hunted meat there are hearty meals: roast meat, venison steak, burgers, pizza and salami pizza, salami, sandwiches, rabbit stew, hunter's stew, roast duck with berries, meat pie, goulash, bacon and eggs and jerky. More soups and snacks come from the garden: pumpkin, carrot, kale, leek and fish soup, fries and blueberry muffins. Recipes that say "any meat" take whatever you hunted. Bakers sell bread, cookies, sweet buns, honey cake, flour and sugar.
- **Building.** **Build** in the backpack lets you put up a second house, a chicken coop or a barn. Move the outline with the arrow keys or the mouse, and press C or click to build.
- **Sprinklers.** At the workbench, make a water pump, water channels and sprinklers. Set the pump right beside a lake, a stream or the well, then lay channels from it: they join up with each other by themselves, and you can see the water running along them once the pump fills them. Each sprinkler on the water (copper: the 8 patches around it; iron: everything within 2 tiles) waters the soil every morning, spraying from dawn until half past seven, and gives a first spray as soon as it's connected. Channels and sprinklers can go on tilled soil; walk over channels freely, and tap any part with the axe or pickaxe to pick it up.
- **Decorations.** The backpack's **Decor** tab makes things to build with. Stone, brick and timber walls and clipped hedges join up with their neighbours into long walls, corners and enclosures (monsters can't get through them, and you can't jump them); cobblestones, brick paving and plank floors join up into paths, yards and decks you walk over. There are ornaments too: stone pillars, an owl statue, a splashing fountain, flower planters that change with the seasons, barrels, crates, a garden bench, a fluttering banner, a bone lantern with a cold green flame (made from skeleton bones) and a violet shadow lamp (from slime essence). Most are made at the workbench; bricks are fired in the furnace. Tap any of them with the axe or pickaxe to pick it up again.
- **Homes.** Walk through a door to go inside. Furniture (beds, tables, chairs, rugs, lamps, a fireplace, a wardrobe and more) can be placed indoors or out; tap it with the axe or pickaxe to pick it up again. Use the wardrobe, or **Clothes** in the backpack, to change outfits.
- **Animals.** Chickens lay eggs, sheep grow wool and cows give milk. They go out to graze on sunny days and come home in the evening. Pet them every day.
- **Fishing.** Face water with the rod and press C to cast. When the bobber dips, press again to strike, then hold the button to lift the green bar and keep the fish inside it until the catch meter fills.
- **Screen.** The camera keeps the farmer in the middle of the screen. A minimap of the valley around you (trees, roads, water, fields and houses, with a frame showing what's on screen) sits top left; in Settings you can move it to any corner or turn it off. Top right: the date, the time and how many days until the next season begins, then your gold and your hearts. Along the top of the hotbar runs the green XP bar with your level above it. The tool you have selected is carried small in your hand and swung at full size.
- **Levels and the level-up tree.** Nearly everything earns XP: felling trees, breaking rocks, mining ore, harvesting, planting, foraging, crafting, building, fishing, beating monsters, collecting eggs, milk, wool and honey, and the first chat of the day with a neighbour. Little green orbs fly from where you earned it into the bar. Fill it and you level up: a ribbon drops in, fireworks burst and confetti falls, and you get a skill point (two every fifth level). Each level needs a little more XP than the last, quickly at first and gently after level 10. Press **K** (or choose **Level-up tree** in the pause menu) to spend points.
  - **200 perks on ten branches.** Each branch is a page with a tab along the top; turn pages with **Q** and **R** (or the shoulder buttons, the number keys, the mouse wheel, or by walking off the edge of a page with the arrows). Every page has four paths of five perks, and each perk needs the one above it. The last perk on a path has a gold frame and is the biggest step. A green dot on a tab means there's something you can learn there now. The panel on the right says what the chosen perk does, and how much its kind adds up to so far.
  - **Farming:** Watering (Swift Can, Deep Can, Wide Can, then a bigger can and dewy nights), Soil (crops more often grow two steps in a night; Rich Soil is here), Harvest (more often one crop more; Big Harvest is here), Seeds (seeds sometimes aren't used up, and more XP from farm work).
  - **Crafting:** Plans (Garden, Cottage and Keeper's Plans for new workbench things, then a chance of making one more), Workshop (one more, or the ingredients spared), Furnace (an extra bar now and then), Tools (an axe or pickaxe blow sometimes counts twice).
  - **Gathering:** Woods (Woodcutter, then more wood), Stone (Miner, then more stone), Ore (one more ore from a vein), Forage (Keen Eye, then forage and berries in twos more often).
  - **Vitality:** Hearts (Tough, then up to three and a half hearts more), Energy (Stamina, more energy, and work that tires you less), Recovery (health that comes back on its own, and food that does more), Speed (Fleet Foot, then faster still).
  - **Magic:** Mana (Deep Well, then more), Flow (Quick Mind, then faster still), Power (Spellcraft, then spells that hit harder), Grace (Frugal Casting, stronger mending, cheaper spells).
  - **Combat:** Blade (Swordplay, then harder blows), Precision (a chance of a double-damage blow, shown in gold with a "!"), Slayer (more damage to golems, brutes and champions), Warrior (blows that split shields and go through, and health back from every win).
  - **Defence:** Armour (less damage from every blow, at most half), Evasion (a chance to dodge a blow altogether), Rolling (roll again sooner), Wards (less from fire and bombs, and from arrows and boulders).
  - **Country:** Angling (Quick Bite, then bites sooner still), Reeling (a bigger catch zone, and sometimes two fish at once), Herding (extra hearts from petting, and more eggs, milk and wool), Outdoors (more energy, and work that tires you less).
  - **Trade:** Selling (everything sells for more, at the bin and to neighbours), Bargains (shops charge less), Friends (friendships grow faster), Fortune (more gold from gnomes, coins from other monsters, and sometimes twice the loot).
  - **Explorer:** Scholar (more XP from everything), Torchlight (your torch lights further), Treasure (old coins in ruins are worth more), Wayfarer (a bit of everything for long walks).
  - Perks learned before the tree grew are all still there, in the same branches.
- **Day and night.** A day lasts 15 minutes from 6 am until 2 am (or what you chose for the world), and the night runs on at the same pace until 6 am, but the light changes with the season: summer days last 11 minutes and night falls at 9 pm; spring is 10 and 5; fall 9 and 6; and in winter it stays dark until half past 7 and night falls at half past 5, so the nights are longer than the days. Nights are foggy, with fires burning on the hills. Lamps and windows glow warmly, wavering a little and blinking now and then. Carry a torch or place lamp posts, campfires and braziers to see.
- **Light and colour.** The world is drawn through shaders: lamplight warms and brightens what it falls on and hazes the air around it, flames, windows and lanterns glow softly, and the whole picture is coloured for the moment: fresh green in spring, warm and rich in summer, golden in fall, cool and pale in winter, golden at sunrise and sunset, blue in the shadows at night, greyer in the rain, and warm like lamplight indoors, with the corners gently shaded. If the shaders don't run on a computer, or you'd rather not have them, **Lighting** in Settings switches to the simple look.
- **Water.** Lakes and rivers move: wave crests roll slowly across them, foam laps in and out along the banks and the sun glints off the water; deep water is darker than the shallows. Walk into the shallow edge of a lake or a river to wade: the water comes up to your waist, you move slower, and every step splashes and sends rings across the surface. The middle is too deep to wade. Jump into the shallows for a big splash. Rain makes rings on the water, and ducks leave rings behind them. In winter the water is ice.
- **Bridges.** Make a bridge at the workbench (8 wood and 2 stone for two) and set it on any water: a lake, a pond or a river. Bridges join up with their neighbours, with rails along the open sides, so you can build a walkway right across deep water and fish from it. Tap one with the axe or pickaxe to pick it up again.
- **Light and depth.** Everything that stands up casts a shadow in the sun: long and leaning west in the morning, short at midday, long and leaning east in the evening, faint under cloud and gone at night. Houses, castles and crypts show their sides as you pass: walk to the left of a house and you see its left wall, to the right and you see its right wall. The side facing the sun is lit; the other is in shade.
- **Night monsters** come out after 9 pm (10 pm on Relaxed, at dusk on Hard; you can turn them off in Settings) and fade away at dawn. Lamps, campfires, braziers, torches set on the ground and lit windows keep them all off, so a well-lit farm is safe.
  - Now and then a monster shrieks when it first catches sight of you (a slime's gurgling squeal, a gnome's cackle, a skeleton's rattling scream), with a red "!" over it. Not every one does: some come on quietly.
  - **Slimes** hop after you and bump into you. They're shy of the torch in your hand too. They drop shadow essence, which goes into the crystal sword.
  - **Gnomes** turn up from the second night. They're quick: they circle you, crouch with a giggle, then dart in with a thorn and scamper off. They drop a few coins, and now and then some ore.
  - **Bats** flutter in from the third night: they loop round your head, then fold their wings and swoop. Frail, but quick and hard to pin down. They leave shadow essence.
  - **Grey wolves** hunt in packs of two or three from the fifth night. They lope round you at a distance; one drops into a crouch with a growl, springs in with a bite and wheels away. Wolves drop bones, and sometimes wool.
  - **Crypt ghosts** drift in late at night from the sixth night, and haunt the crypts. They're see-through and float straight through walls. Up close a ghost opens its mouth in a wail and rushes you. Banished, it leaves shadow essence and now and then a crystal.
  - **Dark mages** come late at night from the seventh night (or level 5), and lurk in castles. They keep their distance and raise their staff, and an orb of violet light gathers before they loose a bolt that bends toward you. Get close and they blink away in a swirl of sparks. They carry a purse of gold, shadow essence and sometimes a crystal.
  - **Skeletons** climb out of a heap of bones from the fourth night, late at night. They're slow but tough. They raise their weapon with a rattle and bring it down. Hit one while its weapon is up to knock it off balance. Beaten, they fall apart into bones: sell them, or make bone lanterns. They come in five kinds, the harder ones arriving night by night (or sooner at a higher level):
    - **Plain skeletons** (plum scarf) swing a bone club for a whole heart.
    - **Cutthroats** (red bandana) are quick and frail: a short wind-up, then a lunge with a knife for half a heart. They sometimes leave copper ore.
    - **Shield skeletons** (iron cap, blue scarf) carry a round plank shield. The first blow only breaks it, with a crack and a "Shield!"; the next one gets through. They leave the planks behind as wood.
    - **Archers** (green hood) keep a bowshot away, backing off if you come close, then draw and shoot an arrow for half a heart. Arrows stop at walls. They're frail up close.
    - **Brutes** (horned helmet) are half as big again and very tough. Up close they slam for a heart and a half. From further off they stop and **flash red for two seconds**, then throw a **bomb** or a **fire bottle** at your feet, with a red ring showing where it will land. A bomb goes off a moment after landing; a fire bottle leaves the ground burning for a few seconds. Bombs and flames hurt monsters too. Brutes leave coal, extra bones and often iron ore.
  - **They gang up.** With two or more on you, the nearest keeps you busy in front while the others circle round to your back and sides, where the sword doesn't reach, and only strike once they're there (or have waited long enough). A lone one comes straight at you until you hit it, then tries to get behind you too. Slimes hop for your back, and gnomes circle round before they dart. Turn to meet them, or roll out of the ring.
  - **They grow with you.** With *Monsters grow with you* on (the default), every level you gain makes the night's monsters tougher (7% more health a level, up to 2½ times), harder-hitting (4% a level, up to twice) and a little quicker, with more champions, one more about at once every five levels (up to four more), and more archers, shields and brutes among the skeletons. From level 3 skeletons come from the first night, and from level 6 at any hour of it.
  - **Health bars.** A monster that has spotted you, or that you've hit, wears a little forged health bar over its head: a dark iron frame with rivets and bronze end caps (gold for a champion), filled with red. Each blow leaves a pale strip of the health it just lost, which holds for a moment and then drains away down to the new mark, so you can see how hard you hit. Bosses keep their great bar along the bottom of the screen instead.
  - **Champions** are bigger, glowing red with red eyes: twice as tough, and their blows land half as hard again. One in twenty-five monsters is a champion on Normal, about one in seven on Hard, and none on Relaxed. Beating one gives double XP and loot, and counts towards the Champion's Bane achievement.
  - **The sword.** Hold C or the left mouse button to keep slashing, back and forth. You can walk (a bit slower) and even jump while you swing. It turns toward the mouse, the way you're walking, or the nearest monster. Each blow lands with a short freeze, a flash and a number, and pushes the monster back. Better swords hit harder: wooden 2, copper 4, iron 6, gold 8, crystal 10. Jumping or a dodge roll gets you clear of a blow, an arrow, a bomb's blast or the flames.
  - **Magic.** Wands and staves cast spells, paid for with mana: the blue bar beside the energy bar, which shows once you carry one. Mana fills back up by itself in 40 seconds, and all of it overnight; a mana tonic (2 from a campfire, from mint and shadow essence) gives 40 back at once. Hold C or the left mouse button to cast where the mouse points, or the way you're walking, or at the nearest monster. All are made at the workbench from wood, bars and shadow essence:
    - **Spark wand** (4 mana): a quick, crackling bolt that hits for 3.
    - **Frost staff** (7 mana): an ice shard that hits for 3 and slows a monster to half speed for a few seconds.
    - **Fire staff** (10 mana): a slower fireball that bursts on everything near where it lands, for 5 each.
    - **Mending staff** (18 mana): two hearts back, on the spot.
    - **Bloom staff** (20 mana): crops on the patch you aim at and the eight around it grow a step (each once a day).
- **Hearts.** Ten hearts under the gold show your health (more with the Hearts path of the level-up tree; past ten they stack into a second row). Monsters take half a heart (a skeleton's club a whole one, a brute's slam or bomb one and a half, and burning ground half a heart each time it licks you). Food mends about a heart for every 20 energy it gives, and a night's sleep mends them all. Below 30% of your hearts, blood creeps in from the edges of the screen and you hear your heartbeat, faster and louder the worse it gets. If they run out, you die, for a while: the picture sinks into the dark like a dying old tape, blood closes in, "You died" fades in in red with one of a few hundred lines typed out beneath it ("Life does not end here.", "You can still continue."...), and a heart cracks in two. Click the heart (or press E) to mend it, and you wake again: a neighbour carries you home, takes a tenth of your gold (up to 250g; it depends on the difficulty), and you wake with half your hearts and half your energy.
- **Castles and crypts.** Out along the valley, well away from home and the villages, stand old ruins: a grey castle with towers and banners every couple of hundred steps, and smaller crypts (stone tombs and grassy barrows) more often. Walk in through the gate or down the steps. Inside it's dark at any hour, so your torch lights itself, and wall torches light the halls. Rooms lead off each other in a little maze, with bookshelves, weapon racks, coffins, cobwebs, bones and, in a castle, a great hall with a throne. Monsters wait in their rooms and don't stir until you come close or hit them. They're there even with night monsters turned off in Settings, since going in is up to you. Chests hold coal, ore, bars, crystals and more; piles of old coins are worth picking up. Since version 1.0.34 they're much bigger (castles 64 by 40 tiles with fifteen rooms, crypts 56 by 36 with fourteen), and ruins you'd already explored are built afresh at the new size, with fresh chests, the next time you go in. The great chest sits in a great pillared chamber at the far end, and the first time you open one it may hold a rare hat (a silver circlet, wizard hat or feather cap in castles; a horned helm or shadow hood in crypts). Chests stay opened, but the monsters are back every time you go in. Walk down out of the entrance to leave. Down there it's mostly quiet: a faint breath of air (wind in a castle's halls, a low hum in a crypt), now and then something far off (water dripping, a groan, chains, a rumble), and once in a while a scream somewhere deep in the halls or a moan from below. Everything you hear rings round the stone: your footsteps, swings, arrows, blows, and the monsters' shrieks all echo. The ruins have their own music, soft, slow and a little frightening, with long silences between the tunes; the farm's music fades as you go down.
- **Stone golems.** In front of every great chest sleeps a stone golem: what looks like a mossy mound of rock, grown over with grass and little flowers. Come close and it heaves itself up, eyes glowing green, and its name and health bar appear across the top of the screen (Mossback, Old Bramblestone, Fernhollow and others). Fighting two bosses at once, each has its own bar, one under the other. It plods after you. Up close it rears back with both fists over its head and slams them down, sending a ring of heaving stone out along the floor: jump over the ring or roll through it, then hit it while it's slow to get up. From further off it tears a boulder out of the floor and throws it, with a red ring where it will land. Half beaten, it roars and gets quicker, and its glow turns orange. It's very tough (tougher still in grander ruins) and a sword hardly moves it. Toppled, it crumbles into a heap of rubble with its flowers still on top, and leaves plenty of stone, iron and gold ore, crystal and coal, and a lot of XP. A toppled golem stays toppled. Achievements: Giantfeller (one golem) and Rock Garden (three).
- **The hollow king.** Every castle has a king slumped on the throne at the top of its great hall: a giant in dark plate under a crimson cape and an ermine collar, a gold crown on his helm and two red embers behind the visor, with a sword as long as a man. Walk up the hall and he rises. He walks you down and swings the sword in great arcs. Every 20 seconds he stops dead for 3 seconds, blazing red, then charges straight at you, hard enough to bowl you over. Get out of the way: if he runs into a wall he staggers, dazed, and that's the time to hit him. Half beaten, he roars and comes on faster. Beaten, he falls in a crash of plate, his crown rolls off across the floor, and he leaves a hoard of gold with gold ore and crystal. A fallen king stays fallen. Achievement: Kingslayer.
- **Boss entrances.** The first time a golem or a king wakes, the game stops for its entrance: it rises in a fury while the screen shakes and reddens, then you and the boss face each other across a red slash with a big VS between you, its name and title on its side. Then FIGHT! lands, and the boss music comes in (drums, a driving bass, brass and a grim tune) for as long as the boss stands. Press a key to skip the VS card.
- **Alive.** Everything that lives squashes and stretches. The farmer, villagers, farm animals, wild animals, monsters and bosses breathe slowly while they stand, dip with each step, stretch as they leap and squash as they land or take a hit. A golem stretches as it rears up and squashes as its fists come down, and the dragon bunches and stretches with every wingbeat and lunges as it breathes fire. The farmer reaches up on tiptoe to take honey from a hive, crouches by the campfire with food on a skewer, browning as it cooks, when making a meal there, and climbs into bed, face on the pillow and the quilt pulled up, when going to sleep. A tool or item taken out of the bag comes up from the hip into the hand.
- **Breaking things.** What you break scatters bits of itself: chips of stone from rocks and ore (with a glint of gold from ore), wood splinters and bark from trees and stumps, crumbs of soil when you dig or plant, and green bits when you cut grass. Jumping and landing kick up dust in lighter and darker, bigger and smaller specks.
- **Energy.** Tools use energy, monsters don't. Eat hot cocoa, trail mix, cooked food, goat milk or most forage to get some back, and sleep to refill it.
- **Days.** Go to bed to end the day. The morning page shows one of the loading-screen paintings beside what the day brought: what you sold and for how much, the gold earned, a new season, a merchant on the road and today's weather. Click **Next day** (or press Enter) to carry on. You can stay up as late as you like: if you're still up at 6 am, the new day simply begins where you stand, but without sleep your hearts don't mend and your energy only comes back to half (if it was lower). Leave the game alone for 2 minutes at night and the farmer nods off; a neighbour walks them home to bed, and they wake there in the morning.
- **Seasons.** Each season is 28 days. Crops that don't grow in the new season wither, and rain waters your crops for you.
- **Skies.** Beyond sun, rain and snow, the days differ. Some rainy days (never in winter) break into **thunderstorms**: the sky darkens, rain drives in slantwise, lightning forks down and lights the whole valley white for a blink, and its thunder follows (a sharp crack and a shake right after a close strike, a long low roll a few seconds after a far one). Some mornings start in thick **mist**, milky at dawn and burnt off by half past ten, most often in spring and fall. And some days are **windy**: leaves fly sideways even in summer, and the rain and snow blow on the wind.
  - **Spring** starts with old snow melting away over the first days. The trees are bare with buds, then covered in blossom for a week, then in leaf.
  - **Summer** has long days and shafts of sunlight that drift past as you walk.
  - **Fall** turns the valley orange, with falling leaves and more rain. Late in the season the trees go bare and leaves pile up on the grass.
  - **Winter** covers everything in snow. Only frost kale grows in the cold: any other crop needs a campfire (3 tiles) or a brazier (4 tiles) nearby to keep it warm, and Bruno sells spring seeds for those warm beds. Scoop snowballs from the drifts around the homestead and make a snowman (3 snowballs, 2 wood and a stone for the eyes); say hello to him for a little cheer. A Christmas tree appears next to the cabin with twinkling lights, and from the 25th there's a present under it. Everything melts in spring.
- **Pebble the goat** wanders the lower meadow. Pet her once a day. When she trusts you, she gives you milk.
- **Music.** 110 named tracks in four styles, each a real piece with an intro, a main tune that comes back three times with a fuller band, a contrasting middle and an ending that slows to a final chord:
  - **Cozy acoustic**: fingerpicked and strummed guitars, fiddle, flute, tin whistle, accordion, clarinet and mandolin, with upright bass, shakers, tambourine and brushes. A few waltzes among them.
  - **Orchestral fantasy**: string sections, solo cello and violin, woodwinds, horns, harp, choir, celesta and timpani in a big hall. Warm cozy-fantasy pieces for days in the fields and walks in the woods, dark-fantasy ones (low strings, horns and choir) for the night, and slow, uneasy ones that play only down in the ruins.
  - **Chiptune**: two pulse channels, a stepped triangle bass and a noise drum channel, with the old echo trick.
  - **Lo-fi**: dusty electric piano and soft jazz chords, a round sub bass, lazy swung beats, tape wobble and vinyl crackle.

  The game picks what suits the moment: morning tunes at dawn, quiet pieces at night, rainy-day tracks in the rain, winter tracks in the snow, cosier ones indoors. Each track is composed in the background while the previous one plays, then there are ten quiet seconds before the next. Its name slides in under the clock when it begins. **Settings → Music style** plays just one style (or a mix of all four), and **Now playing** shows the track and skips to the next.
- **Wildlife and sounds.** Rabbits nibble in the meadows (white in winter), squirrels dash between the trees, songbirds peck along the paths, ducks paddle on the lakes and deer graze at the edge of the woods at dawn and dusk. Get too close and they hop, fly or bound away; walk softly and you can get much nearer than when you run. Wild boar root about in the woods, oak woods most of all. Your footsteps sound different on grass, paths, floors, stone, sand, soil, snow and wet ground. Birdsong changes with the place, the season and the hour, with a dawn chorus in spring, crows in fall and winter, owls in the woods at night and frogs by the water on warm evenings. You'll hear water lapping by the lakes, leaves rustling in the woods, rain drumming on the roof when you're indoors, and thunder far away on stormy days.
- **Hunting.** The sword, the super swing and spells all land on the wild animals. Each blow stuns an animal for a moment (stars go round its head), then it runs. Bring it down for its meat: venison from deer, boar meat, rabbit meat, duck, or a little small game from squirrels and songbirds. Raw meat sells, but cook it before eating. A boar doesn't run: hit it and it paws the ground, glowing red, then charges, again and again, and its tusks take a heart. Step aside, or roll.
- **Achievements.** Each world has its own 72 achievements to earn: planting your first seed, felling 25 trees, catching every kind of fish, visiting six villages and every kind of land, making friends, buying land, staying up past midnight, beating each kind of night monster, travelling by waystone, reaching level 25 and becoming the richest in the valley with 100,000g on hand. A gold banner slides in under the clock when you reach one. **Achievements** in the pause menu shows them all, eight to a page (A/D or the arrows to turn pages), with how far along you are and the day you earned each. A fresh world starts from nothing; achievements are never shared between worlds.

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
| Strawberry | Spring | 8, then every 3 | 90g | 70g ×2 |
| Tomato | Summer | 10, then every 3 | 60g | 55g ×2 |
| Sugar cane | Summer, Fall | 10, then every 3 | 60g | 45g ×2 |
| Wheat | Summer, Fall | 7 | 15g | 35g ×2 |
| Beet | Fall | 6 | 30g | 75g |

## Where things are saved

Each world has its own folder under `~/Library/Application Support/Highmeadow/Worlds/` on macOS (settings go in `settings.json` in the `Highmeadow` folder), `~/.local/share/Highmeadow/Worlds/` on Linux, and `%LOCALAPPDATA%\Highmeadow\Worlds\` on Windows. A farm saved by an older version is moved into the world list the first time the new version starts.

## Project layout

```
src/Highmeadow.Core/   The rules: world, crops, items, clock, a day ending overnight, saving. No graphics.
src/Highmeadow/        The game window.
  Engine/              Drawing helpers, the pixel font, input, and the GLSL effect builder.
  Art/                 Every sprite, painted pixel by pixel in code.
  Audio/               The synthesizer, the sound effects and the ambient loops.
    Music/             The instruments, harmony, the composer and the track library.
  Play/                The meadow on screen: sky and mountains, world, weather, particles, HUD, menus.
  Scenes/              The title screen, the world and farmer creator, and the farm.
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
#   --menu shop|merchant|pause|settings|song|controls|sleep|summary|lowhp|dead|fainted|fight|dialogue|backpack|tools|craft|build|clothes|chest|placing|villager|land|door|place|wildlife|wheel|sit|bench|wave|achieve|sprinklers|waystones|rename|teleport|arrive|bagmove|bagclose|hop|decor|decortab|skills|skills2|levelup|spin|soar|cookbook|hunt|depthl|depthr|river|castle|castlein|castlehall|castlevault|crypt|cryptin|cryptvault|wardrobe|magic|roll|foes|golem|golemsleep|king|kingsleep|kingswing|bossintro|newtrees|marsh|maples|blossom|anims
#   --menu houses (every regional cottage in a row; houses0-6 for one region, end with b for the second colouring)
#   --menu achievements (or achievements2-5 for a later page)
#   --farm   --merchant   --inside   --dragon   --slimes   --monsters   --health N   --view WxH   --frames N
#   --flat   draws without the light and colour shaders, to compare
#   --mouse X,Y   holds the mouse at a spot in the view, for hover effects
#   --minimap 0-3   puts the minimap in a corner (top left, top right, bottom left, bottom right)
#   --scene newworld (add --menu rules|rules2|valley|valley2|creator), or --menu worlds on the title screen
#   --scene loading (add --menu 0-5 to pick the painting)

# Play a few days automatically, through the same code as a real player, and print a report:
dotnet run --project src/Highmeadow -- --scene play --bot

# Draw a whole generated valley from above, and list its villages:
dotnet run --project src/Highmeadow -- --map valley.png --seed 1234
#   (add --grow 2 to grow two more stretches at each end first; ticks on top mark the joins)

# Measure the frame time while the farmer walks back and forth:
dotnet run --project src/Highmeadow -- --scene play --perf 600
#   (dev runs are silent; add --sound to hear them)

# Write every sprite to labelled sheet pages:
dotnet run --project src/Highmeadow -- --sheet sprites.png
#   --only rabbit,deer   shows just those sprites, drawn big (--only outfits: the newer clothes on five farmers)

# The music, without opening the game:
dotnet run --project src/Highmeadow -- --music-list              # every track
dotnet run --project src/Highmeadow -- --music-check [filter]    # compose them all; loudness, clipping, melody on the chords
dotnet run --project src/Highmeadow -- --music-wav music/ [filter]  # write tracks as .wav files (filter: number, name or style)
dotnet run --project src/Highmeadow -- --music-score 0 [part]    # print a part's notes bar by bar

# Paint the app icon:
dotnet run --project src/Highmeadow -- --icon icon.png
```
