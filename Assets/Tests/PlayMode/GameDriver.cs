using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>
    /// Drives the game the way a player would: aim at something and interact, fire, reload, pause, take damage.
    /// The tests talk to the game only through this class, so when the game's code is refactored only this
    /// class changes and the tests keep describing the same behaviour.
    /// </summary>
    public class GameDriver
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "TrainStation";

        public PlayerStats Stats { get; private set; }
        public Inventory Inventory { get; private set; }
        public EquipmentManager Equipment { get; private set; }
        public WeaponShooting Shooting { get; private set; }
        public PlayerInteractor Interactor { get; private set; }
        public PerkManager Perks { get; private set; }
        public UIManager UI { get; private set; }
        public Score Score { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        public RunState Run { get; private set; }

        public static IEnumerator LoadScene(string sceneName)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!load.isDone)
                yield return null;
            yield return null;  // Let Awake/Start run
        }

        /// <summary>Loads the game scene and finds the player's systems.</summary>
        public static IEnumerator StartGame(GameDriver driver)
        {
            yield return LoadScene(GameScene);
            yield return new WaitForSeconds(1f);
            driver.FindSystems();
        }

        public void FindSystems()
        {
            Stats = Object.FindAnyObjectByType<PlayerStats>();
            Inventory = Object.FindAnyObjectByType<Inventory>();
            Equipment = Object.FindAnyObjectByType<EquipmentManager>();
            Shooting = Object.FindAnyObjectByType<WeaponShooting>();
            Interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            Perks = Object.FindAnyObjectByType<PerkManager>();
            UI = Object.FindAnyObjectByType<UIManager>();
            Score = Object.FindAnyObjectByType<Score>();
            Spawner = Object.FindAnyObjectByType<EnemySpawner>();
            Run = Object.FindAnyObjectByType<GameSession>().Run;
        }

        #region Money

        public int Money => Run.Money;

        public void SetMoney(int amount) => Run.SetMoney(amount);

        #endregion

        #region Interaction

        /// <summary>
        /// Puts <paramref name="target"/> right in front of the camera, so the player is looking at it, and presses interact.
        /// Moving the object instead of the player keeps the test independent of where things are in the level.
        /// </summary>
        public void InteractWith(Component target, float distance = 1.5f)
        {
            PlaceInFrontOfCamera(target, distance);
            Interactor.Interact();
        }

        public static void PlaceInFrontOfCamera(Component target, float distance = 1.5f)
        {
            Transform cam = Camera.main.transform;
            Vector3 point = cam.position + cam.forward * distance;

            // The near face of the collider goes at that distance: big colliders (a whole wall) would otherwise
            // swallow the camera, and a ray that starts inside a collider does not hit it
            Collider collider = target.GetComponent<Collider>();
            Vector3 offset = Vector3.zero;
            if (collider != null)
            {
                Bounds bounds = collider.bounds;
                Vector3 forward = cam.forward;
                float depth = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.y) * bounds.extents.y + Mathf.Abs(forward.z) * bounds.extents.z;
                offset = bounds.center - target.transform.position - forward * depth;
            }
            target.transform.position = point - offset;
            Physics.SyncTransforms();
        }

        #endregion

        #region Weapons

        public Weapon EquippedWeapon => Inventory.GetItem(Equipment.currentlyEquippedWeapon);
        public int MagazineAmmo => Shooting.ReturnCurrentAmmo(Equipment.currentlyEquippedWeapon);
        public int ReserveAmmo => Shooting.ReturnStorageAmmo(Equipment.currentlyEquippedWeapon);

        public bool Owns(Weapon weapon) => Inventory.WeaponInInventory(weapon);

        /// <summary>A wall weapon the player does not have. (FindAnyObjectByType returned any of them, sometimes the starting pistol.)</summary>
        public WeaponBuy UnownedWallWeapon() =>
            Object.FindObjectsByType<WeaponBuy>(FindObjectsInactive.Exclude).FirstOrDefault(w => !Owns(w.weapon));

        /// <summary>The collider of <paramref name="target"/> on <paramref name="layer"/>: what the interaction ray hits.</summary>
        public static Collider ColliderOn(Component target, string layer) =>
            target.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && c.gameObject.layer == LayerMask.NameToLayer(layer));

        public void HoldFire()      => Shooting.StartShooting();
        public void ReleaseFire()   => Shooting.StopShooting();
        public void Reload()        => Shooting.ReloadEquipped();

        #endregion

        #region Player state

        public void Pause() => UI.ActivateIngameMenu();
        public bool IsPaused => UI.GameIsPaused();

        public void Kill() => Stats.TakeDamage(Stats.GetHealth() + 1000);

        /// <summary>True if a UI screen with this name is showing (a name from the game's Canvas).</summary>
        public static bool ScreenIsShowing(string name)
        {
            GameObject screen = GameObject.Find(name);
            return screen != null && screen.activeInHierarchy;
        }

        #endregion

        public static IEnumerator WaitUntil(System.Func<bool> condition, float timeout, System.Action everyFrame = null)
        {
            float waited = 0f;
            while (!condition() && waited < timeout)
            {
                everyFrame?.Invoke();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }
}
