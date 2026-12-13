using TMPro;
using UnityEngine;

/// <summary>The grenades the player carries. It listens to the scene's <see cref="GrenadeLogic"/>.</summary>
public class GrenadeCountHUD : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI countText;

    GrenadeLogic grenades;

    void Awake()
    {
        grenades = SceneLookup.Find<GrenadeLogic>(this);
        grenades.GrenadesChanged += Show;
    }

    void Start() => Show(grenades.Grenades);

    void OnDestroy()
    {
        if (grenades != null)
            grenades.GrenadesChanged -= Show;
    }

    void Show(int count) => countText.text = count.ToString();
}
