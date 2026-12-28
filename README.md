# Midnight Heist

A 2D top-down stealth game. You are a thief in a guarded building at night: find the keycard, open the vault, grab the loot and reach the exit without getting caught.

- **Course:** CSE 4213 Game Programming, Final Project
- **Track:** 2D
- **Author:** Anıl Güler
- **Engine:** Unity 6000.6.4f1 (URP 2D, Input System, TextMeshPro)
  
**[Gameplay video (3 min)](https://github.com/anilguler/MidnightHeist/releases/download/v1.0/MidnightHeist_Sunum_4K.mp4)** | **[Download the build](https://github.com/anilguler/MidnightHeist/releases/latest)**

## How to run

- **Build:** open `MidnightHeist.app` (macOS, Apple Silicon). If macOS blocks it, right-click the app and choose _Open_.
- **Editor:** open the project folder in Unity, open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

## Goal

- **Win:** take the keycard, open the vault door and reach the exit. Loot raises your score.
- **Lose:** a guard catches you, or you lose all 3 health points (lasers, bullets, dog bites).

## Controls

| Key                 | Action                                  |
| ------------------- | --------------------------------------- |
| WASD / arrows       | Move                                    |
| Shift               | Run (fast, loud)                        |
| Ctrl / C            | Sneak (slow, almost silent)             |
| Left click / F      | Attack (knife or pistol)                |
| 1 / 2 / Q           | Knife / pistol / switch                 |
| Right click / Space | Throw a coin (noise decoy)              |
| E                   | Open crate, cut power, hide in a locker |
| G                   | Smoke bomb (Level 2)                    |
| R                   | Throw meat to the dog (Level 2)         |
| Esc                 | Pause                                   |

Movement and most actions also have gamepad bindings.

## Features mapped to the rubric

### NPC and enemy AI

Three NPC types, each with its own finite state machine:

| NPC                                         | States                                             | Senses                      |
| ------------------------------------------- | -------------------------------------------------- | --------------------------- |
| Guard (`GuardBrain`), with an armed variant | Patrol, Investigate, Chase, Search, Attack, Return | Sight, hearing, bodies      |
| Sleeping guard (`SleeperBrain`)             | Sleep, Wake, Investigate, Chase, Return            | Hearing only while asleep   |
| Guard dog (`DogBrain`, Level 2)             | Patrol, Track, Chase, Eat, Return                  | Smell and short-range sight |

- **Sight** (`GuardVision`): range, then angle, then a `Raycast2D` line-of-sight check.
- **Hearing** (`GuardHearing`): footsteps, coins, shots and alarms raise one `Noise` event with a radius.
- **Smell** (`DogNose`): the dog follows the freshest point of the player's scent trail.
- **Pathfinding** (`GridPathfinder`): A\* on the Tilemap grid with a Manhattan heuristic. Closed doors count as obstacles.
- **Tuning:** speeds, view ranges and timings are in `GuardStats` ScriptableObjects (normal, slow, sleeper, dog).

### Player control and game feel

Input System actions, acceleration and deceleration, smooth camera follow, screen shake, three movement modes with different noise. Controls are listed in the main menu.

### Core loop and game state

`GameStateManager` controls playing, paused, game over and level complete. Main menu, pause, restart and next level are included.

### Level design

Two Tilemap levels. Level 1 introduces guards, lasers and the locked vault. Level 2 is larger and adds more guards, a laser field, cameras, a fuse box, broken glass and the dog. Coloured lights mark the keycard, the exit and the loot.

### 2D physics and interaction

Rigidbody2D movement, a CompositeCollider2D for walls, triggers, layers, and continuous collision for bullets. Interactive objects: pickups, keycard door, lasers (timed and moving), weapon crate, lockers, fuse box, security cameras, smoke, bait.

### UI and HUD

Health, coins, score, keycard, alert bar, weapon and gadget counters, all updated by events. Menus work with mouse, keyboard and gamepad.

### Visuals

2D lights and shadows, guard flashlights that match the real view cone, blood and smoke effects, hit flash, alert icons, frame animation for the dog.

### Audio

Menu and level music, effects for the main actions, 3D positional guard footsteps and dog barks, and a saved volume setting in the menu and pause screen.

### Code architecture

Small components, `GameEvents` for communication between systems, `IDamageable` and `IPowered` interfaces, ScriptableObject data.

## Project structure

```
Assets/_Project/
  Scenes/            MainMenu, Level01, Level02
  Scripts/           AI, Audio, CameraRig, Combat, Core, Data, Devices,
                     Gadgets, Interactables, Player, UI, Visuals
  ScriptableObjects/ PlayerStats and GuardStats assets
  Editor/            Scene setup tools (not included in the build)
Tools/               Sound generator script and level plans
```

## Credits

- **Character and tile sprites:** [Kenney, Top-down Shooter](https://kenney.nl/assets/top-down-shooter) (CC0)
- **Font:** Liberation Sans, included with TextMeshPro (SIL Open Font License)
- **Other sprites** (dog, locker, safe, server rack, barrel, camera, fuse box, knife, blood, smoke and similar): generated with code for this project
- **Music and sound effects:** generated with code for this project (see `Tools/make_audio.py` for the main set)

## Use of AI tools

I used Claude (Anthropic) as an assistant during development:

- **NPC and AI scripts** (`Scripts/AI`): I wrote the game ai and reviewed by the assistant.
- **Other gameplay, UI and audio scripts, and the editor tools:** mostly generated by the assistant. I integrated, configured and tested them.
