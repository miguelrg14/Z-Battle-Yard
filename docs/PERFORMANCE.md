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

Phase 2 pools muzzle flashes, bullet impacts, blood and grenade explosions (`EffectPool`). Before it, each shot instantiated an impact and a muzzle flash, and the flash was never destroyed: a full magazine left one object per bullet under the weapon until the player changed weapons. Now a magazine reuses a handful of copies.

The GC figure did not move, because shots are a small share of it. Every frame allocates about 960 times, firing or not, so the source is per-frame code. That is the target of the UI phase, where most per-frame text and string work is.
