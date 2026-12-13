using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// The <see cref="GameControls"/> of each loaded scene, shared by every script in it.
///
/// Every gameplay script used to create its own instance (15 in the game scene), each reading the devices and running
/// its own copies of the actions, and a rebind in the options menu had to be copied to all of them. Now a scene has
/// one instance: it is created enabled, with the saved binding overrides, the first time a script of that scene asks
/// for it, and it is disposed when the scene unloads, which also drops every callback its scripts added.
///
/// Scripts must not enable, disable or dispose it: that would turn off the input of every other script.
/// It is per scene, not global, because on a restart the new scene starts before the old one is unloaded.
/// </summary>
public static class GameInput
{
    public const string BindingOverridesKey = "inputBindingOverrides";

    static readonly Dictionary<Scene, GameControls> byScene = new Dictionary<Scene, GameControls>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        byScene.Clear();
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    /// <summary>The controls of the scene <paramref name="owner"/> is in.</summary>
    public static GameControls For(Component owner)
    {
        Scene scene = owner.gameObject.scene;
        if (byScene.TryGetValue(scene, out GameControls controls) && controls.asset != null)
            return controls;

        controls = new GameControls();
        string overrides = PlayerPrefs.GetString(BindingOverridesKey, string.Empty);
        if (!string.IsNullOrEmpty(overrides))
            controls.asset.LoadBindingOverridesFromJson(overrides);
        controls.Enable();

        byScene[scene] = controls;
        return controls;
    }

    /// <summary>Saves the overrides of <paramref name="source"/> and copies them to the controls of every other loaded scene.</summary>
    public static void SaveAndBroadcastOverrides(InputActionAsset source)
    {
        string overrides = source.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(BindingOverridesKey, overrides);
        PlayerPrefs.Save();

        foreach (GameControls controls in byScene.Values)
        {
            InputActionAsset asset = controls.asset;
            if (asset != null && asset != source)
            {
                asset.RemoveAllBindingOverrides();
                asset.LoadBindingOverridesFromJson(overrides);
            }
        }
    }

    /// <summary>Removes every saved override and resets all loaded controls to the default bindings.</summary>
    public static void ResetOverrides()
    {
        PlayerPrefs.DeleteKey(BindingOverridesKey);

        foreach (GameControls controls in byScene.Values)
            if (controls.asset != null)
                controls.asset.RemoveAllBindingOverrides();
    }

    static void OnSceneUnloaded(Scene scene)
    {
        if (!byScene.TryGetValue(scene, out GameControls controls))
            return;

        byScene.Remove(scene);
        InputActionAsset asset = controls.asset;
        if (asset == null)
            return;

        asset.Disable();
        if (Application.isPlaying)
            Object.Destroy(asset);
        else
            Object.DestroyImmediate(asset);
    }
}
