using System.Collections;
using UnityEngine;

public class AudioController : MonoBehaviour
{
    private AudioSource audioSource;
    private float volume;
    private Coroutine volumeChangeCoroutine;
    [SerializeField] private bool loop;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        volume = audioSource.volume;
        Play();
    }

    public void Play()
    {
        if(audioSource.isPlaying) {
            return;
        }
        SetVolume(0f, 0f);
        audioSource.Play();
        SetVolume(1f, 1f);

        if(loop) {
            Invoke(nameof(Play), audioSource.clip.length);
        }
    }

    public void SetVolume(float volume, float duration) {
        this.volume = volume;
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
