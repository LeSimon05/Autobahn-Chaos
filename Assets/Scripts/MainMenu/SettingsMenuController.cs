using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenuController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private AudioController backgroundMusic;
    [SerializeField] private AudioSource carPreview;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TextMeshProUGUI musicText;
    [SerializeField] private Slider carSlider;
    [SerializeField] private TextMeshProUGUI carText;

    public void Open()
    {
        musicSlider.SetValueWithoutNotify(global.GetMusicVolume());
        carSlider.SetValueWithoutNotify(global.GetCarVolume());
        UpdateTexts();
        gameObject.SetActive(true);

        // otherwise the keyboard would still control the pedals behind this menu
        EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
    }

    public void Close()
    {
        global.SaveVolumes();
        gameObject.SetActive(false);

        // the invisible back button would stay selected and swallow every key press
        EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnMusicVolumeChanged(float volume)
    {
        global.SetMusicVolume(volume);
        backgroundMusic.SetVolume(volume, 0f);
        UpdateTexts();
    }

    public void OnCarVolumeChanged(float volume)
    {
        global.SetCarVolume(volume);
        UpdateTexts();

        // the engine only runs ingame, so play it for a moment to make the volume audible
        carPreview.volume = volume;
        if (!carPreview.isPlaying)
            carPreview.Play();
        CancelInvoke(nameof(StopCarPreview));
        Invoke(nameof(StopCarPreview), 1f);
    }

    private void StopCarPreview()
    {
        carPreview.Stop();
    }

    private void UpdateTexts()
    {
        musicText.text = Mathf.RoundToInt(global.GetMusicVolume() * 100) + "%";
        carText.text = Mathf.RoundToInt(global.GetCarVolume() * 100) + "%";
    }
}
