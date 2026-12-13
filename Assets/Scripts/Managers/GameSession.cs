using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Owns the <see cref="RunState"/> of the match being played: money, kills, perks and power-ups. It lives in the game
/// scene, so a new match (a scene load) always starts from a clean state. Systems find it once, when they wake up.
/// </summary>
public class GameSession : MonoBehaviour
{
    RunState run;

    /// <summary>The state of this match. Created the first time anyone asks, so the order of Awake calls does not matter.</summary>
    public RunState Run => run ??= new RunState();

    void Update() => Run.Tick(Time.time);   // Ends the power-ups whose time is up (scaled time: pausing stops them)

    /// <summary>
    /// The session of the scene <paramref name="caller"/> is in, or null outside a game scene. It must be that scene's:
    /// when a match restarts, the new scene wakes up while the old one is still loaded, and a plain FindAnyObjectByType
    /// could hand the new match the old match's session.
    /// </summary>
    public static GameSession Find(Component caller)
    {
        foreach (GameSession session in FindObjectsByType<GameSession>())
            if (session.gameObject.scene == caller.gameObject.scene)
                return session;
        return null;
    }

    /// <summary>The run of <paramref name="caller"/>'s scene, or a throwaway one so a system can work outside a match.</summary>
    public static RunState FindRun(Component caller)
    {
        GameSession session = Find(caller);
        return session != null ? session.Run : new RunState();
    }
}
