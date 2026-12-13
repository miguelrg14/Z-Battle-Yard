using UnityEngine;

/// <summary>Shows the icon of each perk the player has. Every icon below it says which perk it stands for.</summary>
public class PerkUIManager : MonoBehaviour
{
    PerkUIIconLogic[] icons;

    void Awake() => icons = GetComponentsInChildren<PerkUIIconLogic>(true);

    public void Show(Perk perk)
    {
        foreach (PerkUIIconLogic icon in icons)
            if (icon.Perk == perk)
                icon.ActivatePerkUI();
    }
}
