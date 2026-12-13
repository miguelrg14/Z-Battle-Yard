using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using ZBattleYard.Core;

public class StatsManager : MonoBehaviour
{
    GameControls playerInput;
    EnemySpawner enemySpawner;

    /// Canvas
    [Header("Endgame Stats Texts")]
    [SerializeField] TextMeshProUGUI endRoundsSurvivedText;
    [SerializeField] TextMeshProUGUI endPointsText;
    [SerializeField] TextMeshProUGUI endKillsText;
    [SerializeField] TextMeshProUGUI endHeadshotsText;

    [Header("Tabbing ingame Stats Texts")]
    [SerializeField] CanvasGroup hudCanvasGroup;
    [SerializeField] CanvasGroup tabCanvasGroup;
    [SerializeField] TextMeshProUGUI tabRoundsSurvivedText;
    [SerializeField] TextMeshProUGUI tabPointsText;
    [SerializeField] TextMeshProUGUI tabKillsText;
    [SerializeField] TextMeshProUGUI tabHeadshotsText;

    RunState run;   // Kills, headshots and points of this match

    void Awake() => GetReferences();
    void Start() => InitializeVariables();

    public void UpdateEndgameStats()
    {
        endRoundsSurvivedText.text = enemySpawner.GetRoundNumb_UI().ToString();
        endPointsText.text = run.TotalPoints.ToString();
        endKillsText.text = run.Kills.ToString();
        endHeadshotsText.text = run.Headshots.ToString();
    }

    public void UpdateTabbingStats()
    {
        tabRoundsSurvivedText.text = enemySpawner.GetRoundNumb_UI().ToString();
        tabPointsText.text = run.TotalPoints.ToString();
        tabKillsText.text = run.Kills.ToString();
        tabHeadshotsText.text = run.Headshots.ToString();
    }

    void ActivateStatsUI()  // See stats ingame when tabbing
    {
        UpdateTabbingStats();
        hudCanvasGroup.alpha = 0;
        tabCanvasGroup.alpha = 1;
    }
    void DeactivateStatsUI()  // See stats ingame when tabbing
    {
        UpdateTabbingStats();
        hudCanvasGroup.alpha = 1;
        tabCanvasGroup.alpha = 0;
    }    

    void GetReferences()
    {
        playerInput = GameInput.CreateControls(this); // Initialize Player input to use new input system
        playerInput.Enable(); // Enable input system!
        playerInput.OnFoot.SeeStats.performed += e => ActivateStatsUI();   // Hold to show stats
        playerInput.OnFoot.SeeStats.canceled += e => DeactivateStatsUI();   // Release to hide stats

        enemySpawner = GetComponent<EnemySpawner>();
        run = GameSession.FindRun(this);
        run.StatsChanged += UpdateTabbingStats;
    }

    void InitializeVariables()
    {
        tabCanvasGroup.alpha = 0;
    }

    void OnDisable()
    {
        playerInput.Disable();
    }

    void OnDestroy() => run.StatsChanged -= UpdateTabbingStats;
}
