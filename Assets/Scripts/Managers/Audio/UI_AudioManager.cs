using UnityEngine;

/// <summary>Menu sounds, called by the buttons' event triggers.</summary>
[RequireComponent(typeof(AudioSource))]
public class UI_AudioManager : MonoBehaviour
{
    AudioSource uiSource;

    [SerializeField] AudioClip buttonHover_Sound;
    [SerializeField] AudioClip buttonPress_Sound;
    [SerializeField] AudioClip enterMenu_Sound;

    void Awake() => uiSource = GetComponent<AudioSource>();

    public void Play_EnterMenu_Sound()   => uiSource.PlayOneShot(enterMenu_Sound);
    public void Play_ButtonHover_Sound() => uiSource.PlayOneShot(buttonHover_Sound);
    public void Play_ButtonPress_Sound() => uiSource.PlayOneShot(buttonPress_Sound);
}
