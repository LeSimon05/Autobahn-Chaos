using System.Collections;
using UnityEngine;

public class AudioController : MonoBehaviour
{
    private AudioSource audioSource;
    private Coroutine volumeChangeCoroutine;
    [SerializeField] private bool loop;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        Play();
    }

    public void Play()
    {
        float cachedVolume = audioSource.volume;
        if(audioSource.isPlaying) {
            return;
        }
        SetVolume(0f, 0f);
        audioSource.Play();
        SetVolume(1f, cachedVolume);

        if(loop) {
            Invoke(nameof(Play), audioSource.clip.length);
        }
    }

    public void SetVolume(float volume, float duration) {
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
