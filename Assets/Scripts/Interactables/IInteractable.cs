using ZBattleYard.Core;

/// <summary>
/// Something the player can use with the interact key: a perk machine, a wall weapon, a door, the mystery box, a pickup.
/// <see cref="PlayerInteractor"/> finds it on the collider the player looks at (or a parent of it). Each object knows its
/// own rules, so a new kind of interactable is a new component, not another branch in the player.
/// </summary>
public interface IInteractable
{
    /// <summary>What to show while the player looks at it. False when there is nothing to do with it right now.</summary>
    bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt);

    /// <summary>The player pressed the interact key while looking at it.</summary>
    void Interact(PlayerInteractor player);
}
