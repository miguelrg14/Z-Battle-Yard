using TMPro;
using UnityEngine;

/// <summary>
/// The round number and the countdown before the next wave. It listens to the scene's <see cref="EnemySpawner"/>, which
/// only tells it when a number changes: the texts are not rewritten every frame.
/// </summary>
public class WaveHUD : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI roundText;
    [Tooltip("Shown while a countdown runs, hidden when the wave starts")]
    [SerializeField] CanvasGroup countdownGroup;
    [SerializeField] TextMeshProUGUI countdownText;

    EnemySpawner spawner;

    void Awake()
    {
        spawner = SceneLookup.Find<EnemySpawner>(this);
        spawner.RoundChanged += ShowRound;
        spawner.CountdownChanged += ShowCountdown;
    }

    void Start() => ShowRound(spawner.Round);

    void OnDestroy()
    {
        if (spawner == null)
            return;
        spawner.RoundChanged -= ShowRound;
        spawner.CountdownChanged -= ShowCountdown;
    }

    void ShowRound(int round) => roundText.text = round.ToString();

    void ShowCountdown(int seconds)
    {
        countdownGroup.alpha = seconds > 0 ? 1f : 0f;
        if (seconds > 0)
            countdownText.text = seconds.ToString();
    }
}
