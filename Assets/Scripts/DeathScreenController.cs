using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class DeathScreenController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private RectTransform sign;
    [SerializeField] private CanvasGroup signGroup;
    [SerializeField] private Button retryButton;
    [SerializeField] private Image flash;
    [SerializeField] private AudioSource crashSound;
    [SerializeField] private TextMeshProUGUI headlineText;
    [SerializeField] private TextMeshProUGUI reasonText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI bestText;

    private const float signY = 600f;     // directly above the car, measured from the middle of the screen
    private const float signMargin = 40f; // smallest distance to the upper edge of the screen

    private InputAction startAction;
    private InputSystemUIInputModule uiInput;
    private float signOffset; // how far the sign still is above its final position
    private bool ready = false; // input only counts once the sign hangs, so that a late swipe does not restart

    // obstacle: what the car crashed into, null if it ran out of fuel
    public void Show(int score, string obstacle)
    {
        bool crashed = obstacle != null;
        headlineText.text = crashed ? "TOTALSCHADEN" : "TANK LEER";
        reasonText.text = crashed ? "You hit a " + obstacle : "You ran out of fuel";
        scoreText.text = "SCORE " + score;
        bool newBest = global.SubmitScore(score);
        bestText.text = newBest ? "NEW BEST!" : "BEST " + global.GetBestScore();

        startAction = InputSystem.actions.FindAction("Start");
        uiInput = EventSystem.current.GetComponent<InputSystemUIInputModule>();
        signGroup.interactable = false;
        signGroup.blocksRaycasts = false;
        gameObject.SetActive(true);
        signOffset = GetHiddenOffset();
        PlaceSign();
        StartCoroutine(crashed ? Crash() : RunDry());
    }

    void Update()
    {
        PlaceSign();
        if (!ready)
            return;

        // No button is marked until the mouse is on one. Without a marked button, the first arrow key
        // or stick push marks Retry, and Enter or the gamepad button restarts right away.
        bool nothingSelected = EventSystem.current.currentSelectedGameObject == null;
        if (nothingSelected && uiInput.move.action.WasPressedThisFrame())
            retryButton.Select();

        if (startAction.WasPressedThisFrame() || (nothingSelected && uiInput.submit.action.WasPressedThisFrame()))
            Retry();
    }

    public void Retry()
    {
        global.StartGame();
    }

    public void Menu()
    {
        global.OpenMenu();
    }

    private IEnumerator Crash()
    {
        crashSound.volume = global.GetCarVolume();
        crashSound.Play();
        Camera.main.GetComponent<CameraController>().Shake(0.3f, 0.35f);
        StartCoroutine(Flash(0.35f, 0.15f)); // looks brighter than 35%, because Unity blends in linear color
        yield return new WaitForSeconds(0.4f);

        // falls down and bounces once
        float hiddenOffset = GetHiddenOffset();
        yield return MoveSign(0.35f, t => t < 0.65f
            ? hiddenOffset * (1f - Mathf.Pow(t / 0.65f, 2f))
            : 40f * Mathf.Sin((t - 0.65f) / 0.35f * Mathf.PI));
    }

    private IEnumerator RunDry()
    {
        yield return new WaitForSeconds(0.3f);

        float hiddenOffset = GetHiddenOffset();
        yield return MoveSign(0.6f, t => hiddenOffset * Mathf.SmoothStep(1f, 0f, t));
    }

    private IEnumerator MoveSign(float duration, System.Func<float, float> offsetAt)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            signOffset = offsetAt(elapsed / duration);
            yield return null;
        }

        signOffset = 0f;
        signGroup.interactable = true;
        signGroup.blocksRaycasts = true;
        ready = true;
    }

    private IEnumerator Flash(float alpha, float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            flash.color = new Color(1f, 1f, 1f, alpha * (1f - elapsed / duration));
            yield return null;
        }
        flash.color = Color.clear;
    }

    private void PlaceSign()
    {
        sign.anchoredPosition = new Vector2(0f, GetSignY() + signOffset);
    }

    // lower than usual if the window is too short
    private float GetSignY()
    {
        return Mathf.Min(signY, GetScreenHeight() / 2f - sign.rect.height / 2f - signMargin);
    }

    private float GetHiddenOffset()
    {
        return GetScreenHeight() / 2f + sign.rect.height / 2f - GetSignY();
    }

    private float GetScreenHeight()
    {
        return ((RectTransform) transform).rect.height;
    }
}
