using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MainMenuUIController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private List<Animator> animators;
    [SerializeField] private RectTransform controls;
    [SerializeField] private AudioController backgroundMusic;
    [SerializeField] private SettingsMenuController settingsMenu;

    void Start()
    {
        PlaceControls();

        // the music of the last visit is still playing if the player comes back from the game
        AudioController oldMusic = global.GetBackgroundMusic();
        if (oldMusic != null && oldMusic != backgroundMusic)
            Destroy(oldMusic.gameObject);

        DontDestroyOnLoad(backgroundMusic.gameObject);
        global.SetBackgroundMusic(backgroundMusic);
    }

    // called by Unity when the canvas changes its size
    void OnRectTransformDimensionsChange()
    {
        PlaceControls();
    }

    private void PlaceControls()
    {
        controls.anchoredPosition = new Vector2(0, -GetComponent<RectTransform>().rect.height / 2 + 540);
    }

    public void OnButtonClick(GameObject button) {
        if (button.CompareTag("Start Button"))
        {
            global.StartGame();
        } 
        else if (button.CompareTag("Settings Button"))
        {
            settingsMenu.Open();
        }
    }

    public Animator GetNextAnimator()
    {
        Animator nextAnimator = animators.FirstOrDefault();
        animators.Remove(nextAnimator);
        return nextAnimator;
    }
}
