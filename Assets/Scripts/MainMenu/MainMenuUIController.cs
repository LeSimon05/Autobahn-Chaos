using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MainMenuUIController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private List<Animator> animators;
    [SerializeField] private RectTransform controls;
    [SerializeField] private RectTransform logoArea; // its origin is the middle of the visible logo
    [SerializeField] private Button startButton;
    [SerializeField] private AudioController backgroundMusic;
    [SerializeField] private SettingsMenuController settingsMenu;

    private const float startPedalTop = 486f;  // measured from the middle of the controls
    private const float logoHalfHeight = 289f; // without the transparent border
    private const float logoMargin = 16f;

    private InputAction startAction;
    private InputSystemUIInputModule uiInput;
    private bool settingsWereOpen = false;

    void Start()
    {
        startAction = InputSystem.actions.FindAction("Start");
        uiInput = EventSystem.current.GetComponent<InputSystemUIInputModule>();
        PlaceControls();

        // the music of the last visit is still playing if the player comes back from the game
        AudioController oldMusic = global.GetBackgroundMusic();
        if (oldMusic != null && oldMusic != backgroundMusic)
            Destroy(oldMusic.gameObject);

        DontDestroyOnLoad(backgroundMusic.gameObject);
        global.SetBackgroundMusic(backgroundMusic);
    }

    void Update()
    {
        // The key press that closes the settings must not start the game as well
        bool settingsOpen = settingsMenu.gameObject.activeSelf;
        bool ignoreInput = settingsOpen || settingsWereOpen;
        settingsWereOpen = settingsOpen;
        if (ignoreInput)
            return;

        // Like on the death screen: without a marked button, the first arrow key or stick push marks Start,
        // and Enter or the gamepad button starts right away.
        bool nothingSelected = EventSystem.current.currentSelectedGameObject == null;
        if (nothingSelected && uiInput.move.action.WasPressedThisFrame())
            startButton.Select();

        if (startAction.WasPressedThisFrame() || (nothingSelected && uiInput.submit.action.WasPressedThisFrame()))
            global.StartGame();
    }

    // called by Unity when the canvas changes its size
    void OnRectTransformDimensionsChange()
    {
        PlaceControls();
    }

    private void PlaceControls()
    {
        controls.anchoredPosition = new Vector2(0, -GetComponent<RectTransform>().rect.height / 2 + 540);

        // on a short screen the logo would cover the start pedal and stick out at the top
        float space = logoArea.anchoredPosition.y - (controls.anchoredPosition.y + startPedalTop) - logoMargin;
        logoArea.localScale = Vector3.one * Mathf.Clamp(space / logoHalfHeight, 0.4f, 1f);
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
