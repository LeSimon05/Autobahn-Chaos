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
        controls.anchoredPosition = new Vector2(0, -GetComponent<RectTransform>().rect.height / 2 + 540);
        DontDestroyOnLoad(backgroundMusic.gameObject);
        global.SetBackgroundMusic(backgroundMusic);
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
