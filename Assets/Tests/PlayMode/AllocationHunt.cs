using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>
    /// Finds which scripts allocate managed memory every frame. It measures the game scene with the player idle, then
    /// turns off every component of one type at a time and measures again: the types whose absence lowers the figure
    /// are the ones allocating. An empty scene gives the Editor's own share. Writes Logs/Performance/allocations-*.txt.
    /// -runTests -testPlatform PlayMode -testFilter AllocationHunt
    /// </summary>
    [Category("Performance")]
    [Explicit("Investigation, not a check: run it on purpose")]
    public class AllocationHunt
    {
        const int Frames = 90;

        readonly GameDriver game = new GameDriver();

        [UnityTest]
        public IEnumerator GameScene_AllocationsPerFrame_ByComponentType([Values(false, true)] bool firing)
        {
            LogAssert.ignoreFailingMessages = true;     // Turning systems off makes others complain; that is expected here
            Time.timeScale = 1f;

            var report = new StringBuilder();

            Scene empty = SceneManager.CreateScene("AllocationHuntEmpty");
            SceneManager.SetActiveScene(empty);
            yield return Measure(result => report.AppendLine($"Empty scene (Editor and test runner): {result}"));

            yield return GameDriver.StartGame(game);
            yield return GameDriver.WaitUntil(() => game.Spawner.enemyList.Count > 0, 60f);
            this.firing = firing;
            if (firing)
                game.HoldFire();
            (double bytes, double count) all = default;
            yield return Measure(result => { all = result; report.AppendLine($"Game scene, zombies alive, firing {firing}: {result}"); });

            var byType = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude)
                .Where(b => b.enabled && b.gameObject.scene == game.Stats.gameObject.scene)
                .GroupBy(b => b.GetType())
                .ToList();

            var savings = new List<(string type, int instances, double bytes, double count)>();
            foreach (var group in byType)
            {
                foreach (MonoBehaviour behaviour in group)
                    if (behaviour != null) behaviour.enabled = false;
                yield return null;

                (double bytes, double count) without = default;
                yield return Measure(result => without = result);
                savings.Add((group.Key.Name, group.Count(), all.bytes - without.bytes, all.count - without.count));

                foreach (MonoBehaviour behaviour in group)
                    if (behaviour != null) behaviour.enabled = true;
                yield return null;
            }

            report.AppendLine().AppendLine("Saved per frame when the type is off (bytes, allocations), largest first:");
            foreach (var s in savings.OrderByDescending(s => s.bytes))
                report.AppendLine($"{s.type,-32} x{s.instances,-4} {s.bytes,10:F0} B  {s.count,8:F1}");

            Debug.Log("ALLOCATION HUNT\n" + report);
            Directory.CreateDirectory("Logs/Performance");
            File.WriteAllText($"Logs/Performance/allocations-{(firing ? "firing" : "idle")}-{System.DateTime.Now:yyyyMMdd-HHmmss}.txt", report.ToString());
        }

        bool firing;

        IEnumerator Measure(System.Action<(double bytes, double count)> done)
        {
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            using var gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 1);
            yield return null;

            double bytes = 0, count = 0;
            for (int i = 0; i < Frames; i++)
            {
                if (game.Stats != null)
                    KeepGoing();
                yield return null;
                bytes += gcAlloc.LastValue;
                count += gcCount.LastValue;
            }
            done((bytes / Frames, count / Frames));
        }

        // The same as the performance baseline: alive, and firing when asked
        void KeepGoing()
        {
            game.Stats.Heal(1000);
            if (!firing)
                return;
            game.HoldFire();
            if (game.MagazineAmmo <= 0)
                game.Reload();
            if (game.ReserveAmmo <= game.EquippedWeapon.magazineSize)
                game.Shooting.RefillAllAmmo();
        }
    }
}
