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
    [SerializeField] private Image healthBar;
    [SerializeField] private Animator healthIconAnimator;
    [SerializeField] private Image fuelBar;
    [SerializeField] private Animator fuelIconAnimator;
    [SerializeField] private GameObject scoreUI;
    [SerializeField] private GameObject speedUnit;
    [SerializeField] private DeathScreenController deathScreen;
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
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, newY);
    }

    public void UpdateHealth(int health) {
        healthText.text = "Health: <br>" + health;
        targetHealthY = Mathf.Lerp(-455, 0, Mathf.Clamp01(health / 100f));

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
        targetFuelY = Mathf.Lerp(-455, 0, Mathf.Clamp01(fuel / 100f));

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

    // obstacle: what the car crashed into, null if it ran out of fuel
    public void ShowDeathScreen(string obstacle) {
        deathScreen.Show(int.Parse(scoreText.text), obstacle);
    }

    public void IncreaseScore() {
        int score = int.Parse(scoreText.text) + 1;
        scoreText.text = score.ToString();
        scoreUIController.UpdateScore(score);
    }
}
