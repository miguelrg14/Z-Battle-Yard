using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>
    /// End-to-end checks that load the real scenes. Any exception or error log during a test
    /// makes it fail, so these also catch missing references and broken scene setup.
    /// </summary>
    public class GameplaySmokeTests
    {
        const string MainMenuScene = "MainMenu";
        const string GameScene = "TrainStation";
        const float WaveTimeout = 60f;

        [UnitySetUp]
        public IEnumerator ResetState()
        {
            Time.timeScale = 1f;
            PowerUpManager.doublePointsActive = false;
            PowerUpManager.instaKillActive = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeScale()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenu_LoadsWithoutErrors()
        {
            yield return LoadScene(MainMenuScene);
            yield return new WaitForSeconds(1f);

            Assert.IsNotNull(Object.FindAnyObjectByType<MainMenuManager>(), "Main menu manager not found");
        }

        [UnityTest]
        public IEnumerator TrainStation_LoadsPlayerWithDefaultWeapon()
        {
            yield return LoadScene(GameScene);
            yield return new WaitForSeconds(1f);

            var player = Object.FindAnyObjectByType<PlayerStats>();
            Assert.IsNotNull(player, "Player not found");
            Assert.IsFalse(player.IsDead());
            Assert.Greater(player.GetHealth(), 0);

            var inventory = Object.FindAnyObjectByType<Inventory>();
            Assert.IsNotNull(inventory, "Inventory not found");
            Assert.IsNotNull(inventory.weapons[inventory.WeaponInInventoryIndex(Object.FindAnyObjectByType<EquipmentManager>().defaultWeapon)],
                "The default weapon was not added to the inventory");

            Assert.IsNotNull(PlayerTarget.instance, "Enemies have no target to chase");
        }

        [UnityTest]
        public IEnumerator TrainStation_ThirdSlot_ScrollSkipsEmptySlots()
        {
            yield return LoadScene(GameScene);
            yield return new WaitForSeconds(1f);

            var inventory = Object.FindAnyObjectByType<Inventory>();
            var equipment = Object.FindAnyObjectByType<EquipmentManager>();
            Weapon secondWeapon = Object.Instantiate(equipment.defaultWeapon);

            // Holster Master: a third slot, still empty, with weapons in the first two
            inventory.SetCapacity(3);
            Assert.AreEqual(3, inventory.weapons.Length);
            int secondSlot = inventory.AddItem(secondWeapon);
            equipment.EquipSlot(secondSlot);
            int firstSlot = inventory.WeaponInInventoryIndex(equipment.defaultWeapon);
            Assert.AreEqual(1, secondSlot);
            Assert.AreEqual(0, firstSlot);

            // Scrolling towards the empty third slot must land on the other weapon
            equipment.CycleWeapon(1);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(firstSlot, equipment.currentlyEquippedWeapon, "Scrolling must skip the empty slot");

            equipment.CycleWeapon(-1);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(secondSlot, equipment.currentlyEquippedWeapon, "Scrolling back must skip the empty slot too");

            Object.Destroy(secondWeapon);
        }

        [UnityTest]
        public IEnumerator TrainStation_CameraEffects_GoThroughOneRig()
        {
            yield return LoadScene(GameScene);
            yield return new WaitForSeconds(0.5f);

            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "Main camera not found");
            CameraRig rig = camera.GetComponent<CameraRig>();
            Assert.IsNotNull(rig, "The camera effects must create a CameraRig on the main camera");
            Assert.AreEqual(1, Object.FindObjectsByType<CameraRig>(FindObjectsInactive.Include).Length, "There must be a single camera rig");

            // Recoil and shake used to rotate and move their own transforms; now only the camera moves
            var recoil = Object.FindAnyObjectByType<CameraRecoil>();
            var shake = Object.FindAnyObjectByType<ShakeTransform>();
            Assert.IsNotNull(recoil, "CameraRecoil not found");
            Assert.IsNotNull(shake, "ShakeTransform not found");
            Quaternion recoilRotation = recoil.transform.localRotation;
            Quaternion cameraRotation = camera.transform.localRotation;

            recoil.RecoilFire();
            yield return new WaitForSeconds(0.1f);

            Assert.AreEqual(recoilRotation, recoil.transform.localRotation, "Effects must not write their own transform");
            Assert.AreNotEqual(cameraRotation, camera.transform.localRotation, "The recoil must reach the camera through the rig");

            // Reactive recoil: shots of a burst kick harder than the first one
            Weapon weapon = Object.FindAnyObjectByType<EquipmentManager>().defaultWeapon;
            Assert.Greater(weapon.recoilGrowthPerShot, 0f, "The default weapon should have some recoil growth");
            yield return new WaitForSeconds(Mathf.Max(weapon.recoilResetTime, weapon.fireRate * 1.5f) + 0.1f);
            float firstShot = recoil.RecoilFire(weapon);
            float secondShot = recoil.RecoilFire(weapon);
            Assert.Greater(secondShot, firstShot, "Sustained fire must make the recoil climb");
        }

        [UnityTest]
        public IEnumerator TrainStation_FirstWaveSpawns_AndKillsAwardPoints()
        {
            yield return LoadScene(GameScene);

            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var score = Object.FindAnyObjectByType<Score>();
            Assert.IsNotNull(spawner, "EnemySpawner not found");
            Assert.IsNotNull(score, "Score not found");

            // Speed up the countdown before the first wave
            Time.timeScale = 4f;
            float waited = 0f;
            while (spawner.enemyList.Count == 0 && waited < WaveTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Time.timeScale = 1f;

            Assert.Greater(spawner.enemyList.Count, 0, "No zombie spawned within " + WaveTimeout + " seconds");

            CharacterStats zombie = spawner.enemyList[0];
            int scoreBefore = score.currentScore;
            int killsBefore = StatsManager.kills;

            zombie.InstantKill();
            yield return null;

            Assert.IsTrue(zombie.IsDead());
            Assert.AreEqual(scoreBefore + score.scoreAmountOnKill, score.currentScore, "A kill must award the kill points once");
            Assert.AreEqual(killsBefore + 1, StatsManager.kills, "A kill must be counted once");
        }

        [UnityTest]
        public IEnumerator TrainStation_DeadZombie_GoesBackToThePool_AndIsReused()
        {
            yield return LoadScene(GameScene);
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            Assert.IsNotNull(spawner, "EnemySpawner not found");

            Time.timeScale = 4f;
            yield return WaitUntilOrTimeout(() => spawner.enemyList.Count > 0);
            int prewarmed = CountZombieInstances();
            Assert.Greater(prewarmed, 0, "The pool should be prewarmed when the level loads");
            Assert.Greater(spawner.enemyList.Count, 0, "No zombie spawned within " + WaveTimeout + " seconds");

            var zombie = (ZombieStats)spawner.enemyList[0];
            foreach (Rigidbody bone in zombie.GetComponentsInChildren<Rigidbody>())
                Assert.IsTrue(bone.isKinematic, "Ragdoll bones must be kinematic while the zombie is alive");

            zombie.InstantKill();
            yield return null;
            foreach (Rigidbody bone in zombie.GetComponentsInChildren<Rigidbody>())
                Assert.IsFalse(bone.isKinematic, "Ragdoll bones must become physical when the zombie dies");
            Assert.IsFalse(zombie.GetComponent<NavMeshAgent>().enabled, "A dead zombie must not keep its NavMeshAgent: the others would steer around it");
            int deadBodyLayer = LayerMask.NameToLayer(ZombieStats.DeadBodyLayerName);
            Assert.GreaterOrEqual(deadBodyLayer, 0, "The DeadBody layer is missing from the project settings");
            foreach (Collider bone in zombie.GetComponentsInChildren<Collider>())
                Assert.AreEqual(deadBodyLayer, bone.gameObject.layer, "Dead bones must move to the DeadBody layer so bullets go through them");

            // The ragdoll stays for a while, then the zombie is released instead of destroyed.
            // Every other zombie is killed as it spawns so the player survives and the wave can end.
            yield return WaitUntilOrTimeout(() => !zombie.gameObject.activeSelf, () => KillAll(spawner));
            Assert.IsTrue(zombie != null, "The dead zombie was destroyed instead of going back to the pool");
            Assert.IsFalse(zombie.gameObject.activeSelf, "The dead zombie never went back to the pool");
            CollectionAssert.DoesNotContain(spawner.enemyList, zombie);

            // The second wave must reuse pooled zombies: no new instance, and they come back alive with full health
            int zombiesCreated = CountZombieInstances();
            ZombieStats reused = null;
            yield return WaitUntilOrTimeout(() => (reused = FirstAliveZombie(spawner)) != null && spawner.GetRoundNumb_UI() >= 2,
                                            () => { if (spawner.GetRoundNumb_UI() < 2) KillAll(spawner); });
            Time.timeScale = 1f;

            Assert.IsNotNull(reused, "The second wave did not spawn within " + WaveTimeout + " seconds");
            Assert.AreEqual(zombiesCreated, CountZombieInstances(), "The second wave instantiated zombies instead of reusing the pool");
            Assert.AreEqual(reused.GetMaxHealth(), reused.GetHealth(), "A reused zombie must come back with full health");
            foreach (Rigidbody bone in reused.GetComponentsInChildren<Rigidbody>())
                Assert.IsTrue(bone.isKinematic, "A reused zombie must come back with its ragdoll off");
            Assert.IsTrue(reused.GetComponent<NavMeshAgent>().enabled, "A reused zombie must get its NavMeshAgent back");
            foreach (Collider bone in reused.GetComponentsInChildren<Collider>())
                Assert.AreNotEqual(deadBodyLayer, bone.gameObject.layer, "A reused zombie must get its hitbox layers back");
        }

        static void KillAll(EnemySpawner spawner)
        {
            foreach (CharacterStats enemy in spawner.enemyList.ToArray())
                if (enemy != null && !enemy.IsDead())
                    enemy.InstantKill();
        }

        static ZombieStats FirstAliveZombie(EnemySpawner spawner)
        {
            foreach (CharacterStats enemy in spawner.enemyList)
                if (enemy is ZombieStats zombieStats && !zombieStats.IsDead())
                    return zombieStats;
            return null;
        }

        static int CountZombieInstances() =>
            Object.FindObjectsByType<ZombieStats>(FindObjectsInactive.Include).Length;

        static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, System.Action everyFrame = null)
        {
            float waited = 0f;
            while (!condition() && waited < WaveTimeout)
            {
                everyFrame?.Invoke();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        static IEnumerator LoadScene(string sceneName)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!load.isDone)
                yield return null;
            yield return null;  // Let Awake/Start run
        }
    }
}
