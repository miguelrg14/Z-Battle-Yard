using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>
    /// Safety net for the refactor: what the player can do in a match, checked end to end in the real scene.
    /// They go through <see cref="GameDriver"/>, so they describe behaviour and survive changes to the code behind it.
    /// </summary>
    public class GameplayFlowTests
    {
        readonly GameDriver game = new GameDriver();

        [UnitySetUp]
        public IEnumerator ResetState()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeScale()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hud_CountsDownToTheWave_ThenShowsTheNextRound()
        {
            yield return GameDriver.StartGame(game);
            CanvasGroup countdown = Hud("Round/CountDown").GetComponent<CanvasGroup>();

            Assert.AreEqual("1", HudText("Round/Round/Round_TEXT"), "A match starts in round 1");
            Assert.AreEqual(1f, countdown.alpha, "The countdown is shown before the first wave");
            Assert.IsTrue(int.TryParse(HudText("Round/CountDown/Timer_TEXT"), out int seconds) && seconds > 0,
                "The countdown shows the seconds left");

            yield return GameDriver.WaitUntil(() => game.Spawner.enemyList.Count > 0, 60f);
            Assert.AreEqual(0f, countdown.alpha, "The countdown hides when the wave starts");

            yield return GameDriver.WaitUntil(() => game.Spawner.Round == 2, 120f, () =>
            {
                foreach (CharacterStats enemy in game.Spawner.enemyList.ToArray())
                    if (enemy != null && !enemy.IsDead())
                        enemy.InstantKill();
            });
            yield return null;
            Assert.AreEqual("2", HudText("Round/Round/Round_TEXT"), "Completing a wave shows the next round");
            Assert.AreEqual(1f, countdown.alpha, "The countdown is shown again between waves");
        }

        [UnityTest]
        public IEnumerator Hud_ThrowingAGrenade_LowersTheGrenadeCount()
        {
            yield return GameDriver.StartGame(game);
            GrenadeLogic grenades = Object.FindAnyObjectByType<GrenadeLogic>();
            int before = grenades.Grenades;
            Assume.That(before, Is.GreaterThan(0), "The player starts with grenades");
            Assert.AreEqual(before.ToString(), HudText("GunInventoryInfo/Grenades/Current"));

            grenades.SpawnGrenade();
            yield return null;

            Assert.AreEqual((before - 1).ToString(), HudText("GunInventoryInfo/Grenades/Current"), "The HUD shows one grenade less");
        }

        [UnityTest]
        public IEnumerator Hud_IsItsOwnCanvas_AndNothingOnItTakesClicks()
        {
            yield return GameDriver.StartGame(game);
            GameObject hud = Hud("");

            Assert.IsNotNull(hud.GetComponent<Canvas>(), "The HUD changes every shot: on its own canvas it does not rebuild the menus");
            string[] clickable = hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Where(g => g.raycastTarget).Select(g => g.name).ToArray();
            Assert.IsEmpty(clickable, "Nothing on the HUD can be clicked, so nothing on it should be a raycast target");
        }

        static GameObject Hud(string path)
        {
            GameObject found = GameObject.Find("/------ Canvas/HUD" + (path.Length > 0 ? "/" + path : ""));
            Assert.IsNotNull(found, $"The HUD has no {path}");
            return found;
        }

        static string HudText(string path) => Hud(path).GetComponent<TMPro.TMP_Text>().text;

        [UnityTest]
        public IEnumerator WallWeapon_BuyingIt_AddsItAndCharges_ThenFullAmmoIsNotCharged()
        {
            yield return GameDriver.StartGame(game);

            WeaponBuy wallWeapon = game.UnownedWallWeapon();
            Assert.IsNotNull(wallWeapon, "The level has no weapon to buy on a wall");
            Weapon weapon = wallWeapon.weapon;
            Assume.That(game.Owns(weapon), Is.False, "The player must not start with the wall weapon");

            game.SetMoney(weapon.weaponPrice + 50);
            game.InteractWith(wallWeapon);
            yield return null;

            Assert.IsTrue(game.Owns(weapon), "Buying must add the weapon to the inventory");
            Assert.AreEqual(weapon, game.EquippedWeapon, "The bought weapon must be taken out");
            Assert.AreEqual(50, game.Money, "Buying must charge the weapon price");
            Assert.AreEqual(weapon.magazineSize, game.MagazineAmmo, "A bought weapon comes with a full magazine");

            game.SetMoney(weapon.ammoPrice + 50);
            game.InteractWith(wallWeapon);
            yield return null;
            Assert.AreEqual(weapon.ammoPrice + 50, game.Money, "Ammo must not be charged when it is already full");
        }

        [UnityTest]
        public IEnumerator WallWeapon_WithoutEnoughMoney_IsNotBought()
        {
            yield return GameDriver.StartGame(game);

            WeaponBuy wallWeapon = game.UnownedWallWeapon();
            game.SetMoney(wallWeapon.weapon.weaponPrice - 1);
            game.InteractWith(wallWeapon);
            yield return null;

            Assert.IsFalse(game.Owns(wallWeapon.weapon));
            Assert.AreEqual(wallWeapon.weapon.weaponPrice - 1, game.Money);
        }

        [UnityTest]
        public IEnumerator PerkMachine_HolsterMaster_GivesAThirdSlot_AndIsBoughtOnce()
        {
            yield return GameDriver.StartGame(game);

            PerkMachineLogic machine = Object.FindObjectsByType<PerkMachineLogic>(FindObjectsInactive.Exclude)
                .FirstOrDefault(m => m.GetPerkInfo() != null && m.GetPerkInfo().perkType == PerkType.holsterMaster);
            Assert.IsNotNull(machine, "The level has no Holster Master machine");
            Perk perk = machine.GetPerkInfo();
            int slotsBefore = game.Inventory.weapons.Length;

            game.SetMoney(perk.price + 100);
            game.InteractWith(machine);
            yield return null;

            Assert.Contains(perk, game.Perks.perkList, "Buying must give the perk");
            Assert.AreEqual(100, game.Money, "Buying must charge the perk price");
            Assert.AreEqual(slotsBefore + 1, game.Inventory.weapons.Length, "Holster Master adds a weapon slot");

            game.SetMoney(perk.price + 100);
            game.InteractWith(machine);
            yield return null;
            Assert.AreEqual(perk.price + 100, game.Money, "A perk the player has cannot be bought again");
        }

        [UnityTest]
        public IEnumerator PerkMachine_ArmoredFort_DoublesMaxHealth_KeepingTheProportion()
        {
            yield return GameDriver.StartGame(game);

            PerkMachineLogic machine = Object.FindObjectsByType<PerkMachineLogic>(FindObjectsInactive.Exclude)
                .FirstOrDefault(m => m.GetPerkInfo() != null && m.GetPerkInfo().perkType == PerkType.armoredFort);
            Assert.IsNotNull(machine, "The level has no Armored Fort machine");
            int maxBefore = game.Stats.GetMaxHealth();
            game.Stats.SetHealthTo(maxBefore / 2);

            game.SetMoney(machine.GetPerkInfo().price);
            game.InteractWith(machine);
            yield return null;

            Assert.AreEqual(maxBefore * 2, game.Stats.GetMaxHealth(), "Armored Fort doubles the max health");
            Assert.AreEqual(maxBefore, game.Stats.GetHealth(), 1, "Health keeps its proportion: half of the new max");
        }

        [UnityTest]
        public IEnumerator BlockedPath_BuyingIt_OpensItAndCharges()
        {
            yield return GameDriver.StartGame(game);

            WallBuy wall = Object.FindObjectsByType<WallBuy>(FindObjectsInactive.Exclude).FirstOrDefault(w => w.GetWallPrice() > 0);
            Assert.IsNotNull(wall, "The level has no path to open");
            int price = wall.GetWallPrice();

            game.SetMoney(price);
            game.InteractWith(wall);
            yield return null;

            Assert.IsFalse(wall.gameObject.activeSelf, "The bought path must open");
            Assert.AreEqual(0, game.Money);
        }

        [UnityTest]
        public IEnumerator Firing_UsesAmmo_AndReloadingFillsTheMagazine()
        {
            yield return GameDriver.StartGame(game);

            Weapon weapon = game.EquippedWeapon;
            int reserveBefore = game.ReserveAmmo;
            Assume.That(game.MagazineAmmo, Is.EqualTo(weapon.magazineSize));

            game.HoldFire();
            yield return GameDriver.WaitUntil(() => game.MagazineAmmo < weapon.magazineSize, 3f);
            game.ReleaseFire();
            int fired = weapon.magazineSize - game.MagazineAmmo;
            Assert.Greater(fired, 0, "Holding fire must shoot");

            yield return new WaitForSeconds(Mathf.Max(weapon.fireRate, 0.1f));
            game.Reload();
            yield return GameDriver.WaitUntil(() => game.MagazineAmmo == weapon.magazineSize, weapon.reloadTime + 5f);

            Assert.AreEqual(weapon.magazineSize, game.MagazineAmmo, "Reloading must fill the magazine");
            Assert.AreEqual(reserveBefore - fired, game.ReserveAmmo, "Reloading takes the bullets from the reserve");
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheGame_AndResumes()
        {
            yield return GameDriver.StartGame(game);

            game.Pause();
            yield return null;
            Assert.IsTrue(game.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, "Pausing must stop time");
            Assert.IsTrue(GameDriver.ScreenIsShowing("Pause_Background"), "The pause menu must show");

            int ammo = game.MagazineAmmo;
            game.HoldFire();
            yield return null;
            yield return null;
            game.ReleaseFire();
            Assert.AreEqual(ammo, game.MagazineAmmo, "The player cannot shoot while paused");

            game.Pause();
            yield return null;
            Assert.IsFalse(game.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, "Resuming must restore time");
        }

        [UnityTest]
        public IEnumerator Death_ShowsTheEndScreen_AndStopsShooting()
        {
            yield return GameDriver.StartGame(game);

            game.Kill();
            yield return null;

            Assert.IsTrue(game.Stats.IsDead());
            Assert.IsTrue(GameDriver.ScreenIsShowing("End_Background"), "Dying must show the end screen");

            int ammo = game.MagazineAmmo;
            game.HoldFire();
            yield return new WaitForSeconds(0.3f);
            game.ReleaseFire();
            Assert.AreEqual(ammo, game.MagazineAmmo, "A dead player cannot shoot");
        }

        [UnityTest]
        public IEnumerator DoublePoints_PickingItUp_DoublesThePoints()
        {
            yield return GameDriver.StartGame(game);

            yield return PickUp(PowerType.doublePoints);
            Assert.IsTrue(game.Run.Has(RunStat.ScoreGain), "Touching the power-up must activate it");

            game.SetMoney(0);
            game.Score.AddScore(10);
            Assert.AreEqual(20, game.Money, "Double Points doubles every award");
        }

        [UnityTest]
        public IEnumerator Nuke_PickingItUp_KillsEveryZombie()
        {
            yield return GameDriver.StartGame(game);
            yield return GameDriver.WaitUntil(() => game.Spawner.enemyList.Any(IsAliveZombie), 60f);
            Assume.That(game.Spawner.enemyList.Any(IsAliveZombie), "No zombie spawned to nuke");

            yield return PickUp(PowerType.nuke);
            yield return null;

            Assert.IsFalse(game.Spawner.enemyList.Any(IsAliveZombie), "The nuke must kill every living zombie");
        }

        [UnityTest]
        public IEnumerator Restart_StartsAMatchWithNoPowerUpActive()
        {
            yield return GameDriver.StartGame(game);
            yield return PickUp(PowerType.doublePoints);
            Assume.That(game.Run.Has(RunStat.ScoreGain));

            game.UI.Restart();
            yield return GameDriver.WaitUntil(() => Object.FindAnyObjectByType<PlayerStats>() != game.Stats, 10f);
            yield return new WaitForSeconds(1f);
            game.FindSystems();

            Assert.IsFalse(game.Run.Has(RunStat.ScoreGain), "A new match must not keep the last one's power-ups");
            Assert.AreEqual(0, game.Run.Kills);
        }

        [UnityTest]
        public IEnumerator Firing_ReusesMuzzleFlashes_InsteadOfLeavingOnePerShot()
        {
            yield return GameDriver.StartGame(game);

            Weapon weapon = game.EquippedWeapon;
            Assume.That(weapon.muzzleFlashParticles, Is.Not.Null);
            int magazine = game.MagazineAmmo;

            game.HoldFire();
            yield return GameDriver.WaitUntil(() => game.MagazineAmmo == 0, 10f);
            game.ReleaseFire();
            int fired = magazine - game.MagazineAmmo;
            Assume.That(fired, Is.GreaterThanOrEqualTo(10), "Too few shots to see the pool at work");

            int copies = EffectPool.CountOf(weapon.muzzleFlashParticles);
            Assert.Greater(copies, 0, "Firing must play the muzzle flash");
            Assert.Less(copies, fired, "Flashes must be reused, not one made per shot");
            Assert.AreEqual(0, Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).Count(a => a.name == "One shot audio"),
                "World sounds must play on the pooled voices, not on a new object per sound (AudioSource.PlayClipAtPoint)");

            yield return new WaitForSeconds(1f);
            int playing = Object.FindObjectsByType<PooledEffect>(FindObjectsInactive.Exclude)
                .Count(e => e.name.StartsWith(weapon.muzzleFlashParticles.name));
            Assert.AreEqual(0, playing, "Flashes must go back to the pool when they end");
        }

        [UnityTest]
        public IEnumerator ExtraSlot_KeepsItsOwnAmmo()
        {
            yield return GameDriver.StartGame(game);

            WeaponBuy wallWeapon = game.UnownedWallWeapon();
            Assume.That(game.Owns(wallWeapon.weapon), Is.False);

            game.Inventory.SetCapacity(game.Inventory.weapons.Length + 1);
            int slot = game.Inventory.AddItem(wallWeapon.weapon);
            int[] othersBefore = Enumerable.Range(0, game.Inventory.weapons.Length)
                .Select(s => game.Shooting.ReturnCurrentAmmo(s)).ToArray();
            game.Equipment.EquipSlot(slot);
            yield return new WaitForSeconds(0.5f);
            Assume.That(game.Equipment.currentlyEquippedWeapon, Is.EqualTo(slot));
            Assert.AreEqual(wallWeapon.weapon.magazineSize, game.MagazineAmmo, "A new weapon comes with a full magazine");

            game.HoldFire();
            yield return GameDriver.WaitUntil(() => game.MagazineAmmo < wallWeapon.weapon.magazineSize, 3f);
            game.ReleaseFire();

            Assert.Less(game.Shooting.ReturnCurrentAmmo(slot), wallWeapon.weapon.magazineSize, "Firing uses the ammo of the new slot");
            for (int s = 0; s < othersBefore.Length; s++)
                if (s != slot)
                    Assert.AreEqual(othersBefore[s], game.Shooting.ReturnCurrentAmmo(s), $"Slot {s} must keep its ammo");
        }

        [UnityTest]
        public IEnumerator MysteryBox_OpensForItsPrice_AndGivesTheWeaponItStopsOn()
        {
            yield return GameDriver.StartGame(game);

            MysteryBox box = Object.FindObjectsByType<MysteryBox>(FindObjectsInactive.Exclude).FirstOrDefault();
            Assert.IsNotNull(box, "The level has no mystery box");
            Collider lid = GameDriver.ColliderOn(box, "MysteryBox");
            Assert.IsNotNull(lid, "The mystery box has no collider on the MysteryBox layer");
            game.SetMoney(box.price + 100);

            yield return game.InteractWhenLookingAt(lid);
            int moneyAfterInteract = game.Money;
            string lookedAt = GameDriver.WhatTheCameraLooksAt() + " | " + GameDriver.Describe(lid);
            yield return GameDriver.WaitUntil(() => box.IsOpen, 2f);
            Assert.IsTrue(box.IsOpen, $"Paying must open the box (money right after interacting: {moneyAfterInteract}, now: {game.Money}; the camera looked at {lookedAt}; lid enabled {lid.enabled}, trigger {lid.isTrigger})");
            Assert.AreEqual(100, game.Money, "Opening must charge the box price");

            yield return GameDriver.WaitUntil(() => box.OfferedWeapon != null, 10f);
            Weapon offered = box.OfferedWeapon;
            Assert.IsNotNull(offered, "The box must stop on a weapon");
            if (game.Owns(offered))     // The shuffle is random: free the slot so the player can take it
                game.Inventory.RemoveItem(game.Inventory.WeaponInInventoryIndex(offered));

            yield return game.InteractWhenLookingAt(lid);
            yield return null;
            Assert.IsTrue(game.Owns(offered), "Interacting with the open box must give its weapon");
            Assert.AreEqual(100, game.Money, "Taking the weapon is free");
        }

        static bool IsAliveZombie(CharacterStats enemy) => enemy is ZombieStats zombie && zombie != null && !zombie.IsDead();

        /// <summary>Drops a power-up of <paramref name="type"/> on the player, as a killed zombie would.</summary>
        IEnumerator PickUp(PowerType type)
        {
#if UNITY_EDITOR
            PowerUp powerUp = UnityEditor.AssetDatabase.FindAssets("t:PowerUp")
                .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<PowerUp>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(p => p != null && p.powerType == type);
            Assert.IsNotNull(powerUp, $"No {type} power-up asset");

            GameObject drop = Object.Instantiate(powerUp.prefab, game.Stats.transform.position, Quaternion.identity);
            drop.SetActive(true);
            yield return GameDriver.WaitUntil(() => drop == null, 2f);
            Assert.IsTrue(drop == null, $"The player did not pick up the {type} power-up");
#else
            Assert.Ignore("Power-up assets are only reachable in the Editor");
            yield break;
#endif
        }
    }
}
