using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player flashlight, toggled with the Lantern action.
/// The GameObject starts active so Awake can subscribe to the input, then hides itself.
/// </summary>
public class Lantern : MonoBehaviour
{
    GameControls playerInput;
    bool lanternOn = false;

    void Awake()
    {
        playerInput = GameInput.For(this);
        playerInput.OnFoot.Lantern.performed += OnLanternPressed;

        gameObject.SetActive(false);    // Start the game with the lantern off
    }

    // The scene's controls outlive the lantern (and stay on while it is hidden): remove only this callback
    void OnDestroy()
    {
        if (playerInput == null)
            return;

        playerInput.OnFoot.Lantern.performed -= OnLanternPressed;
    }

    void OnLanternPressed(InputAction.CallbackContext context) => ToggleLantern();

    void ToggleLantern()
    {
        lanternOn = !lanternOn;
        gameObject.SetActive(lanternOn);
    }
}
