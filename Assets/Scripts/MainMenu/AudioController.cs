using System.Collections;
using UnityEngine;

public class AudioController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    private AudioSource audioSource;
    private Coroutine volumeChangeCoroutine;
    [SerializeField] private bool loop;
    private float targetVolume;
    private float lastTime;
    private bool wasPlaying;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        targetVolume = global.GetMusicVolume();
        Play();
    }

    void Update()
    {
        if (audioSource.isPlaying)
        {
            wasPlaying = true;
            lastTime = audioSource.time;
            return;
        }

        if (!wasPlaying)
            return;

        wasPlaying = false;
        bool finished = lastTime > audioSource.clip.length - 1f;
        if (!finished)
        {
            // Unity stops all sounds when the audio device changes (e.g. headphones unplugged)
            Play();
            audioSource.time = lastTime;
        }
        else if (loop)
        {
            Play();
        }
    }

    public void Play()
    {
        audioSource.volume = 0f;
        audioSource.Play();
        SetVolume(targetVolume, 1f);
    }

    public void SetVolume(float volume, float duration) {
        targetVolume = volume;
        if (volumeChangeCoroutine != null) {
            StopCoroutine(volumeChangeCoroutine);
        }
        volumeChangeCoroutine = StartCoroutine(AdjustVolume(audioSource, volume, duration, volumeChangeCoroutine));
    }

    public static IEnumerator AdjustVolume(AudioSource source, float targetVolume, float duration, Coroutine coroutine) {
        float startVolume = source.volume;
        float elapsed = 0f;

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            yield return null;
        }

        source.volume = targetVolume;
        if (coroutine != null)
            coroutine = null;
    }
}
