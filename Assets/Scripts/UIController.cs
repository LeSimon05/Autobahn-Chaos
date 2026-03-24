using TMPro;
using Unity.Burst.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;

public class UIController : MonoBehaviour
{
    [SerializeField] private bool debugMode = false;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI fuelText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image healthBar;
    [SerializeField] private Image fuelBar;
    [SerializeField] private GameObject scoreUI;
    private ScoreUIController scoreUIController;
    private float smoothTime = 0.2f;
    private float targetHealthY;
    private float targetFuelY;
    private float healthVelocity;
    private float fuelVelocity;

    void Start()
    {
        scoreText.text = "0";
        scoreUIController = scoreUI.GetComponent<ScoreUIController>();
        if (debugMode)
        {
            healthText.gameObject.SetActive(true);
            fuelText.gameObject.SetActive(true);
            scoreText.gameObject.SetActive(true);
        }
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
    }

    public void UpdateFuel(int fuel) {
        fuelText.text = "Fuel: <br>" + fuel;
        targetFuelY = Mathf.Lerp(-455, 0, Mathf.Clamp01(fuel / 100f));
    }

    public void IncreaseScore() {
        int score = int.Parse(scoreText.text) + 1;
        scoreText.text = score.ToString();
        scoreUIController.UpdateScore(score);
    }
}
