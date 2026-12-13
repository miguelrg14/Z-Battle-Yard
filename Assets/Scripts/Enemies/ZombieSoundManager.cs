using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZombieSoundManager : MonoBehaviour
{
    AudioSource zombieAudioSource;
    ZombieStats stats;

    [Header("Audio Clips")]
    [SerializeField] AudioClip[] walkingClips;
    [SerializeField] AudioClip[] attackClips;
    [Header("Parameters")]
    [SerializeField] float waitTime = 3;

    float timer;

    void Awake()
    {
        zombieAudioSource = GetComponent<AudioSource>();
        stats = GetComponent<ZombieStats>();
    }

    void Update()
    {
        if (stats.IsDead())
        {
            zombieAudioSource.Stop();
            return;
        }

        WalkEffects_Timer();
        if (timer <= 0)
        {
            PlayRandom(walkingClips);
            timer = waitTime;
        }
    }
    public void PlayAttackEffect()
    {
        // Used to pick from walkingClips with the attackClips length (wrong clips, or an exception if attackClips was longer)
        zombieAudioSource.Stop();
        PlayRandom(attackClips);
    }

    void PlayRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return;
        // Random.Range(int, int) excludes the maximum, so "Length - 1" never played the last clip
        zombieAudioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }

    void WalkEffects_Timer()
    {
        timer -= Time.deltaTime;
    }
}
