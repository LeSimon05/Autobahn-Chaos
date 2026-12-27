using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [SerializeField] private bool debugMode = false;
    [SerializeField] private GlobalSettings global;
    [SerializeField] private GameObject cluster;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI fuelText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image healthBar; // shows the speed if the first hit ends the run
    [SerializeField] private Image foreground;
    [SerializeField] private Sprite speedForeground;
    [SerializeField] private RectTransform bestMark;
    [SerializeField] private Animator healthIconAnimator;
    [SerializeField] private Image fuelBar;
    [SerializeField] private Animator fuelIconAnimator;
    [SerializeField] private Animator fuelBarAnimator;
    [SerializeField] private GameObject scoreUI;
    [SerializeField] private GameObject speedUnit;
    [SerializeField] private DeathScreenController deathScreen;
    public const int speedBarEnd = 330; // drawn into speedForeground, just like the start speed at the lower end
    private ScoreUIController scoreUIController;
    private float smoothTime = 0.2f;
    private float targetHealthY;
    private float targetFuelY;
    private float healthVelocity;
    private float fuelVelocity;
    private bool fuelIconPulsing = false;
    private bool healthIconPulsing = false;

    void Start()
    {
        scoreText.text = global.GetStartScore().ToString();
        scoreUIController = scoreUI.GetComponent<ScoreUIController>();
        scoreUIController.UpdateScore(global.GetStartScore());
        speedUnit.SetActive(global.HasNoSpeedLimit());
        if (global.EndsWithFirstHit())
            ShowSpeedBar();
        if (debugMode)
        {
            healthText.gameObject.SetActive(true);
            fuelText.gameObject.SetActive(true);
            scoreText.gameObject.SetActive(true);
        }

        PlaceCluster();
        if (global.GetBackgroundMusic() != null)
        {
            global.GetBackgroundMusic().SetVolume(0.1f * global.GetMusicVolume(), 1f);
        }
    }

    private void ShowSpeedBar()
    {
        foreground.sprite = speedForeground;

        // set at once, otherwise the full bar of the scene would drop at the start
        targetHealthY = GetBarY(GetSpeedLevel(global.GetStartScore()));
        SetY(healthBar.rectTransform, targetHealthY);

        // the best speed before this run, so a new best visibly passes the mark
        bestMark.gameObject.SetActive(global.GetBestScore() > global.GetStartScore());
        float level = GetSpeedLevel(global.GetBestScore());
        bestMark.anchoredPosition = new Vector2(GetWindowX(level), GetBarY(level));
    }

    private float GetSpeedLevel(int kmh)
    {
        return Mathf.InverseLerp(global.GetStartScore(), speedBarEnd, kmh);
    }

    // The window of the bar in speedForeground is bent. The mark follows its middle, so that the frame leaves
    // about the same width of all three colors.
    private static float GetWindowX(float level)
    {
        const float bend = 0.69f;
        float x = level < bend ? Mathf.Lerp(-248, -397, level / bend) : Mathf.Lerp(-397, -269, (level - bend) / (1 - bend));
        return Mathf.Max(x, -392); // the bend has no sharp corner
    }

    // called by Unity when the canvas changes its size
    void OnRectTransformDimensionsChange()
    {
        PlaceCluster();
    }

    private void PlaceCluster()
    {
        cluster.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -GetComponent<RectTransform>().rect.height / 2 + 270);
    }

    void Update()
    {
        setYSmoothly(healthBar.rectTransform, targetHealthY, ref healthVelocity);
        setYSmoothly(fuelBar.rectTransform, targetFuelY, ref fuelVelocity);
    }

    void setYSmoothly(RectTransform rect, float targetY, ref float velocity) {
        float currentY = rect.anchoredPosition.y;
        float newY = Mathf.SmoothDamp(currentY, targetY, ref velocity, smoothTime);
        SetY(rect, newY);
    }

    private static void SetY(RectTransform rect, float y)
    {
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    // level: 0 empty, 1 full
    private static float GetBarY(float level)
    {
        return Mathf.Lerp(-455, 0, level);
    }

    public void UpdateHealth(int health) {
        healthText.text = "Health: <br>" + health;
        if (!global.EndsWithFirstHit())
            targetHealthY = GetBarY(health / 100f);

        if (health <= 25 && !healthIconPulsing)
        {
            healthIconAnimator.SetTrigger("StartPulse");
            healthIconPulsing = true;
        }
        else if (health > 25 && healthIconPulsing)
        {
            healthIconAnimator.SetTrigger("StopPulse");
            healthIconPulsing = false;
        }
    }

    public void UpdateFuel(int fuel) {
        fuelText.text = "Fuel: <br>" + fuel;
        targetFuelY = GetBarY(fuel / 100f);

        if (fuel <= 25 && !fuelIconPulsing)
        {
            fuelIconAnimator.SetTrigger("StartPulse");
            fuelIconPulsing = true;
        }
        else if (fuel > 25 && fuelIconPulsing)
        {
            fuelIconAnimator.SetTrigger("StopPulse");
            fuelIconPulsing = false;
        }
    }

    // the emergency lane costs a lot of fuel: the bar turns orange and burns down
    public void ShowFuelBurning(bool burning)
    {
        fuelBarAnimator.SetBool("burning", burning);
    }

    // obstacle: what the car crashed into, null if it ran out of fuel
    public void ShowDeathScreen(string obstacle) {
        deathScreen.Show(int.Parse(scoreText.text), obstacle);
    }

    public void IncreaseScore() {
        int score = int.Parse(scoreText.text) + 1;
        scoreText.text = score.ToString();
        scoreUIController.UpdateScore(score);
        if (global.EndsWithFirstHit())
            targetHealthY = GetBarY(GetSpeedLevel(score)); // stays where it is after the crash, because no more waves count
    }
}
