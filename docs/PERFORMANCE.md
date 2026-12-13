# Performance

Every optimization is measured against a fixed scenario, before and after, on the same machine.

## How it is measured

`Assets/Tests/PlayMode/PerformanceBaseline.cs` plays a fixed piece of a match in `TrainStation`. The player stands still and fires and reloads non-stop for 30 s while the waves come in, after 5 s of warm-up. It reads Unity's profiler counters every frame and writes a report to the log and to `Logs/Performance/` (not tracked).

The test is `[Explicit]`, so the normal test runs skip it. Run it with the Editor closed:

```
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter ZBattleYard.Tests.PlayMode.PerformanceBaseline -logFile -
```

The batchmode Editor is not a build. It adds its own overhead, it does not count draw calls, and its frame time is noisy. Compare runs with each other, not with a player build. For absolute numbers, profile a development build.

## Baseline

Measured before the refactor, on an i7-10750H with a GTX 1660 Ti.

| Metric | Baseline |
|---|---|
| Main thread, median | 4.8 to 5.1 ms |
| Main thread, p95 | 6.9 to 12.0 ms |
| Main thread, p99 | 19.5 to 20.1 ms |
| GC allocated per frame, avg | 184 KB |
| GC allocations per frame, avg | ~960 |
| Frames that allocate | 100% |

Every frame allocates memory. That is what makes the garbage collector run, and it shows up as the p99 spikes. Cutting per-frame allocations is the first target.

## Project settings

- **Incremental GC:** on. It spreads garbage collection over several frames instead of one long pause.
- **GPU skinning:** on. Zombie skinning moves from the CPU to the GPU.

Both mainly help player builds. In the Editor run above they make no measurable difference.

## Progress

Same scenario, same machine. Frame times in the batchmode Editor vary by about ±1 ms from run to run.

| After | Main thread median | p99 | GC per frame | Notes |
|---|---|---|---|---|
| Baseline | 4.8 to 5.1 ms | ~20 ms | 184 KB | |
| Phase 1: RunState | 3.2 ms | 6.4 ms | 184 KB | No more statics; allocations unchanged |
| Phase 2: weapons | 4.1 ms | 11.0 ms | 184 KB | Effects pooled; see below |
| Phase 3: interaction | 2.5 ms | 3.3 ms | 0.5 KB | The per-frame prompt work is gone; see below |
| Phase 4: composition | 2.5 ms | 3.5 ms | 0.5 KB | One input per scene, pooled world sounds |
| Phase 5: UI | 2.5 ms | 3.4 ms | 0.5 KB | Nested canvases; not visible in batchmode |
| Phase 6: enemies and scene | 0.7 ms | 1.4 ms | 0.5 KB | Water: see below (off-screen in batchmode) |

Phase 2 pools muzzle flashes, bullet impacts, blood and grenade explosions (`EffectPool`). Before it, each shot instantiated an impact and a muzzle flash, and the flash was never destroyed: a full magazine left one object per bullet under the weapon until the player changed weapons. Now a magazine reuses a handful of copies.

The GC figure did not move in phase 2, because shots are a small share of it: every frame allocated about 960 times, firing or not.

### Where the 184 KB per frame came from

Phase 3 took it from 184 KB to 0.5 KB per frame, and the allocations from about 960 to 10. To be sure of the cause, the scenario was run again on the phase 2 and phase 3 branches: 184 KB on the first, 0.5 KB on the second.

The old `PlayerPickup` raycast every frame for something to interact with. Then it rewrote the three prompt texts, even when nothing changed. The key text alone was built every frame from `GetBindingDisplayString` and string concatenation. Each change also made TextMeshPro lay out the text again. `PlayerInteractor` and `InteractionPromptUI` only touch the texts when the prompt changes.

Of the 0.5 KB left, 0.3 KB comes from the Editor and the test runner: an empty scene allocates that much. `AllocationHunt` (in the PlayMode tests, `[Explicit]` too) finds what allocates every frame. It turns off one component type at a time and measures again. No game script stands out any more.

### Canvases

The whole UI was one canvas: HUD, tab stats, pause and options menus, end screen and loading screen. Any change rebuilt the geometry of all of it. That includes the ammo text on every shot, the stamina bar on every sprinting frame and the countdown every second. Phase 5 gives the HUD, the stamina bar, the tab stats, the pause menu, the end screen and the loading screen a canvas each. A change now rebuilds only its own canvas. Only the menus have a `GraphicRaycaster`.

The batchmode run does not render, so the gain does not show in the table. The Profiler on a build shows it, under `Canvas.BuildBatch` and `Canvas.SendWillRenderCanvases`.

### Horde

`PerformanceBaseline.Horde_ThirtyZombiesChasingThePlayer` (explicit too) spawns the most zombies the map allows, 30, around a player who does not fire. Besides the frame it records scripts (`BehaviourUpdate`), navigation (`NavMeshManager`) and animation.

| | Main thread median | Scripts | Navigation | Animation |
|---|---|---|---|---|
| Before phase 6 | 3.1 ms | 2.0 ms | 0.22 ms | 0.08 ms |
| Water fixed | 1.4 ms | 0.44 ms | 0.21 ms | 0.08 ms |
| Zombie paths throttled | 1.1 ms | 0.17 ms | 0.21 ms | 0.08 ms |

Turning off one script type at a time showed where the 2 ms of scripts went. `LowPolyWater` took 1.6 ms. The 30 zombies together took 0.32 ms, and their sounds 0.015 ms.

- **Water.** Every frame it moved about 15,000 vertices on the CPU (a distance and a sine each) and ran `RecalculateNormals`. It did that on the shared mesh, so playing in the Editor rewrote `Ocean50x50W750H750.asset` on disk. Now it moves a copy. It computes each vertex phase once, gets the normals from one cross product per triangle, and stops while no camera sees the water. On screen it costs 0.64 ms instead of 1.6 ms (measured with the visibility check off). Off screen it costs nothing. The batchmode runs never render it, which is why the tables show it at zero.
- **Zombies.** Each one asked the NavMesh for a new path every frame (`SetDestination`), even with the player still. Now it asks every 0.2 s, and only if the player moved more than 0.5 m (`ChaseRules`). Animator parameters use hashes instead of strings.
- **Zombie updates stay one per zombie.** Batching them under a manager saves the cost of Unity calling `Update`, which for 60 scripts is a few microseconds. It is worth it with hundreds of enemies, not with 30.
