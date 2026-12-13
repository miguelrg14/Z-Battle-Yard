using UnityEngine;
using ZBattleYard.Core;

/// <summary>A weapon on a wall: sells the weapon, then refills of its ammo while the player has it.</summary>
public class WeaponBuy : MonoBehaviour, IInteractable
{
    public Weapon weapon;
    [SerializeField] string ammoText = "Ammo";
    [SerializeField] string ammoFullText = "Ammo Full!";

    public bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt)
    {
        int slot = player.Inventory.WeaponInInventoryIndex(weapon);
        if (slot < 0)
            prompt = InteractionPrompt.WithPrice(weapon.name, weapon.weaponPrice);
        else if (player.Shooting.WeaponHasMaxAmmo(slot))
            prompt = InteractionPrompt.WithText(weapon.name, ammoFullText, showKey: false);
        else
            prompt = InteractionPrompt.WithPrice(ammoText, weapon.ammoPrice);
        return true;
    }

    public void Interact(PlayerInteractor player)
    {
        int slot = player.Inventory.WeaponInInventoryIndex(weapon);
        if (slot >= 0)
        {
            // Ammo is charged only when it is not full
            if (!player.Shooting.WeaponHasMaxAmmo(slot) && player.Score.Spend(weapon.ammoPrice))
            {
                player.Shooting.InitAmmo(slot, weapon);
                player.TakeOut(slot);
            }
        }
        else if (player.Score.Spend(weapon.weaponPrice))
            player.TakeOut(player.Inventory.AddItem(weapon));
    }
}
