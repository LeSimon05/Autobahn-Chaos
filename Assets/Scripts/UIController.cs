using TMPro;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI fuelText;
    [SerializeField] private TextMeshProUGUI scoreText;

    void Start()
    {
        scoreText.text = "0";
    }

    public void UpdateHealth(int health) {
        healthText.text = "Health: <br>" + health;
    }

    public void UpdateFuel(int fuel) {
        fuelText.text = "Fuel: <br>" + fuel;
    }

    public void IncreaseScore() {
        int score = int.Parse(scoreText.text) + 1;
        scoreText.text = score.ToString();
    }
}
