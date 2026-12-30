# Network architecture

## From placement to stock

1. [src/AE.cs](../src/AE.cs) initializes the plugin and owns the save's Net and Router. Plugin.Scan runs once per network and selects the highest-tier powered controller per planet, sums drive capacity and collects the coverage zones. Known overlapping logistics plugins trigger protective suspension.
2. [src/Placement.cs](../src/Placement.cs) handles placement and detects AE buildings. A scan processes up to 512 queued build notices and a recovery slice of at most 1,024 entity positions. Vanilla dismantling returns the building. Refunding its parts again would duplicate materials.
3. [src/Members.cs](../src/Members.cs) finds vanilla machines inside the zones every 120 ticks and checks live conditions on every pass. Membership is never saved, except explicit exclusions and opted-in stations with their positions. It also serves miners, research labs, stations and backpack minimums, and converts 0.3 interfaces.
4. [src/Core.cs](../src/Core.cs) holds the shared Vault, Net, Port, Rule and Order data. Preserve item counts and proliferator points. Loss of capacity blocks new deposits without deleting goods. Withdrawal requires an online controller and still works while paused. Automatic imports reserve 64 spaces for returning products.
5. [src/Routing.cs](../src/Routing.cs) collects outputs, then tops machines up by whole batches while stock plus work in progress is below the goal. Work in progress is read back from the machine buffers, so reloads cannot charge twice. Orders raise the goal along their recipe chain, feed first and reserve inputs only if the chain can finish. Full outputs remain in the machine until space becomes available. A byproduct at twice its limit rests the machine, unless the player lets it vent. Machines on a planet run by tier III or higher get their inputs through Sprayer in Core.cs, which raises a whole batch to one level or does nothing. The vanilla machine turns the points into products or speed. [src/Consumers.cs](../src/Consumers.cs) finds generators from tier II and ejectors and silos from tier IV. [src/Supply.cs](../src/Supply.cs) fills their vanilla buffers. Proliferator use is not written to the statistics panel. When a byproduct vents: then the surplus above the limit is destroyed when the machine actually starts another batch.
6. The interval defaults to 12 game ticks, clamped to 6–60. The open terminal refreshes every 0.25 seconds and after relevant actions. The capacity page adds up nominal machine speeds only while it is open. The flow pass just records each speed. Lamps and moving parts are drawn for the 36 nearest nodes within 120 m. The housing uses the depot shader, which has no emission channel, so lit panels are a separate overlay with colors above 1 for bloom. The offline flow benchmark covers 4,000 machines. Measure real factory lookup and Unity costs separately.
7. [src/HandCraft.cs](../src/HandCraft.cs) plans which goods to lend to the backpack, and [src/Replicator.cs](../src/Replicator.cs) hooks the craft button, MechaForge.PredictTaskCount and MechaForge.AddTask. The hooks act only during that click. A finalizer returns everything the game did not consume.
8. [src/StatPanel.cs](../src/StatPanel.cs) adds stock after the two vanilla storage counts, which may run on a worker thread. It never creates new statistics rows.
9. [src/HandStore.cs](../src/HandStore.cs) stores items from the cursor. Do not use Player.UseHandItems or Player.SetHandItems for this.

10. [src/BuildSupply.cs](../src/BuildSupply.cs) lends buildings to the backpack and tracks open loans in memory only. [src/BuildFrom.cs](../src/BuildFrom.cs) decides which buildings are needed from the selected item and the waiting prebuilds, and adds stock to the build bar counts. [src/PortRack.cs](../src/PortRack.cs) refills the filtered cells of a supplying port up to the vanilla automation limit.

## Compatibility boundaries

| Registry | Range or contract | Code |
|---|---|---|
| Technology | 1760–1771, twelve topics on the native tree | [src/Research.cs](../src/Research.cs), [src/NativeTree.cs](../src/NativeTree.cs), [src/Technology.cs](../src/Technology.cs) |
| Items | 10940–10949 buildings and 10950–10952 retired interface parts, registered only for old saves | [src/Devices.cs](../src/Devices.cs) |
| Recipes and models | 410–422 and 724–733 | [src/NativeBuildings.cs](../src/NativeBuildings.cs) |
| Saves | DSPModSave, magic 0x41455357, writes format 8 and accepts 1–8 | [src/Core.cs](../src/Core.cs), [src/AE.cs](../src/AE.cs) |

CommonAPI's ProtoRegistry, LocalizationModule and TabSystem support registration. LDBTool loads prototypes. Harmony patches model preloading. The compatibility check also inspects LDBTool's internal TotalDict field. Recheck load order, reflection and actual UI behavior after dependency changes. Shared registration libraries cannot guarantee that other mods avoid the same IDs.

Use distinct save names for sandbox and normal play. Back up both halves of each save. Preserve legacy module tiers and receipts across migrations. On failed import the plugin suspends work and attempts to retain unread data. Stop, restore the paired backup and inspect the log before saving again.

Format 8 appends the networks of other planets, each written like the main one. Format 7 adds the fuel picked for single generators. Format 6 adds the fuel and spray choice per item rule, the global spray switch and the uses left in opened proliferators. Format 5 adds one venting flag per item rule. Format 4 adds the default limit, per-item rules, exclusions and stations, and replaces planned jobs with plain orders. The Kind value 6 was the coprocessor and is now the "Access Node". Pending and Bound in Port are only read from older saves.

## Presentation

- [src/Pages.cs](../src/Pages.cs) draws the whole terminal and depends only on the ITerminal interface. [src/Terminal.cs](../src/Terminal.cs) implements that interface for the game, and the offline preview implements it with example data. [src/Skin.cs](../src/Skin.cs) copies frames, buttons, tabs, rows, fields, cells and text from vanilla windows, and [src/Dock.cs](../src/Dock.cs) places the copies. "MachineUpgrade" compiles both files.
- [src/RangeRing.cs](../src/RangeRing.cs) and [src/RingShape.cs](../src/RingShape.cs) show coverage while a controller or "Access Node" is held or selected.
- [src/EquipmentUI.cs](../src/EquipmentUI.cs) attaches device actions to native titles and redirects an empty drive to the terminal. [src/SlotLayout.cs](../src/SlotLayout.cs) and [src/SlotGraphic.cs](../src/SlotGraphic.cs) provide consistent slot geometry and preserve native drag and filter handling.
- [src/BuildStrip.cs](../src/BuildStrip.cs) and [src/StripLayout.cs](../src/StripLayout.cs) split the extra storage row around the game's mode prompt.
- [src/Shapes.cs](../src/Shapes.cs), [src/Chassis.cs](../src/Chassis.cs), [src/FactoryMeshes.cs](../src/FactoryMeshes.cs) and [src/Visuals.cs](../src/Visuals.cs) show the finished models (see "Models"), their lamps and the moving indicators. [src/IconPixels.cs](../src/IconPixels.cs) handles the icon data. Ten 80 × 80 RGBA images occupy 256,000 bytes.

## Models

Since 0.12.0 the ten building meshes and their maps are finished files in `assets`, embedded in the plugin by `build.ps1`:

- `bodies.bin` ("AEM1"): ten bodies with position, normal and UV per vertex; the triangles that show a lamp come last. `src\Body.cs` reads it.
- `set0*` (controllers and "Access Node") and `set1*` (drives and "Transfer Port"): `d` colour, `n` normal, `s` metal in red and smoothness in green, `e` lamp mask. `src\Artwork.cs` repacks them into the channel layout of the vanilla building shader at load time.
- `buildings\<item>.png` and `buildings\icon-<item>.png`: pictures and 80 x 80 icons. `tech\<tech>.png`: white 80 x 80 technology icons in the vanilla style.

A tier adds copies of one ring or one disk to a shared body, so all tiers use the same textures. The lamp mask is tinted per body at load time, because the building shader has no lamp colour; online buildings get a brighter overlay for the bloom. Triangles: controllers 3,961 to 8,089, drives 4,210 to 7,942, "Access Node" 2,602, "Transfer Port" 2,871. Vanilla buildings have about 550 to 2,100.

The files come from a white box, reference pictures, a high model and retopology in Tripo, a bake in Toolbag and materials in Painter.

## One network per planet

`Net.Others` of the main network holds one `Net` per further planet, `Home` names its planet. [src/Networks.cs](../src/Networks.cs) selects the network that a pass, panel or click works on through `Use` and `On`; code elsewhere reads the fields `net` and `router`. `Arrange` splits or merges when the link state and the data disagree, after open building loans are returned. `Shelves` lets manual actions borrow from several stocks and pays each one back. The statistics thread only reads `main` under the lock.

## Buildings of other mods

A mod whose building keeps goods in its own fields calls `AE.Clients.Add(planet => clients)`. Each `Client` names its entity, the items it needs and gives, and delegates to move them. `src\Clients.cs` moves the goods and is tested offline; `src\Outside.cs` lets such buildings join by range like any member. A client that throws is disconnected and logged, the network keeps running. Buildings made of vanilla assemblers, labs or fuel generators need none of this.
