using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Shows an icon for each timed power-up while it lasts. It listens to the match's <see cref="RunState"/>: the icon comes
/// out when the effect starts and goes when it ends. Every icon below it says which power-up it stands for.
/// </summary>
public class PowerUpUIManager : MonoBehaviour
{
    PowerUpUIIconLogic[] icons;
    RunState run;

    void Awake()
    {
        icons = GetComponentsInChildren<PowerUpUIIconLogic>(true);
        run = GameSession.FindRun(this);
        run.EffectAdded += OnEffectAdded;
        run.EffectRemoved += OnEffectRemoved;
    }

    void OnDestroy()
    {
        run.EffectAdded -= OnEffectAdded;
        run.EffectRemoved -= OnEffectRemoved;
    }

    void OnEffectAdded(object source)
    {
        if (source is PowerUp powerUp)
            IconOf(powerUp)?.Show(run);
    }

    void OnEffectRemoved(object source)
    {
        if (source is PowerUp powerUp)
            IconOf(powerUp)?.Hide();
    }

    PowerUpUIIconLogic IconOf(PowerUp powerUp)
    {
        foreach (PowerUpUIIconLogic icon in icons)
            if (icon.PowerUp == powerUp)
                return icon;
        return null;
    }
}
