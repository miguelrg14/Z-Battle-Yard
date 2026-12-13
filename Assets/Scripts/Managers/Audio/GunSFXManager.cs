using UnityEngine;

/// <summary>Plays the shots of the player's weapons on their own AudioSource (and mixer group).</summary>
[RequireComponent(typeof(AudioSource))]
public class GunSFXManager : MonoBehaviour
{
    AudioSource sfxSource;

    void Awake() => sfxSource = GetComponent<AudioSource>();

    public void PlayGunSound(AudioClip clip)
    {
        if (clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
