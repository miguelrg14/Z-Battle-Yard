using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ZBattleYard.Core;

public class CameraController : MonoBehaviour
{
    GameControls playerInput;
    PlayerStats stats;

    public Transform cameraHolder;

    [Header("View Settings")]
    [SerializeField] float viewClampYMin = -80;
    [SerializeField] float viewClampYMax = 80;

    public bool viewXInverted;
    public bool viewYInverted;

    [Header("Stance Settings")]
    public float cameraHeight;
    public float cameraHeightVelocity;

    float xRot;

    Vector3 moveDirection;
    /// <summary>The view does not follow the mouse (pause menu).</summary>
    public bool Locked { get; set; }

    void Awake() => GetReferences();
    void Start() => InitializeVariables();
    void Update()
    {
        if (Locked)
            return;
        CalculateView();
    }

    /// <summary>
    ///     Calculates view depending on used device
    /// </summary>
    void CalculateView()
    {
        CalculateViewMouse(playerInput.OnFoot.Look.ReadValue<Vector2>(), 0.1f); // Mouse
        // A stick gives a rate, not a per-frame delta like the mouse: scale it by the frame time (kept at its 60 fps speed),
        // otherwise the camera turned faster the higher the frame rate
        CalculateViewMouse(playerInput.OnFootGamePad.Look.ReadValue<Vector2>(), Time.deltaTime * Smoothing.ReferenceFrameRate); // Gamepad

    }

    /// <summary>
    /// 
    ///     CalculateViewMouse && CalculateViewGamePad -- Mouse && GamePad view camera
    ///     
    ///     Called by Update.
    ///     
    ///     Returns player view camera rotation.
    ///     It works with 2 types of movement:
    ///     Rotate the entire player on Y axis to look left or right.
    ///     Rotate the camera on X axis to look up and down.
    ///     
    ///     Compatible with gamepad via different methods and sensivities
    ///     (the gamepad uses twice the mouse sensitivity)
    /// 
    /// </summary>
    /// <param name="input"></param>
    void CalculateViewMouse(Vector2 input, float sensitivityMultiplier)
    {
        float mouseX = input.x * GameSettings.MouseSensitivity * sensitivityMultiplier;
        float mouseY = input.y * GameSettings.MouseSensitivity * sensitivityMultiplier;
        if (viewXInverted) mouseX = -mouseX;   // The invert options existed but were never read
        if (viewYInverted) mouseY = -mouseY;

        xRot -= mouseY;
        xRot = Mathf.Clamp(xRot, viewClampYMin, viewClampYMax);

        if (!stats.IsDead()) // || UIManager.isPaused
        {
            cameraHolder.localRotation = Quaternion.Euler(new Vector3(xRot, 0, 0));
            transform.Rotate(new Vector3(0, mouseX, 0));
        }
        else if (Cursor.lockState == CursorLockMode.Locked)
            UnlockCursor();
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void GetReferences()
    {
        stats = GetComponent<PlayerStats>();
    }
    void InitializeVariables()
    {
        playerInput = GameInput.CreateControls(this); // Initialize Player input to use new input system
        if (!playerInput.asset.enabled) playerInput.Enable(); // Enable input system!

        Locked = false;
        LockCursor();
    }

    void OnDisable()
    {
        playerInput.Disable();
    }
}
