using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI fuelText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image healthBar;
    [SerializeField] private Image fuelBar;

    void Start()
    {
        scoreText.text = "0";
    }

    public void UpdateHealth(int health) {
        healthText.text = "Health: <br>" + health;
        RectTransform healthRect = healthBar.rectTransform;
        healthRect.anchoredPosition = new Vector3(healthRect.anchoredPosition.x, -455f + health / 100f * 455f);
    }

    public void UpdateFuel(int fuel) {
        fuelText.text = "Fuel: <br>" + fuel;
        RectTransform fuelRect = fuelBar.rectTransform;
        fuelRect.anchoredPosition = new Vector3(fuelRect.anchoredPosition.x, -455f + fuel / 100f * 455f);
        print(-455f + fuel / 100f * 455f);
    }

    public void IncreaseScore() {
        int score = int.Parse(scoreText.text) + 1;
        scoreText.text = score.ToString();
    }
}
