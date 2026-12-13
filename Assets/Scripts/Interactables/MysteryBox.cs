using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

/// <summary>Opens for a price, shuffles its weapons and offers the one it stops on.</summary>
public class MysteryBox : MonoBehaviour, IInteractable
{
    Animator controller;
    Animation gunMovement;

    // State of this box. They were static, shared by every box in the level: opening one opened them all
    bool openRequested;
    bool triggerWeapon = true;
    bool idle;  // Closed and tidied up: nothing to do until someone opens it

    static readonly int OpenLidState = Animator.StringToHash("OpenMysteryBox");

    /// <summary>The box is running: open, shuffling or showing a weapon.</summary>
    public bool IsOpen { get; private set; }
    /// <summary>The shuffle has stopped on a weapon the player can take.</summary>
    public bool CanTakeWeapon { get; private set; }

     [Header("Gun Logic")]
    public GameObject[] guns;
    [SerializeField] private GameObject gunsList;

    [SerializeField] string boxText = "Mystery Box";
    [SerializeField] string pickupText = "Pickup";

    /*[SerializeField] */public int price = 950;
    public int salePrice = 10;
    public AudioClip boxMusic;

    public int selectedWeapon = 0;
    public float timer;
    public int counter, counterCompare;
    public Transform gunPosition;

    [Header("Colliders")]
    [SerializeField] private Collider boxCollider;
    [SerializeField] private Collider allowPickupCollider;

    void Start()
    {
        controller = GetComponentsInChildren<Animator>()[0];
        gunMovement = GetComponentsInChildren<Animation>()[0];
    }

    // The shuffle counts physics steps, so its speed does not depend on the frame rate
    void FixedUpdate()
    {
        if (idle && !openRequested)
            return;     // It used to check the animations and hide every weapon on every physics step while closed
        UpdateMysteryBox();
    }

    void ResetGuns()
    {
        // Insert guns into the array that controls randomness
        int i = 0;
        foreach (Transform child in gunsList.transform)
        {
            guns[i] = child.transform.gameObject;
            i++;
        }
    }

    public void UpdateMysteryBox()
    {
        if (openRequested) // When opening box
        {
            OpenMysteryBox();
            openRequested = false;
            idle = false;
            CanTakeWeapon = false;
            triggerWeapon = true;
            IsOpen = true;
        }
        else if (controller.GetCurrentAnimatorStateInfo(0).shortNameHash == OpenLidState || gunMovement.IsPlaying("GunRiseMysteryBox")) // Box is playing: Timer && Randomizer
        {

            if (!IsOpen) // Reset code
                ResetMysteryBox();

            else // Principal code
            {
                timer += Time.deltaTime;

                if (timer < 4.0f && counter < counterCompare)
                    counter++;

                else if (counter == counterCompare)
                {
                    counter = 0;
                    RandomizeWeapon();
                    counterCompare++;
                }
                else if (triggerWeapon) // Last weapon
                {
                    CanTakeWeapon = true;
                    triggerWeapon = false;
                }
                guns[selectedWeapon].transform.position = gunPosition.transform.position;
            }
        }
        else // Box is closed
        {
            counter = 0;
            counterCompare = 0;
            timer = 0f;
            DisableGuns();
            IsOpen = false;
            idle = true;
        }
    }

    /// <summary>Price to open it now: the sale price while the box sale power-up lasts.</summary>
    public int CurrentPrice(RunState run) => run.Has(RunStat.MysteryBoxSale) ? salePrice : price;

    /// <summary>Starts the box on its next update. False if it is already running.</summary>
    public bool RequestOpen()
    {
        if (IsOpen || openRequested)
            return false;
        openRequested = true;
        return true;
    }

    /// <summary>The player took the weapon: the box closes.</summary>
    public void WeaponTaken() => IsOpen = false;

    /// <summary>The weapon the shuffle stopped on, or null while there is none to take.</summary>
    public Weapon OfferedWeapon =>
        CanTakeWeapon && selectedWeapon < guns.Length && guns[selectedWeapon].TryGetComponent(out ItemObject shown) ? shown.item as Weapon : null;

    // Closed: open it. Open: take the weapon on offer (looking at the box or at the weapon itself)
    public bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt)
    {
        if (!IsOpen)
        {
            prompt = InteractionPrompt.WithPrice(boxText, CurrentPrice(player.Run));   // The sale power-up lowers it
            return true;
        }

        Weapon offered = OfferedWeapon;
        prompt = offered != null ? InteractionPrompt.WithText(offered.name, pickupText) : default;
        return offered != null && !player.Owns(offered);
    }

    public void Interact(PlayerInteractor player)
    {
        if (!IsOpen)
        {
            int boxPrice = CurrentPrice(player.Run);
            if (player.Score.CanAfford(boxPrice) && RequestOpen())
                player.Score.Spend(boxPrice);
            return;
        }

        Weapon offered = OfferedWeapon;
        if (offered == null || player.Owns(offered))
            return;
        int slot = player.Inventory.AddItem(offered);
        WeaponTaken();
        player.Equipment.EquipSlot(slot);
    }

    public void OpenMysteryBox()
    {
        OpenLid();
        StartGunMovement();
        GetComponent<AudioSource>().clip = boxMusic;
        GetComponent<AudioSource>().Play();
    }

    void RandomizeWeapon()
    {
        int gunCount = guns.Length; // Number of guns in the box
        if (gunCount == 0)
            return;

        // Pick a different gun than the current one (this used to loop forever with a single gun)
        int rand = Random.Range(0, gunCount);
        if (gunCount > 1 && rand == selectedWeapon)
            rand = (rand + Random.Range(1, gunCount)) % gunCount;

        selectedWeapon = rand;

        DisableGuns();

        guns[selectedWeapon].SetActive(true);
        guns[selectedWeapon].transform.position = gunPosition.transform.position;
    }

    void DisableGuns()
    {
        for (int i = 0; i < guns.Length; i++)
            guns[i].SetActive(false);
    }

    void OpenLid() { controller.Play("OpenMysteryBox"); }

    void CloseLid() { controller.Play("CloseMysteryBox"); }

    void StartGunMovement() { gunMovement.Play(); }

    void StopGunMovement() { gunMovement.Stop(); }

    void ResetMysteryBox()
    {
        DisableGuns();
        CloseLid();
        StopGunMovement();
        counter = 0;
        counterCompare = 0;
        timer = 0f;
        openRequested = false;
        CanTakeWeapon = false;
        triggerWeapon = true;
        IsOpen = false;
    }

}
