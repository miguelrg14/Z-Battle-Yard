# Architecture

How the game code is organized and why. For measurements, see [PERFORMANCE.md](PERFORMANCE.md).

## Assemblies

| Assembly | Folder | Depends on | Contains |
|---|---|---|---|
| `ZBattleYard.Core` | `Scripts/Core` | nothing (`noEngineReferences`) | Game rules as plain C#: `RunState`, magazine maths, wave curve, scoring, recoil, inventory slots, chase rules |
| `ZBattleYard.Gameplay` | `Scripts` | Core, Input System, TextMeshPro, uGUI | Every MonoBehaviour |
| Test assemblies | `Tests/EditMode`, `Tests/PlayMode` | the above | Unit, data and end-to-end tests |

Core has no `UnityEngine` reference, so its rules and their tests also build on plain .NET (`ci/CoreTests`). A rule that needs testing goes there. The MonoBehaviour that uses it stays thin.

## The state of a match: `RunState`

`RunState` (Core) holds everything one match changes:
- money, total points, kills and headshots;
- the active perks and power-ups, stored as `StatModifier`s on a `RunStat` (damage, fire interval, reload time, move speed, max health…).

Systems ask it for the combined value of a stat (`Multiplier`, `Has`) instead of keeping their own copies. It raises events (`MoneyChanged`, `StatsChanged`, `EffectAdded`, `EffectRemoved`, `ModifiersChanged`) for the UI and the systems that react.

`GameSession` (on `GameManager`, under `------ Manager` in the game scene) owns the `RunState` of its scene. A new match is a new scene load, so it always starts clean. Nothing about a match is static.

## Finding other systems: per scene

A restart from the pause menu loads the level again while the old scene is still loaded. For a moment, two copies of every manager exist. So nothing looks systems up globally:

- `SceneLookup.Find<T>(this)` returns the `T` in the caller's own scene.
- `GameSession.FindRun(this)`, `SFXManager.For(this)` and `GameInput.For(this)` are built on the same idea.

There are no singletons. `FindAnyObjectByType`, `PlayerHUD.instance` and static `RunState` fields were all removed. They let a new match read or score into the old one.

## Input

`GameInput.For(this)` returns the `GameControls` of the caller's scene. It is created and enabled on first use, with the player's saved rebinds, and disposed when the scene unloads. Every script in a scene shares that one instance (there were 15). Scripts subscribe to its actions and never enable, disable or dispose it themselves. Rebinding in the options saves the overrides and applies them to the live instances (`SaveAndBroadcastOverrides`).

## Interaction

Anything the player can use implements `IInteractable`:

```csharp
bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt);
void Interact(PlayerInteractor player);
```

The interactables are wall weapons (`WeaponBuy`), blocked paths (`WallBuy`), perk machines, the Mystery Box and the weapon it shows.

`PlayerInteractor` casts one ray against the interactable layers and finds the `IInteractable`. It caches the result per collider. It hands the prompt to `InteractionPromptUI`, which only rewrites its texts when the prompt changes. Adding a new kind of interactable needs no change to the player.

## Weapons and effects

- `WeaponShooting` keeps ammo per inventory slot (`AmmoState[]`) and fires through `MagazineMath`. Fire rate, damage and reload time come from the weapon `ScriptableObject` and the `RunState` multipliers.
- Bullet impacts are chosen by the layer that was hit, from `SurfaceImpactTable` (a `ScriptableObject`: effect, lifetime, sounds per surface). `ImpactEffects` plays them.
- Effects are pooled. Muzzle flashes, impacts, blood and explosions come from `EffectPool`, one pool per prefab with at most 32 copies, and `PooledEffect` returns them after their lifetime.

## Audio

- World sounds play on `SFXManager`'s pool of 16 3D voices, routed to the SFX group of the mixer. `AudioSource.PlayClipAtPoint` made a new object per sound and played it outside the mixer.
- `GunSFXManager` plays the weapon sounds and `UI_AudioManager` the UI sounds.
- `MusicManager` plays the shuffled playlist.

## UI

- One root canvas (`------ Canvas`) with a nested canvas per area: HUD, stamina bar, tab stats, pause menu, end screen and loading screen. A change rebuilds only its own canvas. Only the menus have a `GraphicRaycaster`, and graphics that no click can reach are not raycast targets.
- Gameplay code does not write UI. It raises events, and small presenters show them:

  | Presenter | Listens to |
  |---|---|
  | `WaveHUD` | `EnemySpawner.RoundChanged` and `CountdownChanged` |
  | `GrenadeCountHUD` | `GrenadeLogic.GrenadesChanged` |
  | `Score` | `RunState.MoneyChanged` |
  | `StatsManager` (tab and end-screen stats) | `RunState.StatsChanged` |
  | `PowerUpUIManager` (power-up icons) | `RunState.EffectAdded` and `EffectRemoved` |

  `PerkUIManager` is still called directly by `PerkManager` when a perk is bought.

## Enemies

- `EnemySpawner` runs the waves (curve in `WaveRules`). It takes zombies from an `ObjectPool` filled when the level loads, so waves instantiate nothing.
- `ZombieStats` resets a zombie when it leaves the pool and returns it after its ragdoll death.
- `ZombieController` chases the player on the NavMesh. It asks for a new path every 0.2 s at most, and only when the player has moved (`ChaseRules`).

## Tests

| Suite | Checks |
|---|---|
| `Tests/EditMode/Core` | The Core rules; also run on .NET by `dotnet test ci/CoreTests` |
| `Tests/EditMode/Gameplay` | Project setup and data: build scenes, weapons, perks, power-ups, input actions, settings |
| `Tests/PlayMode/GameplayFlowTests` | What the player does in the real scene, through `GameDriver`: buying weapons, perks, paths and the Mystery Box; firing, reloading, pausing, dying, restarting; power-ups; the HUD |
| `Tests/PlayMode/GameplaySmokeTests` | Menu to match, waves spawn, kills score once, pooled zombies are reused |
| `Tests/PlayMode/SceneTests` | How the level runs (the water mesh) |
| `PerformanceBaseline`, `AllocationHunt` | Explicit measurements, see [PERFORMANCE.md](PERFORMANCE.md) |

`GameDriver` is the only place that knows how a test reaches the game: finding systems, placing the camera in front of something, interacting, firing. When the code behind a feature changes, the tests that describe it stay the same.
