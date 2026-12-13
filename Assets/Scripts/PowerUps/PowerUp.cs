using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

[CreateAssetMenu(fileName = "new Weapon", menuName = "Drops/PowerUp")]
public class PowerUp : ScriptableObject
{
    public GameObject prefab;
    public PowerType powerType;
    public int duration;
    public Sprite icon;
    public AudioClip pickupSound;

    [Tooltip("What the power-up changes while it lasts (duration). Empty for the instant ones: Max Ammo, Nuke.")]
    public StatModifier[] modifiers;
}
public enum PowerType 
{ 
    instaKill, 
    maxAmmo, 
    slowTime, 
    doublePoints, 
    nuke, 
    magicBoxDiscount,
    randomPerk
}
