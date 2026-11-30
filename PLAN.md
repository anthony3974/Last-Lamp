# Last Lamp: Plan

**When asked "what's next?", the answer is the first open item under NEXT UP** (order set by the owner).
**To continue in a new chat:** "Read PLAN.md and start the NEXT UP task."

Unity 6000.0.85f1, Universal Render Pipeline (URP).

## NEXT UP (in order)

Completed and verified tasks (1–5, 7–15, 17–33, H1–H4, M1–M2) have been removed. Task 16 (an intro cutscene for `Warehouse_01`) was dropped on 2026-11-11, because the highlighted stairs already make the way through readable. Full history is in `git log -p PLAN.md`.

Unity locks the project while the editor is open, so change Project Settings through a one-off Tools menu script (see Rules) rather than by editing the files on disk.

### Next (owner approved, 2026-11-26)
- [x] **34. Title screen (awaiting owner check).** `Main` opens on New Game, Continue (greyed out until task 35) and Quit, over a dark lamp-lit backdrop. Its buttons are copies of `UIButton.prefab`, and the pause menu's Quit now returns here instead of leaving the game. *Check: a PC build opens on the title screen, and New Game starts the corridor exactly as Play does now.*
  - Done 2026-11-26: the backdrop is the new `Title` scene (a brick wall, wet asphalt, one street lamp and the man standing under it, seen by a still `Title Camera`). It has a `Level`, so `LevelLoader` loads it like a level, with the player on its start and his controls off. The menu is `Title Menu` in Main's HUD, below the fade; the HUD's play parts (lives, exposure bar, interact prompt) hide while it is up, and Esc does nothing there. The pause menu's button now reads "Quit to title". The camera brain now cuts instead of blending, so there is no sweep from the title camera after the fade. `UIButton.prefab` greys out its text when a button is off (`DimLabelWhenOff`). Continue has no On Click yet; task 35 wires it and turns it on. Built by the one-off **Tools > Build Title Screen** (`TitleScreenBuilder`). Checked in a Linux build: it opens on the title, New Game starts the corridor, and Quit to title, keyboard navigation (skipping Continue) and Quit all work.
  - Revised 2026-11-26 (owner): the lamp post stood right behind his head, so it moved to his right, with an arm that holds the lamp over him, a shade, and a faint `Glow` light that shows the arm and the top of the post. The title is now Noto Serif Condensed Light, spread out with thin spaces (legacy text has no letter spacing), with the tagline "Stay in the light." under it in the italic. The fonts and their licence (OFL) are in `Assets/Fonts`. Done by the one-off **Tools > Revise Title Screen** (`TitleScreenReviser`), which can be run again.
- [x] **38. Level 4 graybox (awaiting owner check).** `Substation_01` in plain shapes, from `Art/Level4/floor_plan_2.svg`: walls, doors, towers, stairs, lamps and checkpoints, with no giant yet. *Check: open `Substation_01`, press Play, and walk to the master switch by way of towers A, C, D and B, going upstairs in D and B. Time it against a normal run of the warehouse; the target is about double.*
  - Done 2026-11-29: built by the one-off **Tools > Build Substation** (`SubstationBuilder`). The eleven double doors open with Interact. The bells, ropes and levers are only shapes, the tower lamps aren't in, and the control house door isn't locked, so the whole walk can be timed; reaching the switch ends the level, and Interact restarts it. It was linked from the rowhouse later (task 39). The tall towers' alley doors are 1 m nearer the yard than first drawn, because an open leaf blocked the way to the stair. Its six checkpoints were later cut to one (task 39). Checked in the editor: a player-sized collider walks the route (about 180 m) and both stairs with the doors swung either way, and the level starts in Play with no errors. Not yet played by hand.
- [x] **39. The four bells and tower lamps (revised by the owner 2026-11-29; awaiting owner check).** Every tower's bell rope rings its bell, and every lever lights its lamp. No giant yet. *Check: in each tower, E at the rope swings and tolls the bell; E at the lever (upstairs in B and D) lights a beam onto the yard, which goes out again.*
  - Done 2026-11-29: built by the one-off **Tools > Add Bell Towers** (`BellTowerBuilder`), which changes `Substation_01` in place. `BellRope` swings its bell for 6 s, tolling at each end of the swing (`Bell_Toll.wav`, made by script, a different pitch for each tower). `LampLever` lights its lamp for 6 s with a clank; the lit ground is a wedge-shaped `LampZone`, so it is safe like any lamp pool. The front lamps are 3.2 m up and aimed low, the back ones 6.9 m and aimed higher. A `Giant Spot` object under each marks where the giant will stand. Both are `Usable`, which `PlayerDoors` works with Interact. Checked in Play mode: each bell swings and stops, each lamp lights its spot and goes out, and the prompts show. A simulated E press didn't register in the editor's batch mode.
  - Revised 2026-11-29 (owner): pulling the rope didn't read, so the rope has a red grip that glows faintly and drops 0.8 m at once, and he steps up to it, takes it in both hands (`PlayerAnimator`, hand IK) and pulls with it until the bell starts to die away; walking, jumping or dodging lets go. The level's only checkpoint is now the battery hall's. Finishing the rowhouse loads `Substation_01`, as the corridor loads the warehouse. Checked in Play mode: the rowhouse's end loads the substation with full lives, losing all three returns to the battery hall, and his hands follow the grip on tower A (letting go not checked).
- [x] **40. A stand-in giant, one limb (awaiting owner check).** A Wick scaled up 6 times (about 11 m), with the same look. Ringing a bell draws it to that tower's spot, where it searches for about 8 s; lighting the lamp while it is there burns a limb, starting with the left foot at tower A. It hunts by sound, hearing only what is pretty close, and can catch the player (see **Giant boss**). *Check: ring, light and burn works; being too slow lets it wander off; walking near it gets you caught and crouching doesn't; and the owner finds the movement and the fight good enough to build the rest.*
  - Done 2026-11-29: `Giant` (with `GiantBrain` for its decisions and `GiantPaths` for its ways) was put in `Substation_01` by the one-off **Tools > Add Giant** (`GiantBuilder`). It walks 4.9 m/s (owner), with the Wick's animations at 0.41 speed, along a spine down the middle of the yard and a spur to each tower's spot, so it keeps clear of the transformers. Footsteps and landings in the open are heard as far as they carry (walking 6 m, sprinting 14 m); one within 4.5 m starts a 1.3 s grab that reaches 6 m, and a dodge or getting away escapes it. Noises indoors are ignored. At tower A's lamp it staggers for 3 s, an ember glow sits on the foot, and it goes 25% slower. A catch keeps the burn and the last life clears it (the suggested rule, not yet confirmed). `WickAnimator` now takes any `IWickDriver`, an `Enemy` or the `Giant`. Covered by edit mode tests (`GiantTests`, `SubstationSceneTests`). Checked in Play mode: the walk speed, both bells tried, the burn, the indoor noise, getting away, three catches, and the corridor's Wicks still animate. Footsteps were sent by script, and it hasn't been played by hand.
- [x] **35. Saving (awaiting owner check).** Touching a checkpoint autosaves the level, the checkpoint and the lives; Continue loads them. *Check: quit at a warehouse checkpoint, relaunch, press Continue, and you're at that checkpoint with the same lives and the monsters reset.*
  - Done 2026-11-29: `SaveGame` keeps one save in Player Prefs: the level's scene, the checkpoint's place, which way he was looking and the lives. `LevelLoader` writes it as each level begins, when he comes onto a checkpoint and after each catch, so quitting can't win a life back. Continue loads that level and puts him on the checkpoint, or on the level's start if he hadn't reached one (the substation before the battery hall). Nothing else is saved: monsters, doors and bells start over. Continue is greyed out with no save, and picked first with one; New Game replaces the save at once, with no warning. Wired by the one-off **Tools > Wire Continue** (`ContinueWirer`). Covered by edit mode tests (`SaveGameTests`, `TitleMenuTests`). Checked in the editor across two separate runs: the warehouse checkpoint and lives came back after the restart, as did the rowhouse and substation ones. Not yet checked in a build or by hand. The substation's battery hall saves, and (owner, 2026-11-29) shows "Checkpoint reached" when first walked onto: a level's first checkpoint is announced unless the level starts him on it.
- [x] **41. All four limbs (awaiting owner check).** The other three burns, the crawl after both feet, and the control house locked until the giant falls. Confirm the burn rule built in task 40 (a catch keeps burns, the last life clears them), and save them with the game. *Check: burn A, C, D and B in turn; a catch keeps the burns and the last life clears them; the control house opens only after the fourth.*
  - Done 2026-11-29: A burns the left foot, C the right, B the left arm and D the right (`GiantBurns`); the arms can't burn until both feet have. After the second it goes down on its hands and knees, and after the fourth it falls flat, its seam goes dark, and `Door_Control`, locked until then (the prompt reads "Locked"), unlocks. The crawl, the dragging burned arm, the grab from the ground and the fall are stand-ins posed by script (`GiantCrawl`) until task 42. Each burn slows it by a quarter again. The back lamps are aimed lower and wider (60°) so the beam takes in a crawling arm, and their safe zones start 1 m nearer the tower and are 2 m longer. The burn rule is as built in task 40, **still not confirmed by the owner**. Burns are saved as they happen. Built by the one-off **Tools > Add Giant Limbs** (`GiantLimbsBuilder`). Covered by edit mode tests (`GiantTests`, `SubstationSceneTests`). Checked in a scripted Play mode run: all four burns, the early arm lamps doing nothing, a grab while crawling, catches keeping and the last life clearing the burns, Continue part way and after the fall, and the door. Not played by hand. Known: turning round at tower D while crawling, its left arm passes through the nearby transformer for about a second.
- [x] **44. Batteries in the battery hall (owner, 2026-11-29; awaiting owner check).** The hall's two plain blocks read as batteries. The rest of the level's design stays. *Check: walking into the hall, they look like racks of batteries.*
  - Done 2026-11-29: each block is now `BatteryRack.prefab`, a steel frame with two shelves of nine `Battery.prefab`, each with a lid, vent caps, two posts, a red plus end, a white minus end and an amber label, joined in a chain by copper straps. The rack's one collider is the size of the old block, on the same layer, so what blocks the way and the view is unchanged, though the lamps now show through the gaps between batteries. Built by the one-off **Tools > Build Battery Racks** (`BatteryRackBuilder`). Checked with screenshots from the game camera in Play mode.
- [ ] **42. The giant.** Its own look and animations, including the walk, search, crawl and fall. *Check: it reads as a giant Wick, and each burn visibly changes how it moves.*
- [ ] **43. The ending.** The daughter, the master switch, the notes and the closing cutscene. The cutscene rules in task 37 apply. *Check: throwing the switch after the giant falls plays the ending.*
- [x] **36. Write the story (owner, with Claude helping; awaiting owner check).** The foundation plays well, but there's no reason to be in the dark, so it isn't fun yet. Settle who the man is, why he's here, what the Wick are, what the last lamp means, and how it ends. *Check: a one-page story is written under Decisions, with a list of where each beat shows up in the corridor, warehouse, rowhouse and the fourth level.*
  - Done 2026-11-26: the owner chose "he caused the blackout" over the lamplighter and the detective case. Claude drafted the rest; the owner kept it all but the twist (his gloves hiding charred hands), and added a giant boss. It is under Decisions as **The story** and **Giant boss**. The game is meant to have four levels, and the corridor, a tutorial for now, may get longer.
- [ ] **37. Put the story in the game, with a cutscene for each level (owner, 2026-11-26).** Each level (corridor, warehouse, rowhouse, and the fourth once it exists) gets a cutscene that carries its part of the story; what each one shows, and whether a level also needs one at its end, follows **The story** under Decisions. Cutscenes are skippable. Notes to find and his voice-over are part of it too. *Check: each level's cutscene plays at the right moment and can be skipped, and a first-time player can say, after the rowhouse, who he is and why he's going on.*

### Untested / open checks
- [x] **H5. Look ahead while crouch-walking (owner, 2026-11-11, awaiting owner check).** When he walks crouched, his head points down, so he isn't looking where he's going. Tilt the head up, so he faces the way he walks. *Check: crouch-walking, his face points ahead rather than at the floor, and standing up blends back with no snap.*
  - Done 2026-11-11: `PlayerAnimator` uses the humanoid look-at in `OnAnimatorIK`, aimed at a point 4 m ahead at head height. The head does most of the turn (`lookAheadHead` 1) and the spine helps a little (`lookAheadBody` 0.15), so he still reads as crouched. It fades in and out over `lookAheadFade` (0.25 s) with the same crouch-walk amount as the hip drop. The hip drop itself still switches off in one frame when he stands mid-walk.
- [x] **B1. The Wicks' feet sink into the floor (awaiting owner check).** Found 2026-11-29: while walking, the lowest point of a corridor Wick was 20 to 33 cm under the floor. *Check: patrolling Wicks and the giant stand on the floor.*
  - Done 2026-11-29: two causes. The walk's knee bend pinned each foot to the Animator's foot goal, which on this body is well under the floor, and it did so even at the faintest walking speed; and the borrowed clips sit low on the Wick's legs and long clawed feet (9 cm under when idle, with no knee bend at all). `WickAnimator` now only lowers the hips in the Animator, then, once posed, finds the floor under each foot, bends the leg to keep the foot on it (`LimbIK`) and turns claws up level. The shape of each sole is on `Wick.prefab`, measured by the one-off **Tools > Measure Wick Soles** (`WickSoleBuilder`); run it again if the model is rebuilt. The giant's own lifting of its model is gone, and its fallen feet now stretch out behind. Covered by edit mode tests (`WickFeetTests`). Measured in Play mode in the corridor, warehouse and rowhouse: walking feet go at most 3 cm under (about 26 cm on average before); running, up to 7 cm as a foot pushes off; the giant up to 17 cm at 6 times the size. The walk looks more bent at the knees. Not part of this: the claws of the hands can still dip about 15 cm while walking.
- [x] **B2. The Wicks' knees bend backward and buckle while walking (awaiting owner check).** Found 2026-11-29 (owner), on every Wick, the giant too; worse since B1. *Check: walking and running Wicks bend their knees forward, smoothly, and don't sink onto them.*
  - Done 2026-11-29: found by rendering the walk and run frame by frame from the side. Two causes. The borrowed clips bend the Wick's knees backward for part of each stride, and B1's leg bending kept whichever way it found, so the knees snapped between back, side and front (up to 52 cm in one frame). `WickAnimator` now sets the knee's direction itself, ahead of the leg and a little out (`KneeSide`). And the walk clip's body drops 17 cm at each stride while its feet reach under the floor, which with the feet held up folded the knees to 90 degrees. While walking, the hips now ride up by as much as the feet would sink, less the same 12 cm crouch. The hips are no longer lowered in the Animator's IK pass, which is off, and a Wick off screen is left as it was posed. Covered by edit mode tests (`WickFeetTests`). Measured on one Wick through every animation, and in Play mode in all four levels: no knee backward in any frame; walking knees bend 5 to 73 degrees and stay at least 35 cm up at life size, and the walking feet go at most 3 cm under. A corridor Wick passing over a can still lifts that foot onto it. The giant's crawl poses its own legs and was not filmed again.

### Realistic human (rebuild reference)
The player's design model is in `Art/Human`, outside `Assets` so Unity doesn't import it. `design_sheet.png` shows it from every side, then under the game's real lamp, colour grade and follow camera. To rebuild it, run these in order (Blender 5.2 with the MPFB extension, about a minute in total):

```
blender -b --python Art/Human/body.py     # body, face and skeleton from MPFB
blender -b --python Art/Human/human.py    # clothes, hair, eyes and skin, saved to human.blend
blender -b --python Art/Human/sheet.py    # design_sheet.png
blender -b --python Art/Human/game.py     # game version: Human.fbx and textures in Assets/Art/Human (about 5 minutes)
blender -b --python Art/Human/sheet.py -- --game    # game_sheet.png, the game version under the same views
```

After `game.py`, the imports and materials were set up by **Tools > Build Human Stage** (`HumanStageBuilder`, now only in git history), which rebuilt `Human_Stage`. The `Human_Stage` scene was removed on 2026-11-11 and is kept in git history. Each part's share of the triangles is in `PARTS` in `game.py`.

Shape is tuned by named values in the scripts: `MACRO` and `DETAILS` in `body.py` for the body and face, `SLEEVE_RADII` in `clothes.py` for the sleeves, `NAPE_ABOVE_COLLAR` in `head.py` for the hair length at the back. The model is saved in an A-pose; `sheet.py` lowers the arms only for the renders.

### Realistic monster — the Wick (rebuild reference)
The design model is approved and kept in `Art/Wick`, outside `Assets` so Unity doesn't import it: `wick.blend`, `wick.py` (the Blender script that builds it) and `wick_design_sheet.png`. The game version built from it is imported in `Assets/Art/Wick` and is on every monster through `Wick.prefab`. `Assets/Scenes/MonsterStage_01` was the room for trying it in, with a `Monster Spot` to put it under. The scene and its `AlertPreview` script were removed on 2026-11-11 once the Wick was in the game, and are kept in git history, like `MonsterStageBuilder`.

To rebuild the game version (Blender 5.2), run these in order:

```
blender -b --python Art/Wick/game.py               # Wick.fbx and textures in Assets/Art/Wick, and Art/Wick/game.blend
blender -b --python Art/Wick/sheet.py              # game_sheet.png, the design sheet's views of the game version
blender -b --python Art/Wick/sheet.py -- --poses   # pose_sheet.png, the rig bent into a grab and a stride to check the weights
```

Each part's triangle budget is in `PARTS` in `game.py`. The Unity import (Humanoid, the `Wick_Skin` material, the seam on `Monster_Alert`) was set up by a one-off **Tools > Put Wick On Stage**, which also put the Wick under `Monster Spot` in `MonsterStage_01` with `AlertPreview` stepping the seam through every state every 2 s. It was removed before it was committed, so it is not in git history. Its settings are kept in the `.meta` files, and `WickGameBuilder` now sets the T-pose.

### Decisions
- **Each area gets its own scene (2026-11-11; built as task 29 on 2026-11-12).** `Main` holds the player and loads each level alongside it (`Corridor_01`, `Warehouse_01`, `Rowhouse_01`). Why:
  - The warehouse can't get damaged. Every building is made by a tool that rebuilds its objects; in the warehouse scene, a mistake in a new tool, or a rerun of `WarehouseBuilder`, could wipe or move hand-made work (the highlights, the green back door, the front door, the moved checkpoint). In its own scene, its tool can only touch the new building.
  - Its own NavMesh: the new building's monster paths can be rebaked without rebaking the warehouse, so checked patrol routes stay as they are. Monsters stay in their own area unless the meshes are connected at the doorway.
  - Cleaner history: each commit changes only one building, so mistakes are easy to spot and undo.
  - Two ways to join areas, decided per chapter: load the next area as a new level (as the corridor does into the warehouse), or join them into one world with Area Links so the player crosses with no break (as the rowhouse joins the warehouse).
- **The human (owner, 2026-11-09).** A noir man in a top hat with a dark red band, sitting just above the brows; a belted double-breasted trench coat to the knee; white shirt, striped tie, leather gloves, matte dress shoes; dark hair down to the collar at the back. The body and face come from MPFB and the animation from Mixamo; everything else is scripted. Don't use the `game-human` or `game-human-advanced` worktrees as references for this version.
- **The Wick (owner, 2026-11-09).** The realistic monster is a starved, hunched creature burned by light: wet ashen skin, with hands, forearms and feet charred black. It is 1.95 m tall with its eyes at 1.7 m, matching the height `Enemy` sees from. Its long arms hang almost to the shins to suit the 1.4 m catch reach. A glowing seam down the breastbone and glands down the spine replace the sphere above the head as the warning cue, so it reads from the front and the back.
- **The story (owner, 2026-11-26; drafted by Claude).**
  - **Who he is.** The night foreman at the district's power substation, in the 1940s noir city. He is deep in debt to a crime boss.
  - **Why he caused the blackout.** The boss offered to clear the debt if the district went dark for one night, so the boss's crew could pull a job at the warehouse unseen. He pulled the switch, and thought it would last a few hours.
  - **What the Wick are.** The people who were caught in the dark that night. The dark changed them, and now light burns them. Their hands and feet are charred because they keep reaching and stepping into the light they lost. Every Wick is someone he left in the dark.
  - **Why lamps are still lit.** He cut the main power, but the emergency street lamps run on the substation's backup batteries. That's why there are pools of light in a blackout at all.
  - **Why he can't wait for daylight.** The batteries are running down and won't last until dawn. When the last lamp goes out, there is nowhere safe. This is the clock.
  - **What he wants.** Get home to his daughter before the dark reaches her. After the rowhouse, put the power back on.
  - **What the last lamp is.** The one street lamp still burning on his street, outside his rowhouse, where his daughter was told to stay. It's the lamp on the title screen.
  - **How it ends.** At the substation he finds her, and throws the switch. The lamps come on across the city one after another, the Wick are driven out or burned, and the debt is paid. The last shot mirrors the title screen: the two of them under the lamp on his street, no longer the only one lit.
  - **The beats, level by level:**
    1. **Corridor** (the substation's service tunnel). Opening cutscene: the boss's envelope, his hand on the switch, and the district's lamps going out street by street. Then the first Wick in the tunnel; this is where he learns the light rule. If the corridor gets longer, this is where it grows.
    2. **Warehouse** (where the job was). Cutscene: he arrives to find the crew gone and the money left behind. Notes in the level show the crew turning, and a meter or notice shows the backup batteries are dying.
    3. **Rowhouse** (his street). Cutscene: the last lamp is flickering and she isn't under it. Inside he finds her note: she went to the substation to look for him. The level ends on that.
    4. **Fourth level** (back at the substation, deeper than the tunnel). He follows her trail, and it ends with the switch and the closing cutscene.
  - **Telling it.** Cutscenes are a few lines of noir voice-over over slow shots. Notes found in the levels carry the rest. There are no dialogue scenes.
  - **The lamps.** The lamps coming on one after another is the ending. The one lamp stands for her, and for what he owes. He isn't a lamplighter, and no level needs restructuring for him to light lamps.
- **Giant boss (owner, 2026-11-26; designed 2026-11-29).** A Wick scaled up 6 times, with the same look, about 11 m tall and 9 m across, walking 4.9 m/s (owner, 2026-11-29), in the substation's switchyard at the end of level 4. The layout is `Art/Level4/floor_plan_2.svg`; sizes are starting values, tuned once it plays.
  - **The place.** Service tunnel, battery hall, then a 32 × 38 m switchyard with a square bell tower near each corner, and the control house with the switch and his daughter. No other monsters in the level.
  - **Hunting.** It can't see him, so it searches by sound, using the noise rules: crouching is silent, walking and sprinting are heard. It hears only what is pretty close (owner, 2026-11-29: the yard is small, so it can't have a long range), and if it hears him while very close, he is caught. It is too big to follow him indoors.
  - **Bringing it down.** Each tower has an old bell that swings and a lamp. Ringing draws the giant to a fixed spot by that tower, where it searches for about 8 s; pulling the lamp lever while it is there burns that limb. If he is too slow it wanders off, and he rings again. No punching.
  - **Order.** The feet first, at the low front towers A and C, where the lever is a few steps from the rope. Then it crawls, and the arms are burned from the tall back towers D and B: ring downstairs, climb to the lamp upstairs. When it falls, the control house opens.
  - **Checkpoints and lives.** The level has one checkpoint, in the battery hall, and no checkpoint during the fight, as boss levels usually don't (owner, 2026-11-29; this replaces a checkpoint at each burn). Every catch returns him there, and so does losing the last life.
  - **Later.** Round towers, perhaps, after seeing the square ones in play.
  - **Still open:**
    - Whether burns survive a catch and clear with the last life, as built for now.
    - The hearing and catching distances, tuned by playing (see task 40). Lamp pools silence footsteps, as for any Wick.
    - How its crawl should look (task 41 built a stand-in), and whether its walk needs footstep thuds.
    - Whether the giant is the crime boss.
- **Light rule (owner, 2026-11-08).** Enemies are creatures of the dark and fear light. They won't enter a lit pool, so lamps are true safety and the dark is where the danger is. Inside a pool the player makes no noise enemies can hear, from footsteps (even sprinting) or landing a jump (owner, 2026-11-11), so a pool is completely safe. Objects knocked over in a pool still make noise. Visibility measures how exposed the player is in the dark.
- **Light doesn't stop a chase (owner, 2026-11-09).** Standing in a pool to shake off a chasing enemy felt like cheating. An enemy already in Chase now follows the player into lit pools and doesn't give up at the edge. Every other state still stays out of the light. This replaces the first rule, where a chasing enemy waited at the edge of a pool for a short time and then gave up.
- **Lit pools are a NavMesh area (2026-11-09).** With two monsters, the carving NavMesh Obstacle each pool first had would open a pool for every monster at once. Each pool is now a `Lit` area in the baked NavMesh, and each monster allows or forbids that area for itself. A lamp that goes out will need a NavMesh rebake to open its pool.
- **Getting caught (2026-11-09, starting values, open to change).** A chasing enemy in reach winds up for 0.6 s, with a white light and a sound, so the player can react. A catch costs one of 3 lives and returns the player to the last checkpoint touched; losing the last life refills them and returns to the first checkpoint. A punch stuns for 2.5 s and can't land again for 6 s, so an enemy can't be stun-locked. A dodge moves the player out of reach. Every catch also resets every monster (owner, 2026-11-11): each one goes back to where it started the level, at the start of its route, in Patrol with no memory of the player, so a second monster that heard the chase can't be waiting at the checkpoint.
- **Third-person camera behind the player (owner, 2026-11-08).** The player can see their own shadow and nearby enemies.
- **Corridor layout (owner, 2026-11-08).** 6 m wide with lamps on alternating walls, so an enemy has a dark lane about 2.4 m wide past each pool. With lamps in the middle, a pool would fill the corridor and trap the enemy in one gap.
- **Flashlight (owner, 2026-11-09).** The player carries a small dim flashlight that points where they look. It is for seeing by and doesn't change exposure.
- **Bright flashlight (owner, 2026-11-10).** Holding F makes the flashlight brighter and further reaching, but adds 0.5 exposure, even inside a lamp pool, so enemies notice the player faster. It goes out while hiding.
- **Street car (owner, 2026-11-10).** The real `Car.prefab` (from `game-car`) replaces the graybox car on the street outside `Warehouse_01`. It is a static prop: one box collider, all parts on the `VisionBlocker` layer, no driving. It sits outside the baked NavMesh volume, so no rebake is needed.
- **No dodge-and-counter (owner, 2026-11-26).** Combat stays as it is: one punch and one dodge, as the backup when stealth fails.
- **Keyboard and mouse only (owner, 2026-11-26).** No gamepad support; it won't be tested or designed for.
- **PC first (owner, 2026-11-08).** Mobile is secondary and may never ship. If it comes back, it needs touch controls and a new lighting pass, because the Mobile profile has lamp shadows off. Baking the lamps is the likely fix, but baked lamps can't go out and characters don't throw shadows from them.

### Not in this list
- **Other bosses:** undecided, beyond the giant.
- **Calmer stealth path:** maybe; it depends on the story.
- **A longer corridor**, if the story needs more than a tutorial there.
- Final art, and anything for mobile.

## Game idea: Noir horror stealth (working concept)

**Pitch:** A Spider-Man-noir-style horror game, but not a Spider-Man game. No swinging. You walk through the dark trying to reach the other side while enemies hunt you.

**Core focus:** Sneaking first, with combat as the backup.
- Horror comes from feeling vulnerable and hunted.
- Getting caught is a consequence, not a scripted requirement.
- Every encounter should be solvable by stealth if the player is good enough, ideally even boss moments (still undecided).
- A clean stealth run could unlock a calmer, different path.

**Design goals (from the owner's frustration with other games):**
- No forced detection. Stealth must be a real option.
- Clear visual cue for how visible the player is.
- A warning beat before enemies fully spot you.
- Hiding spots to recover when things go wrong.

**Mechanics:**
- Pools of light are safe zones, dark stretches are risky.
- Enemies fear light and won't enter it unless they are already chasing the player. They hunt the dark with simple vision and hearing.
- Combat starts tiny: one punch, one dodge, one enemy type. It stays that small (owner, 2026-11-26).

**Why it's feasible:**
- Unity's lighting suits noir.
- A few moody corridors run lighter than a big open city, which leaves room for real-time shadows on PC.

**Open questions:**
- Fully stealthable through boss encounters?
- What exactly gets the player caught in other games (spotting too fast, unclear light, no escape)?

## Rules

### Building things
- **Build things in the scene hierarchy, not in code.** Menus, buildings, vehicles, anything visible are real objects in the scene or a prefab, so the owner can edit them. Scripts hold references and run the behaviour.
- The usual way: a one-off Tools menu script that builds the objects, then is deleted (kept in git history).
- Plain positioned UI, no layout groups unless asked.
- **Every button is a copy of one shared UI button prefab** (`Assets/Prefabs/UIButton.prefab`, made in task 33). Change only the name, place, size and text on a copy, and set what it does in its On Click; restyle in the prefab. An edit mode test fails if a button in `Main` isn't a copy of it.

### Working in this project
- Each bug fix gets its own commit, so the history shows it as a fix.

### Releasing
- Change only Project Settings > Player > Version. The Android version code is set from it on every Android build. This needs `Assets/Editor/AndroidVersionCode.cs` from Farming-Simulator-94, which is not in this project yet. Only add it if Android ships.
