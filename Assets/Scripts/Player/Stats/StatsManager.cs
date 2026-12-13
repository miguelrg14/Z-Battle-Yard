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
    bool tabShown;  // The tab texts are only kept up to date while they can be seen

    void Awake() => GetReferences();
    void Start() => InitializeVariables();

    public void UpdateEndgameStats()
    {
        endRoundsSurvivedText.text = enemySpawner.Round.ToString();
        endPointsText.text = run.TotalPoints.ToString();
        endKillsText.text = run.Kills.ToString();
        endHeadshotsText.text = run.Headshots.ToString();
    }

    void RefreshTabIfShown()
    {
        if (tabShown)
            UpdateTabbingStats();
    }

    public void UpdateTabbingStats()
    {
        tabRoundsSurvivedText.text = enemySpawner.Round.ToString();
        tabPointsText.text = run.TotalPoints.ToString();
        tabKillsText.text = run.Kills.ToString();
        tabHeadshotsText.text = run.Headshots.ToString();
    }

    void ActivateStatsUI()  // See stats ingame when tabbing
    {
        tabShown = true;
        UpdateTabbingStats();
        hudCanvasGroup.alpha = 0;
        tabCanvasGroup.alpha = 1;
    }
    void DeactivateStatsUI()  // See stats ingame when tabbing
    {
        tabShown = false;
        hudCanvasGroup.alpha = 1;
        tabCanvasGroup.alpha = 0;
    }    

    void GetReferences()
    {
        playerInput = GameInput.For(this); // Initialize Player input to use new input system
        playerInput.OnFoot.SeeStats.performed += e => ActivateStatsUI();   // Hold to show stats
        playerInput.OnFoot.SeeStats.canceled += e => DeactivateStatsUI();   // Release to hide stats

        enemySpawner = SceneLookup.Find<EnemySpawner>(this);
        run = GameSession.FindRun(this);
        run.StatsChanged += RefreshTabIfShown;
        enemySpawner.RoundChanged += _ => RefreshTabIfShown();
    }

    void InitializeVariables()
    {
        tabCanvasGroup.alpha = 0;
    }

    void OnDestroy() => run.StatsChanged -= RefreshTabIfShown;
}
