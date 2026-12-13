using System;
using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// The perks the player has bought. A perk is data: its asset lists what it changes (<see cref="Perk.modifiers"/>), and
/// buying it adds those modifiers to the match's <see cref="RunState"/>, where every system reads them. Adding a perk is
/// a new asset, with no code here.
/// </summary>
public class PerkManager : MonoBehaviour
{
    [SerializeField] PerkUIManager perkUIManager;

    [SerializeField] int perkInventoryLength = 10;
    [SerializeField] public Perk[] perkList;

    RunState run;

    void Awake() => run = GameSession.FindRun(this);

    void Start()
    {
        Array.Resize(ref perkList, perkInventoryLength);

        // Perks set in the Inspector (to test them) work as if they had been bought
        foreach (Perk perk in perkList)
            if (perk != null)
                Apply(perk);
    }

    public bool Has(Perk perk) => perk != null && run.HasEffect(perk);

    /// <summary>Gives the player <paramref name="perk"/>. False if it already has it or every perk slot is used.</summary>
    public bool Acquire(Perk perk)
    {
        if (perk == null || Has(perk))
            return false;

        int freeSlot = SlotUtility.FirstEmptySlot(perkList);
        if (freeSlot < 0)   // All perk slots are used (the old code overwrote the first perk)
            return false;

        perkList[freeSlot] = perk;
        Apply(perk);
        return true;
    }

    void Apply(Perk perk)
    {
        run.AddEffect(perk, perk.modifiers);
        perkUIManager.Show(perk);
    }
}
