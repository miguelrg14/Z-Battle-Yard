using UnityEngine;

/// <summary>
/// Finds a component in the same scene as the caller. Systems use it once, when they wake up, instead of a singleton:
/// when a match restarts the new scene wakes up while the old one is still loaded, so a static instance or a plain
/// FindAnyObjectByType can hand the new match an object of the old one.
/// </summary>
public static class SceneLookup
{
    /// <summary>The first <typeparamref name="T"/> in <paramref name="caller"/>'s scene, or null.</summary>
    public static T Find<T>(Component caller) where T : Component
    {
        foreach (T found in Object.FindObjectsByType<T>())
            if (found.gameObject.scene == caller.gameObject.scene)
                return found;
        return null;
    }
}
