# AE 0.14.0 · Digital Network

AE is a single-player mod for Dyson Sphere Program. Place a controller and a drive, then put machines inside the controller's range. They join by themselves, keep every product in stock and stop at the limit you choose. The game interface uses Simplified Chinese. The labels in this guide are English translations.

## Start a normal game

1. Press **T** and research "AE · Digital Network". The replicator gains an "AE" tab with "Controller I" and the "4K drive".
2. Place and power the controller, then place the drive anywhere on the same planet. Until both work, **F7** shows a checklist that opens research, crafting or placement for the next step.
3. Open the backpack and press **F7**. Click "Store all" to move materials into the network, or pick up an item and click a cell.
4. Research "Automatic Extraction" and "Automatic Production". Place miners, smelters and assemblers inside the range, choose recipes and leave out the belts and sorters. They appear on the "Production" page within about two seconds.

The terminal returns with the backpack until you close it with F7 or ×. **F8** selects the building under the cursor. Both keys can be changed in the AE configuration of the active profile.

## What joins the network

| Building in range | Joins when | Result |
|---|---|---|
| Miner, pump, oil extractor | It has no output belt | Delivers up to the stock limit |
| Smelter, assembler, refinery, chemical plant, collider | It has a recipe and no sorter | Runs its current recipe up to the stock limit |
| Fractionator | No belt touches it | Turns hydrogen into deuterium up to the stock limit |
| Building of another mod that supports AE, such as the reactor core of "HeavyIndustry" | Always | Receives what it needs and hands over its products |
| Matrix lab, single or stacked | No sorter touches the stack | Produces matrices, or draws them in research mode |
| Logistics station | You choose "Connect" in its title bar | Demanded slots deliver into the network. Supplied slots are refilled |

- Changing a recipe or upgrading a machine needs no extra step. "Disconnect" in the title bar excludes a machine.
- A machine that has a sorter keeps working on belts and is left alone.
- Hold or select a controller or "Access Node" to see the range on the ground. An "Access Node" adds another circle and needs power. Its radius is 40, 60 or 100 m under "Controller I", II or III. "Controller IV" covers the whole planet without one.
- The highest-tier powered controller runs each planet. Others stand by and add no range. The number of connected machines is not limited.
- Stations supply only the stock above half of an item's limit. A slot set to supply on one side and demand on the other is ignored. Orbital collectors are not supported.

A fractionator in range needs "Automatic Production" and no belts at all. The network keeps it filled with hydrogen, lets the unchanged hydrogen run round inside and stores the deuterium. It works like a full belt of 30 stacks per second, about 18 deuterium per minute, times the output stacking researched for logistics stations. Sprayed hydrogen doubles this at the best level. A fractionator with a belt stays as it is.

## Stock limits

Every item has a stock limit. The default is 400 and can be changed on the "Production" page. Set an individual limit on the "Stock" page, the "Production" page or the title bar of any machine that makes the item. Zero stops production. A recipe with a byproduct pauses once the byproduct reaches twice its limit. The "排空" switch on the "Production" page lets one byproduct be destroyed down to its limit instead, only while it blocks a running machine. It is off by default. Limits do not restrict what you deposit by hand.

"Make extra" produces a number of items above the limit. The network raises the demand for the needed intermediates and serves that chain first. An order that lacks raw materials waits without blocking anything else.

Every planet runs its own AE. A powered controller and a drive are enough, no extra research is needed. Stock, limits, orders and the pause switch belong to that planet, and a new planet starts with the limits of the first one. **F7** shows the planet you stand on. The button with the planet name opens a list of all networks, where you can take and store goods by hand from anywhere. Crafting and placing buildings use the stock here first, then the other planets, and unused goods go back where they came from. Machines and the backpack minimum only use the stock of their own planet. Once "Interplanetary Link" is researched all networks merge by themselves.

The replicator uses network goods too. When you click craft, missing items come from the network after the backpack, and finished parts are preferred over making new ones. The displayed craftable count covers both. The storage column of the statistics panel includes the network stock of each planet.

Buildings in the network can be placed without carrying them. While a building is selected or a blueprint waits for parts, up to one stack moves into the backpack, and the unused rest returns. The counts on the build bar include the network. Upgrading existing buildings still uses the backpack only.

With "Controller II" generators in range that burn fuel and have no sorter are fed from stock. The "发电" button on the "Stock" page sets each fuel: off, only what exceeds its limit, or always, without keeping any. Byproducts, wood and plants burn their surplus by default, fuel rods always burn, everything else is off. The title bar of a generator can pick one fuel for that generator: "燃料 自动" opens a list of the fuels it can burn with their stock. The switch at the bottom of the list applies the choice to all connected generators of the same model on the planet. A picked fuel burns without any reserve. The controller needs power itself, so keep a few wind turbines or solar panels on its grid.

With "Controller IV" ejectors with an orbit receive solar sails and silos with an open node receive rockets.

With "Controller III" the network sprays ingredients with proliferator from stock, best level first, one use per item. Each machine keeps its vanilla choice between extra products and speed. Recipes that can yield extra products, and matrices for research labs, are sprayed by default. The "喷涂" switch on the "Production" page changes one product, the one in the controller title bar changes everything. Without enough proliferator, machines simply run unsprayed. Sprayed machines draw more power, as in vanilla.

"Keep in backpack" is off by default. After "Supply Routing" you can set a minimum per item. The network then refills the backpack while you are on a planet with an online controller.

## Terminal

| Page | Purpose |
|---|---|
| "Stock" | Click an item for details. Shift-click takes one stack. Ctrl-click takes as much as fits. Click with an item in hand to deposit it |
| "Production" | Stock and limit, working machines, rate per minute and the missing input for every product |
| "Capacity" | What all connected machines could make and use per minute at full speed, shortages first, with the number of machines missing. Click an item to see what uses it, hold the mouse on its picture for the item window with the recipe. "≈" marks the highest rate measured in the last hour, used where a machine of another mod reports none |
| "Devices" | Machines in range that could not join and why, followed by the AE buildings |

"Store all" moves resources, materials, components, products and matrices. Buildings, ammunition, fuel rods, warpers, filtered cells and the backpack minimum stay with you. Opening an empty drive shows the network stock. Items placed inside a drive move into the network.

## Buildings and materials

Each higher-tier controller or drive also consumes one unit of its previous tier. Dismantling returns the building.

| Building | Capacity or effect | Parts |
|---|---|---|
| "Controller I" | Machines within 40 m | 10 circuit boards, 8 magnetic coils, 12 copper ingots |
| "Controller II" | Machines within 80 m, fuel for generators | 8 electric motors, 20 circuit boards |
| "Controller III" | Machines within 140 m, automatic spraying | 16 processors, 4 super-magnetic rings |
| "Controller IV" | Machines anywhere on the planet, sails and rockets for launchers | 20 quantum chips, 10 gravitational lenses |
| "4K drive" | 4,096 items | 2 circuit boards, 3 glass, 4 iron ingots |
| "32K drive" | 32,768 items | 6 circuit boards, 2 electric motors |
| "256K drive" | 262,144 items | 8 processors, 6 carbon nanotubes |
| "1M drive" | 1,048,576 items | 6 quantum chips, 3 gravitational lenses |
| "Access Node" | Extends the range by a 40 to 100 m circle, depending on the controller tier | 8 circuit boards, 4 electric motors, 8 copper ingots |
| "Transfer Port" | Belts in up to the stock limit, or refills filtered cells for sorters | 4 circuit boards, 2 magnetic coils, 6 iron ingots |

The storage category of the build bar has an AE row. A locked building opens research and a missing one opens the replicator.

## Research path

The cost applies once per listed color.

| Matrix colors | Research | Prerequisite | Each color | Unlock |
|---|---|---|---:|---|
| Blue | "Digital Network" | "Electromagnetic Matrix" | 20 | "Controller I" and "4K drive" |
| Blue | "Automatic Extraction" | "Digital Network" | 35 | Miners, pumps and oil extractors |
| Blue | "Automatic Production" | "Digital Network" | 50 | Production machines, labs making matrices and the "Access Node" |
| Blue | "Supply Routing" | "Automatic Extraction" | 60 | "Transfer Port", stations and backpack minimums |
| Blue, red | "32K Storage" | "Digital Network" | 60 | "32K drive" |
| Blue, red | "Automatic Research" | "Automatic Production" | 80 | Labs in research mode |
| Blue, red | "Network Expansion II" | "Automatic Production" | 90 | "Controller II" |
| Blue, red, yellow | "256K Storage" | "32K Storage" | 150 | "256K drive" |
| Blue, red, yellow, purple | "Interplanetary Link" | "Supply Routing" and "Interstellar Logistics System" | 180 | Networks of all planets merge: one stock, one set of limits and orders |
| Blue, red, yellow | "Network Expansion III" | "Network Expansion II" | 200 | "Controller III" |
| Blue, red, yellow, purple, green | "1M Storage" | "256K Storage" | 360 | "1M drive" |
| Blue, red, yellow, purple, green | "Network Expansion IV" | "Network Expansion III" | 400 | "Controller IV" |

## Sandbox

Use the "AE-Sandbox" profile and a new sandbox save. The AE row supplies sample buildings on demand. The "Devices" page also has a button that hands out the full set. Vanilla recipes still require their research. Profiles share the game's save directory and rotating autosaves.

## Upgrading from 0.3

- **Back up the paired .dsv and .moddsv files first.** 0.4 reads saves from 0.1 to 0.3 and writes format 4. 0.10 reads all of these and formats 5 and 6, and writes format 7. Older AE builds cannot open a newer save.
- Machine interfaces are gone. Installed interfaces and interface parts in the backpack or network are converted back into materials and stored. Custom stock targets are kept. Machines outside the range need an "Access Node".
- The former "Crafting coprocessor" becomes the "Access Node". Unfinished orders restart at their full amount.
- Items lying in the physical slots of an AE drive move into the network. Drives set to refill filtered cells keep doing so.
- Machines in range without sorters join automatically. Use "Disconnect" for any you feed by hand.

## Compatibility and testing

- New items, recipes and models require a compatible AE profile. Never overwrite a save containing them with an older build or missing dependencies. Test in a fresh sandbox and copy your main save before upgrading.
- Legacy modules on towers and depots from 0.1 and 0.2 can still run, upgrade or be reclaimed from their title bars. Refunds use the original costs.
- AE uses BepInEx, LDBTool, CommonAPI and DSPModSave. Reserved ranges are items 10940–10952, recipes 410–422, models 724–733 and technologies 1760–1771. Use single-player and keep global automatic logistics mods separate.
- Machines use normal power and production speeds. AE never creates products. Ray receivers and turrets are not connected.
- Offline checks cover stock accounting, continuous production, orders, older save formats, coverage, vanilla machine components and layout. 0.12.1 was run in the game while its promo video was recorded. 0.13.0 adds an interface for other mods and has been checked offline.
