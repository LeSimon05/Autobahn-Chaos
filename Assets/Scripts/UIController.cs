using TMPro;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI fuelText;

    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void UpdateHealth(int health) {
        healthText.text = "Health: <br>" + health;
    }

    public void UpdateFuel(int fuel) {
        fuelText.text = "Fuel: <br>" + fuel;
    }
}
