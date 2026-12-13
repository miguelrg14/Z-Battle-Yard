using TMPro;
using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// The player's money: what each action pays, buying, and the money on the HUD. The money itself lives in the match's
/// <see cref="RunState"/>, so it starts from zero every match and power-ups such as Double Points apply to it.
/// </summary>
public class Score : MonoBehaviour
{
    [SerializeField] bool giveMaxCash;
    [SerializeField] bool giveInitialCash = true;

    [SerializeField] int initialCash = 500;
    public int scoreAmountNukePowerUp = 500;
    public int scoreAmountOnHit = 10;
    public int scoreAmountOnHeadHit = 20;
    public int scoreAmountOnKill = 100;

    [SerializeField] TextMeshProUGUI scoreText;

    [SerializeField] AudioClip buyClip;
    SFXManager sfx;

    RunState run;

    public int Money => run.Money;

    void Awake()
    {
        run = GameSession.FindRun(this);
        run.MoneyChanged += ShowMoney;
        sfx = SFXManager.For(this);
    }

    void OnDestroy() => run.MoneyChanged -= ShowMoney;

    void Start()
    {
        // Extra money added at the beginning (debug option and starting cash)
        int startingMoney = 0;
        if (giveMaxCash)        startingMoney += 100000;
        if (giveInitialCash)    startingMoney += initialCash;
        run.SetMoney(run.Money + startingMoney);
        ShowMoney(run.Money);
    }

    void ShowMoney(int money) => scoreText.text = money.ToString();

    public void AddKillToScore()
    {
        run.Earn(scoreAmountOnKill);
        run.AddKill();
    }
    public void AddNukeToScore()    => run.Earn(scoreAmountNukePowerUp);
    public void AddHitToScore()     => run.Earn(scoreAmountOnHit);
    public void AddHeadHitToScore()
    {
        run.Earn(scoreAmountOnHeadHit);
        run.AddHeadshot();
    }

    /// <summary>Earns <paramref name="pointsToAdd"/>, doubled while Double Points lasts.</summary>
    public void AddScore(int pointsToAdd) => run.Earn(pointsToAdd);

    public bool CanAfford(int price) => run.CanAfford(price);

    /// <summary>Pays <paramref name="price"/> if the player has the money, with the buy sound. False if not.</summary>
    public bool Spend(int price)
    {
        if (!run.TrySpend(price))
            return false;
        if (sfx != null) sfx.PlaySound(buyClip);
        return true;
    }
}
