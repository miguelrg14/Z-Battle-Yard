using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

public class GrenadeLogic : MonoBehaviour
{
    GameControls playerInput;

    [Header("Grenade Launch")]
    [SerializeField] Transform grenadeSpawnParent;
    [SerializeField] GameObject grenadePrefab;
    [SerializeField] float throwForce = 20f;
    [SerializeField] float grenadeReloadTimer = 2f;
    [SerializeField] int maxGrenadesInInventory = 4;

    int grenadesInInventory = 2;

    /// <summary>Grenades the player carries.</summary>
    public int Grenades => grenadesInInventory;
    /// <summary>Raised with the new count whenever it changes.</summary>
    public event System.Action<int> GrenadesChanged;
    bool isThrowingGrenade = false;

    GameObject grenadeInHand;

    void Start() => Initialize();

    public void AddNewRoundGrenades(int amount)
    {
        SetGrenades(WaveRules.RefillGrenades(grenadesInInventory, amount, maxGrenadesInInventory));
    }
    public void RemoveGrenades(int amount)
    {
        SetGrenades(grenadesInInventory - amount);
    }
    void SetGrenades(int count)
    {
        grenadesInInventory = count;
        GrenadesChanged?.Invoke(count);
    }
    public void SpawnGrenade()
    {
        if (!isThrowingGrenade && grenadesInInventory > 0)
        {
            RemoveGrenades(1);
            grenadeInHand = Instantiate(grenadePrefab, grenadeSpawnParent.position, grenadeSpawnParent.rotation); // Create grenade
            grenadeInHand.transform.parent = grenadeSpawnParent.transform;
            StartCoroutine(ReloadGrenade());
        }

    }
    void GrenadeThrowLogic()
    {
        if (grenadeInHand == null)
            return;

        Rigidbody rb = grenadeInHand.GetComponent<Rigidbody>(); // Get the rigidbody of the grenade
        rb.isKinematic = false;
        rb.AddForce(grenadeInHand.transform.forward * throwForce, ForceMode.VelocityChange); // Add a force to it's rigidbody forward
        grenadeInHand.transform.parent = null;

        grenadeInHand = null;
    }
    IEnumerator ReloadGrenade() // Coroutine - Grenade Timer
    {
        isThrowingGrenade = true;
        yield return new WaitForSeconds(grenadeReloadTimer - .25f);

        yield return new WaitForSeconds(.25f);
        isThrowingGrenade = false;
    }

    void Initialize()
    {
        playerInput = GameInput.For(this); // Initialize Player input to use new input system
        playerInput.Weapon.Grenade.started += e => SpawnGrenade(); // Grenade
        playerInput.Weapon.Grenade.canceled += e => GrenadeThrowLogic(); // Grenade
    }
}
