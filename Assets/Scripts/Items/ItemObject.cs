using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// An item in the world: a weapon or a consumable on the floor, or one of the weapons a mystery box shows. Inside a box
/// the box decides, since it knows which weapon is on offer.
/// </summary>
public class ItemObject : MonoBehaviour, IInteractable
{
    public Item item;
    [SerializeField] string pickupText = "Pickup";

    MysteryBox box;

    void Awake() => box = GetComponentInParent<MysteryBox>(true);

    public bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt)
    {
        if (box != null)
            return box.TryGetPrompt(player, out prompt);

        prompt = InteractionPrompt.WithText(item.name, pickupText);
        return !player.Owns(item);
    }

    public void Interact(PlayerInteractor player)
    {
        if (box != null)
        {
            box.Interact(player);
            return;
        }
        if (player.Owns(item))
            return;

        switch (item)
        {
            case Weapon weapon:
                player.TakeOut(player.Inventory.AddItem(weapon));
                break;
            case Consumable { type: ConsumableType.Medikit }:
                player.Stats.Heal(player.Stats.GetMaxHealth());
                break;
            case Consumable { type: ConsumableType.Ammo }:
                player.Shooting.RefillAllAmmo();
                break;
        }
        Destroy(gameObject);
    }
}
