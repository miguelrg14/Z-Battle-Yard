using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>
    /// Measures a fixed piece of a match: the player stands still, firing and reloading non-stop, while the waves come in.
    /// Run it before and after a change on the same machine to compare. It asserts nothing: it writes the numbers to
    /// the log and to Logs/Performance. Explicit, so it only runs when asked for:
    /// -runTests -testPlatform PlayMode -testFilter PerformanceBaseline
    /// </summary>
    [Category("Performance")]
    [Explicit("Measurement, not a check: run it on purpose")]
    public class PerformanceBaseline
    {
        const float WarmUpSeconds = 5f;
        const float MeasureSeconds = 30f;

        readonly GameDriver game = new GameDriver();

        [UnityTest]
        public IEnumerator Match_FiringThroughTheFirstWaves()
        {
            Time.timeScale = 1f;
            yield return GameDriver.StartGame(game);

            // Wait for the zombies, then keep the player alive and firing during the whole run
            yield return GameDriver.WaitUntil(() => game.Spawner.enemyList.Count > 0, 60f);
            game.HoldFire();
            float warmUpEnd = Time.realtimeSinceStartup + WarmUpSeconds;
            while (Time.realtimeSinceStartup < warmUpEnd)
            {
                KeepFiring();
                yield return null;
            }

            using var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            using var gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 1);
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            using var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);

            var frameMs = new List<double>();
            var allocBytes = new List<long>();
            var allocCount = new List<long>();
            var batchCount = new List<long>();
            var setPassCount = new List<long>();
            var zombies = new List<int>();

            float end = Time.realtimeSinceStartup + MeasureSeconds;
            yield return null;
            while (Time.realtimeSinceStartup < end)
            {
                KeepFiring();
                yield return null;

                frameMs.Add(mainThread.Valid ? mainThread.LastValue * 1e-6 : Time.unscaledDeltaTime * 1000.0);
                if (gcAlloc.Valid)  allocBytes.Add(gcAlloc.LastValue);
                if (gcCount.Valid)  allocCount.Add(gcCount.LastValue);
                if (batches.Valid)  batchCount.Add(batches.LastValue);
                if (setPass.Valid)  setPassCount.Add(setPass.LastValue);
                zombies.Add(game.Spawner.enemyList.Count);
            }
            game.ReleaseFire();

            string report = Report(frameMs, allocBytes, allocCount, batchCount, setPassCount, zombies, mainThread.Valid);
            Debug.Log("PERFORMANCE BASELINE\n" + report);
            Directory.CreateDirectory("Logs/Performance");
            File.WriteAllText($"Logs/Performance/baseline-{System.DateTime.Now:yyyyMMdd-HHmmss}.txt", report);
        }

        const int HordeSize = 30;
        const float HordeSeconds = 20f;

        /// <summary>
        /// The most zombies the map allows (30), all chasing a player who stands still and does not fire. It measures the
        /// cost of the horde itself: their scripts, their pathfinding and their animation.
        /// </summary>
        [UnityTest]
        public IEnumerator Horde_ThirtyZombiesChasingThePlayer()
        {
            Time.timeScale = 1f;
            yield return GameDriver.StartGame(game);
            yield return GameDriver.WaitUntil(() => game.Spawner.enemyList.Count > 0, 60f);

            // Spawns go through the spawner's own pool; the waves would bring the zombies in a few at a time
            var spawnZombie = typeof(EnemySpawner).GetMethod("SpawnZombie", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var zombiePrefab = (GameObject)typeof(EnemySpawner).GetField("zombie", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game.Spawner);
            while (game.Spawner.enemyList.Count < HordeSize)
                spawnZombie.Invoke(game.Spawner, new object[] { zombiePrefab });

            float warmUpEnd = Time.realtimeSinceStartup + WarmUpSeconds;
            while (Time.realtimeSinceStartup < warmUpEnd)
            {
                game.Stats.Heal(1000);
                yield return null;
            }

            using var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            using var scripts = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "BehaviourUpdate", 1);
            using var navigation = ProfilerRecorder.StartNew(ProfilerCategory.Ai, "NavMeshManager", 1);
            using var animation = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Director.ProcessFrame", 1);
            var frameMs = new List<double>();
            var scriptMs = new List<double>();
            var navigationMs = new List<double>();
            var animationMs = new List<double>();
            var zombies = new List<int>();

            float end = Time.realtimeSinceStartup + HordeSeconds;
            yield return null;
            while (Time.realtimeSinceStartup < end)
            {
                game.Stats.Heal(1000);
                yield return null;
                frameMs.Add(mainThread.Valid ? mainThread.LastValue * 1e-6 : Time.unscaledDeltaTime * 1000.0);
                if (scripts.Valid)      scriptMs.Add(scripts.LastValue * 1e-6);
                if (navigation.Valid)   navigationMs.Add(navigation.LastValue * 1e-6);
                if (animation.Valid)    animationMs.Add(animation.LastValue * 1e-6);
                zombies.Add(game.Spawner.enemyList.Count(z => z != null && !z.IsDead()));
            }

            string Line(string name, List<double> ms) => ms.Count == 0
                ? $"{name}: not recorded"
                : $"{name} ms: avg {Average(ms):0.00}  median {Percentile(ms, 0.5):0.00}  p99 {Percentile(ms, 0.99):0.00}";
            string report = string.Join("\n",
                $"Unity {Application.unityVersion}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}",
                $"Horde: {frameMs.Count} frames in {HordeSeconds} s, zombies alive avg {Average(zombies):0.0} max {zombies.Max()}",
                Line("Main thread", frameMs),
                Line("Scripts (BehaviourUpdate)", scriptMs),
                Line("Navigation (NavMeshManager)", navigationMs),
                Line("Animation (Director.ProcessFrame)", animationMs));
            Debug.Log("PERFORMANCE HORDE\n" + report);
            Directory.CreateDirectory("Logs/Performance");
            File.WriteAllText($"Logs/Performance/horde-{System.DateTime.Now:yyyyMMdd-HHmmss}.txt", report);
        }

        void KeepFiring()
        {
            game.Stats.Heal(1000);  // The run measures a fight, not a death
            if (game.MagazineAmmo <= 0)
                game.Reload();
            if (game.ReserveAmmo <= game.EquippedWeapon.magazineSize)
                game.Shooting.RefillAllAmmo();
        }

        static string Report(List<double> frameMs, List<long> allocBytes, List<long> allocCount, List<long> batches,
                             List<long> setPass, List<int> zombies, bool mainThreadValid)
        {
            var lines = new List<string>
            {
                $"Unity {Application.unityVersion}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}",
                $"Frames: {frameMs.Count} in {MeasureSeconds} s, zombies alive avg {Average(zombies):0.0} max {(zombies.Count > 0 ? zombies.Max() : 0)}",
                $"Main thread ms{(mainThreadValid ? "" : " (frame time: no Main Thread recorder)")}: avg {Average(frameMs):0.00}  median {Percentile(frameMs, 0.5):0.00}  p95 {Percentile(frameMs, 0.95):0.00}  p99 {Percentile(frameMs, 0.99):0.00}  max {(frameMs.Count > 0 ? frameMs.Max() : 0):0.00}",
                allocBytes.Count > 0
                    ? $"GC alloc per frame: avg {Average(allocBytes) / 1024.0:0.00} KB  max {allocBytes.Max() / 1024.0:0.00} KB  frames allocating {allocBytes.Count(b => b > 0) * 100.0 / allocBytes.Count:0}%  total {allocBytes.Sum() / (1024.0 * 1024.0):0.00} MB"
                    : "GC alloc per frame: not available",
                allocCount.Count > 0 ? $"GC allocations per frame: avg {Average(allocCount):0.0}  max {allocCount.Max()}" : "GC allocations per frame: not available",
                batches.Any(b => b > 0) ? $"Batches: avg {Average(batches):0}  max {batches.Max()}" : "Batches: not recorded in this run (batchmode does not render the Game view)",
                setPass.Any(s => s > 0) ? $"SetPass calls: avg {Average(setPass):0}  max {setPass.Max()}" : "SetPass calls: not recorded in this run",
            };
            return string.Join("\n", lines);
        }

        static double Average<T>(List<T> values) => values.Count == 0 ? 0 : values.Average(v => System.Convert.ToDouble(v));

        static double Percentile(List<double> values, double percentile)
        {
            if (values.Count == 0) return 0;
            var sorted = values.OrderBy(v => v).ToList();
            return sorted[Mathf.Clamp((int)System.Math.Ceiling(percentile * sorted.Count) - 1, 0, sorted.Count - 1)];
        }
    }
}
