using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Finds the <see cref="IInteractable"/> the player is looking at, shows its prompt and uses it with the interact key.
/// The interactables do the work through the player systems exposed here. (It used to be PlayerPickup: one raycast
/// and one block of code per kind of object, twice, once for the prompt and once for the key.)
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    static readonly string[] InteractableLayerNames =
        { "Perk", "Pickup", "MysteryBoxWeapon", "MysteryBox", "PurchasableWall", "PurchasableWeapon" };

    [SerializeField] Score score;
    [SerializeField] InteractionPromptUI prompt;
    [SerializeField] float interactRange = 3;

    GameControls playerInput;
    Camera cam;
    int interactableLayers;

    // The last collider looked at and what it belongs to, so the lookup runs only when the player looks somewhere else
    Collider lookedAt;
    IInteractable lookedAtInteractable;

    public Score Score => score;
    public RunState Run { get; private set; }
    public Inventory Inventory { get; private set; }
    public WeaponShooting Shooting { get; private set; }
    public EquipmentManager Equipment { get; private set; }
    public PlayerStats Stats { get; private set; }
    public PerkManager Perks { get; private set; }
    public EnemySpawner Spawner { get; private set; }

    void Awake()
    {
        cam = Camera.main;
        Run = GameSession.FindRun(this);
        Inventory = GetComponent<Inventory>();
        Shooting = GetComponent<WeaponShooting>();
        Equipment = GetComponent<EquipmentManager>();
        Stats = GetComponent<PlayerStats>();
        Perks = GetComponent<PerkManager>();
        Spawner = GetComponentInChildren<EnemySpawner>();
        interactableLayers = LayerMask.GetMask(InteractableLayerNames);
    }

    void Start()
    {
        playerInput = GameInput.CreateControls(this);
        playerInput.Enable();
        playerInput.OnFoot.Interact.performed += e => Interact();
    }

    void OnDisable() => playerInput?.Disable();

    void Update()
    {
        IInteractable target = LookedAt();
        if (target != null && target.TryGetPrompt(this, out InteractionPrompt current))
            prompt.Show(current, playerInput?.OnFoot.Interact);
        else
            prompt.Hide();
    }

    /// <summary>Uses whatever the player is looking at: the same as pressing the interact key.</summary>
    public void Interact() => LookedAt()?.Interact(this);

    /// <summary>True when the player has <paramref name="item"/> in a weapon slot.</summary>
    public bool Owns(Item item) => item is Weapon weapon && Inventory.WeaponInInventory(weapon);

    /// <summary>
    /// Takes out the weapon just bought or picked up. During a reload it waits in its slot, unless it replaced the weapon in
    /// the hand: then it comes out anyway, or the old model would keep firing the new weapon's ammo.
    /// </summary>
    public void TakeOut(int slot)
    {
        if (Shooting.canReload || slot == Equipment.currentlyEquippedWeapon)
            Equipment.EquipSlot(slot);
        Shooting.CheckCanShoot(Equipment.currentlyEquippedWeapon);
    }

    IInteractable LookedAt()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableLayers))
        {
            lookedAt = null;
            lookedAtInteractable = null;
            return null;
        }

        if (hit.collider != lookedAt)
        {
            lookedAt = hit.collider;
            lookedAtInteractable = lookedAt.GetComponentInParent<IInteractable>();
        }
        // A door bought or a pickup taken is gone, but its collider can still be the last one hit
        return lookedAtInteractable as Object != null ? lookedAtInteractable : null;
    }
}
