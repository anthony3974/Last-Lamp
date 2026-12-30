# Last Lamp

A noir horror stealth game made with Unity. You cross the dark while monsters hunt you. They fear light, so every lamp is a safe place until one of them is already chasing you, and every stretch between lamps is a risk.

Sneaking comes first, and combat is only the backup. Stealth should always be a real option: enemies give a warning before they spot you, and you can always see how exposed you are.

PC is the main platform. Mobile may come later.

## Current state

Playable from start to finish across four levels, including the giant boss fight at the end. The story ending, the cutscenes and the giant's final animations were never made: once the giant is down, the last level ends on "YOU MADE IT". The levels are still mostly plain shapes, but the player and the monster are finished models.

The `Main` scene holds everything the levels share: the player, the camera, the HUD and the night's light and sky. Each level is a scene of its own that loads alongside `Main` in the background, so a level can be edited without touching the others. Areas can also be joined into one world, where the next area loads as you approach it (two at a time), so you cross with no break. The warehouse and the rowhouse beside it are joined this way.

- `Corridor_01`, the tutorial: a corridor with an open yard at each end under a night sky. On-screen prompts teach the controls in the start yard, then the rules in the first stretch of the corridor. Two monsters patrol it. It ends at a marker in the far yard: the game freezes on "YOU MADE IT" for 2 seconds, then the warehouse loads.
- `Warehouse_01`: a two-storey warehouse with four monsters, stairs up to a catwalk, light from skylights and windows, and an old wooden front door you can open, which shuts behind you. The back door is blocked; the way on is out of an upper window.
- `Rowhouse_01`: the two-storey rowhouse joined to the warehouse's left wall. It loads while you are on the warehouse's upper level, so you jump out of the window onto its roof with no break, then go down through two floors past two monsters to its back door, where the level ends and the substation loads.
- `Substation_01`, level 4, still a graybox: a service tunnel, a battery hall with two racks of batteries and the level's one checkpoint, a switchyard with four bell towers (two with an upper floor) and a control house, where the level ends and you can restart it. In each tower he can pull the rope to ring the bell and throw a lever to light the big lamp for a few seconds. A giant Wick hunts the yard by sound: crouch near it or be grabbed. Ringing a bell draws it to that tower, and lighting the lamp while it is there burns a limb: the feet at the two front towers, then, once it is crawling, an arm at each back tower. The fourth burn brings it down and unlocks the control house. A catch keeps the burns; losing the last life clears them. Its crawl and fall are stand-ins; its own animations and the ending are still to come. Its layout is in `Art/Level4/floor_plan_2.svg`.

The game opens on a title screen: the man under a street lamp, with New Game, Continue and Quit. Its backdrop is the `Title` scene, which loads like a level. New Game starts in the corridor and carries on into the warehouse, with fresh lives, then into the rowhouse and the substation. You can also start in any level.

The game saves itself as each level begins, at each checkpoint and after each catch. It also saves as each of the giant's limbs burns. Continue puts you back on the last checkpoint with the lives you had, and the giant with its burns; the level's monsters, doors and bells start over. It is greyed out until there is a save. There is one save, and New Game replaces it. Pressing Play with a level open in the editor saves too.

Working so far:
- Third-person player, a realistic human in a long coat: walk, sprint, crouch and jump, with a camera that stays out of walls.
- Lamp pools that are safe unless a monster is already chasing you, and an on-screen bar showing how exposed you are in the dark.
- Footsteps, landings and kickable cans that make noise enemies can hear.
- The Wick, the monster: it patrols, sees, hears, warns, investigates, chases and searches, and only enters lamp light when already chasing you. A seam on its body changes colour with its mood.
- Hiding spots that end a chase if the monster doesn't see you get in.
- A dim flashlight that points where you look. Holding F makes it brighter, but makes you easier to spot.
- Doors you can open and close. A shut door blocks a monster's view, and monsters never follow you out of the warehouse.
- Getting caught: lives, checkpoints, one punch and one dodge.
- A title screen and a pause menu (Esc): Resume, Restart from checkpoint and Quit to title, with the mouse or the keyboard. Everything stops while paused.
- Saving, with Continue on the title screen.
- Bell ropes and tower lamps, and the giant: ring it to a tower and burn it limb by limb.

See [PLAN.md](PLAN.md) for what's next.

## Controls

| Action | Keyboard and mouse |
|---|---|
| Move | WASD |
| Look | Mouse |
| Sprint | Q |
| Crouch (hold) | Left Shift |
| Jump | Space |
| Bright flashlight (hold) | F |
| Hide, leave hiding spot, open or close a door, ring a bell, light a tower lamp, restart | E |
| Punch | Left mouse |
| Dodge | Right mouse |
| Pause menu (Esc again resumes) | Esc |

Controller buttons are placeholders and haven't been tested.

## Getting started

1. Install Unity 6000.0.85f1 through Unity Hub.
2. Clone this repository.
3. In Unity Hub, choose **Add project from disk** and select the cloned folder.
4. Open `Assets/Scenes/Main` and press **Play** to open on the title screen, as a build does. Press **Esc** to pause, which also frees the mouse.

Pressing **Play** with a level open, such as `Corridor_01` or `Warehouse_01`, starts the game in that level, with no title screen. On its own, a level has no camera, moonlight or colour grading; to edit it with the game's look, also open `Main` (right-click it > **Open Scene Additive**).

On Linux with Intel graphics, launch the editor with `-force-vulkan`: OpenGL draws red noise.

To run the tests, open **Window > General > Test Runner**, choose **EditMode** and click **Run All**.

The project uses the Universal Render Pipeline (URP). See [PLAN.md](PLAN.md) for the plan and project rules.
