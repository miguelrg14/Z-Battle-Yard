using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

public class EquipmentManager : MonoBehaviour
{
    GameControls playerInput;
    WeaponShooting shooting;
    Inventory inventory;
    PlayerHUD hud;

    [SerializeField] float switchWaitTime = 0.1f;

    public int currentlyEquippedWeapon = 2;
    public GameObject currentWeaponObject = null;
    public Transform currentWeaponMuzzleFlash = null;

    public Transform WeaponHolderR = null;
    public Animator currentWeaponAnim;

    public Weapon defaultWeapon = null;

    // The weapon models stay in the hand, hidden, instead of being instantiated and destroyed on every switch
    readonly Dictionary<Weapon, GameObject> weaponObjects = new Dictionary<Weapon, GameObject>();

    // A switch waits switchWaitTime before the new weapon is out. The equipped slot only changes when it is,
    // so the old weapon is not fired with the new one's ammo meanwhile.
    Coroutine pendingSwitch;
    int pendingSlot = -1;

    void Awake()
    {
        GetReferences();
    }

    void Start()
    {
        InitVariables();
    }

    /// Mouse ScrollWheel and gamepad: next weapon the player owns, skipping empty slots.
    /// It used to move one slot and give up if that slot was empty, so with the third slot of the Holster Master perk
    /// still empty, scrolling towards it did nothing. Scrolling again before a switch ends keeps going from the pending one.
    public void CycleWeapon(int direction)
    {
        int from = pendingSlot >= 0 ? pendingSlot : currentlyEquippedWeapon;
        int next = SlotUtility.NextOccupiedSlot(inventory.weapons, from, direction);
        if (next != from)
            RequestSwitch(next);
    }

    /// Number keys: the slot, if it holds a weapon. Key 3 used to throw IndexOutOfRange without the third slot.
    void SwitchToSlot(int slot) => RequestSwitch(slot);

    void RequestSwitch(int slot)
    {
        if (inventory.GetItem(slot) == null || !shooting.canReload)
            return;

        CancelPendingSwitch();
        if (slot != currentlyEquippedWeapon)
            pendingSwitch = StartCoroutine(SwitchAfterDelay(slot));
    }

    IEnumerator SwitchAfterDelay(int slot)
    {
        pendingSlot = slot;
        yield return new WaitForSeconds(switchWaitTime);
        pendingSwitch = null;
        pendingSlot = -1;

        if (shooting.canReload)
            EquipSlot(slot);
    }

    void CancelPendingSwitch()
    {
        if (pendingSwitch != null)
            StopCoroutine(pendingSwitch);
        pendingSwitch = null;
        pendingSlot = -1;
    }

    /// <summary>Takes out the weapon in <paramref name="slot"/> right away. Does nothing if the slot is empty.</summary>
    public void EquipSlot(int slot)
    {
        Weapon weapon = inventory.GetItem(slot);
        if (weapon == null)
            return;

        CancelPendingSwitch();
        currentlyEquippedWeapon = slot;
        UnequipWeapon();
        EquipWeapon(weapon);
    }

    /// <summary>Shows <paramref name="weapon"/> in the hand. Use <see cref="EquipSlot"/> to also change the equipped slot.</summary>
    public void EquipWeapon(Weapon weapon)
    {
        if (!weaponObjects.TryGetValue(weapon, out GameObject weaponObject) || weaponObject == null)
        {
            weaponObject = Instantiate(weapon.prefab, WeaponHolderR);
            weaponObjects[weapon] = weaponObject;
        }
        weaponObject.SetActive(true);
        currentWeaponObject = weaponObject;

        hud.UpdateNewWeaponUI(weapon.name ,weapon.icon, shooting.ReturnCurrentAmmoStats(), shooting.ReturnCurrentAmmoStorageStats());

        currentWeaponMuzzleFlash = currentWeaponObject.transform.GetChild(0); // Get MuzzleFlash "transform.position" from the equiped weapon!!!
    }

    public int GetCurrentlyEquippedWeapon()
    {
        return currentlyEquippedWeapon;
    }
    public void ChangeCurrentlyEquippedWeapon(int i)
    {
        currentlyEquippedWeapon = i;
    }

    public void UnequipWeapon()
    {
        if (currentWeaponObject != null)
            currentWeaponObject.SetActive(false);
    }

    void GetReferences()
    {
        inventory = GetComponent<Inventory>();
        hud = GetComponent<PlayerHUD>();
        shooting = GetComponent<WeaponShooting>();
    }
    void InitVariables()
    {
        playerInput = GameInput.CreateControls(this); // Initialize Player input to use new input system
        playerInput.Enable();

        playerInput.Weapon.SwitchWeapon.performed += e => OnScroll(e.ReadValue<float>()); // Mouse Scroll Switching
        playerInput.Weapon.SwitchWeapon1.performed += e => SwitchToSlot(0);     // KeyDown 1
        playerInput.Weapon.SwitchWeapon2.performed += e => SwitchToSlot(1);     // KeyDown 2
        playerInput.Weapon.SwitchWeapon3.performed += e => SwitchToSlot(2);     // KeyDown 3
        playerInput.WeaponGamePad.SwitchWeapon.performed += e => CycleWeapon(1);     // GamePad Switching
    }

    void OnScroll(float scroll)
    {
        if (scroll > 0f)        CycleWeapon(-1);   // Forward
        else if (scroll < 0f)   CycleWeapon(1);    // Backwards
    }

    void OnDisable()
    {
        playerInput.Disable();
    }
}
