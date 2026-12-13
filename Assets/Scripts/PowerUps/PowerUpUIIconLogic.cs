using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ZBattleYard.Core;

/// <summary>Icon of a running power-up. It blinks faster and faster as the power-up runs out.</summary>
public class PowerUpUIIconLogic : MonoBehaviour
{
    [SerializeField] PowerUp powerUp;

    [SerializeField] float slowBlinkTimer = 1;
    [SerializeField] float fastBlinkTimer = 0.5f;
    [SerializeField] float superFastBlinkTimer = 0.2f;
    [SerializeField] float ultraFastBlinkTimer = 0.1f;

    Image image;
    RunState run;
    bool blinking;

    public PowerUp PowerUp => powerUp;

    void Awake()
    {
        image = GetComponent<Image>();
        image.sprite = powerUp.icon;
    }

    public void Show(RunState run)
    {
        this.run = run;
        gameObject.SetActive(true);
        StopAllCoroutines();
        blinking = false;
        SetAlpha(1f);
    }

    public void Hide()
    {
        StopAllCoroutines();
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (run == null || blinking)
            return;

        float interval = BlinkInterval(run.TimeLeft(powerUp, Time.time));
        if (interval > 0f)
            StartCoroutine(Blink(interval));
        else
            SetAlpha(1f);   // A pickup renewed the time: back to steady
    }

    /// <summary>Seconds between blinks for the time left, or 0 while there is plenty of time.</summary>
    float BlinkInterval(float timeLeft)
    {
        float duration = powerUp.duration;
        if (timeLeft <= duration / 9f)  return ultraFastBlinkTimer;
        if (timeLeft <= duration / 6f)  return superFastBlinkTimer;
        if (timeLeft <= duration / 3f)  return fastBlinkTimer;
        if (timeLeft <= duration / 2f)  return slowBlinkTimer;
        return 0f;
    }

    IEnumerator Blink(float interval)
    {
        blinking = true;
        SetAlpha(0f);
        yield return new WaitForSeconds(interval);
        SetAlpha(1f);
        yield return new WaitForSeconds(interval);
        blinking = false;
    }

    void SetAlpha(float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}
