using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using ZBattleYard.Core;

/// <summary>
/// The text in the middle of the screen that says what the interact key does. It rewrites its texts only when the
/// prompt changes: they used to be rebuilt every frame, the key label included.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] CanvasGroup group;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text detailText;
    [SerializeField] TMP_Text keyText;

    InteractionPrompt shown;
    bool visible;

    void Awake() => SetVisible(false);

    /// <summary>Shows <paramref name="prompt"/>, with the key bound to <paramref name="interactAction"/> when it asks for it.</summary>
    public void Show(InteractionPrompt prompt, InputAction interactAction)
    {
        if (visible && prompt.Equals(shown))
            return;

        shown = prompt;
        titleText.text = prompt.Title;
        if (prompt.HasPrice)
            detailText.SetText("{0}", prompt.Price);
        else
            detailText.text = prompt.Detail;
        keyText.text = prompt.ShowKey && interactAction != null ? "(" + interactAction.GetBindingDisplayString(0) + ")" : "";
        SetVisible(true);
    }

    public void Hide()
    {
        if (visible)
            SetVisible(false);
    }

    void SetVisible(bool value)
    {
        visible = value;
        group.alpha = value ? 1f : 0f;
    }
}
