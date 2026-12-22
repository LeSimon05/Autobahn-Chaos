using System.Collections;
using UnityEngine;

public class AudioController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    private AudioSource audioSource;
    private Coroutine volumeChangeCoroutine;
    [SerializeField] private bool loop;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        audioSource.volume = global.GetMusicVolume();
        Play();
    }

    public void Play()
    {
        float cachedVolume = audioSource.volume;
        SetVolume(0f, 0f);
        audioSource.Play();
        SetVolume(cachedVolume, 1f);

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
