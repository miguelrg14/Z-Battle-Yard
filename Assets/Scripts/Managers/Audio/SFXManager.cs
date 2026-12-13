using UnityEngine;

/// <summary>
/// Sound effects of the game scene. 2D sounds play on this object's AudioSource; sounds in the world play on a pool
/// of 3D voices routed to the same mixer group.
///
/// World sounds used AudioSource.PlayClipAtPoint, which creates and destroys a GameObject per sound (one or two per
/// bullet impact) and plays it outside the mixer, so the SFX volume had to be read from the mixer and applied by hand.
/// The voices go through the SFX group like every other effect.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SFXManager : MonoBehaviour
{
    [Tooltip("World sounds that can play at once. When all are busy, the oldest one is cut.")]
    [SerializeField] [Range(4, 64)] int voices = 16;

    AudioSource sfxSource;
    AudioSource[] pool;
    int next;

    void Awake()
    {
        sfxSource = GetComponent<AudioSource>();
        BuildPool();
    }

    /// <summary>The SFX manager of <paramref name="caller"/>'s scene, or null outside the game scene. Look it up once.</summary>
    public static SFXManager For(Component caller) => SceneLookup.Find<SFXManager>(caller);

    /// <summary>A 2D sound: interface, player feedback.</summary>
    public void PlaySound(AudioClip clip)
    {
        if (clip != null)
            sfxSource.PlayOneShot(clip);
    }

    /// <summary>A sound at a point in the world.</summary>
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null)
            return;

        AudioSource voice = NextVoice();
        voice.transform.position = position;
        voice.clip = clip;
        voice.volume = volume;
        voice.Play();
    }

    AudioSource NextVoice()
    {
        // A free voice, starting after the last one used; when none is free, the one after it (the oldest)
        for (int i = 0; i < pool.Length; i++)
        {
            int index = (next + i) % pool.Length;
            if (!pool[index].isPlaying)
            {
                next = index + 1;
                return pool[index];
            }
        }
        AudioSource oldest = pool[next % pool.Length];
        next++;
        return oldest;
    }

    void BuildPool()
    {
        pool = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            var voiceObject = new GameObject("SFX Voice " + i);
            voiceObject.transform.SetParent(transform, false);

            AudioSource voice = voiceObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
            voice.spatialBlend = 1f;                                // Same 3D settings PlayClipAtPoint used
            voice.rolloffMode = AudioRolloffMode.Logarithmic;
            voice.minDistance = 1f;
            voice.maxDistance = 500f;
            pool[i] = voice;
        }
    }
}
