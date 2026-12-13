using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

public class Inventory : MonoBehaviour
{
    #region - Variables -

    [SerializeField] public Weapon[] weapons; // 0 = primary, 1 = secondary, 2 = tertiary

    [SerializeField] public int inventorySpace = 2;
    int baseSlots;      // Slots without perks
    RunState run;

    PlayerHUD hud;
    WeaponShooting shooting;
    EquipmentManager equipmentManager;

    #endregion

    #region - Awake | Start -

    void Awake()
    {
        baseSlots = inventorySpace;
        run = GameSession.FindRun(this);
        run.ModifiersChanged += ApplyRunModifiers;
        GetReferences();
    }
    void Start()
    {
        InitVariables();        
    }

    #endregion

    #region - Logic -

    /// <summary>
    /// Puts <paramref name="newItem"/> in the first empty slot, or in place of the equipped weapon when every slot is full,
    /// and fills its ammo. Returns the slot. It does not take the weapon out: call EquipmentManager.EquipSlot for that.
    /// (It used to change the equipped slot itself, so when the caller could not take the weapon out during a reload,
    /// the game fired the new weapon's ammo with the old one in the hand.)
    /// </summary>
    public int AddItem(Weapon newItem)
    {
        if (weapons.Length != inventorySpace)
            ResizeInventorySpace(inventorySpace);

        int slot = SlotUtility.FirstEmptySlot(weapons);
        if (slot < 0)
            slot = Mathf.Clamp(equipmentManager.currentlyEquippedWeapon, 0, weapons.Length - 1);

        weapons[slot] = newItem;
        shooting.InitAmmo(slot, newItem);
        return slot;
    }

    /// <summary>Number of weapon slots (the Holster Master perk gives a third one). Never removes a weapon.</summary>
    public void SetCapacity(int slots)
    {
        inventorySpace = Mathf.Max(slots, weapons.Length, 1);
        ResizeInventorySpace(inventorySpace);
    }

    // Holster Master perk: one more slot. SetCapacity never takes a slot away.
    void ApplyRunModifiers() => SetCapacity(baseSlots + Mathf.RoundToInt(run.Bonus(RunStat.ExtraWeaponSlots)));

    void OnDestroy() => run.ModifiersChanged -= ApplyRunModifiers;

    public void RemoveItem(int index) // Remove item from weapon Inventory
    {
        weapons[index] = null;
    }

    public Weapon GetItem(int index) // Gets if the Weapon object of the index asked with "index" (primary, secondary, tertiary)
    {
        // Read-only: it used to also change the equipped slot, so asking for a slot (ammo pickups ask for every one)
        // left the game shooting from another slot than the weapon in hand, or threw IndexOutOfRange with 2 slots
        if (index < 0 || index >= weapons.Length)
            return null;
        return weapons[index];
    }

    public void ResizeInventorySpace(int newSize)
    {
        Array.Resize(ref weapons, newSize);
    }
    public bool WeaponInInventory(Weapon weapon) => WeaponInInventoryIndex(weapon) >= 0;

    /// <summary>Slot that holds <paramref name="weapon"/>, or -1 if the player doesn't own it.</summary>
    public int WeaponInInventoryIndex(Weapon weapon) => SlotUtility.IndexOf(weapons, weapon);
    #endregion

    void GetReferences()
    {
        shooting = GetComponent<WeaponShooting>();
        equipmentManager = GetComponent<EquipmentManager>();
    }

    void InitVariables()
    {
        ResizeInventorySpace(inventorySpace);
        
        int slot = AddItem(equipmentManager.defaultWeapon);    // Add weapon to inventory array
        equipmentManager.EquipSlot(slot);   // Equip default weapon
    }
}
