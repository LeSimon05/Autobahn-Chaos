using System;
using UnityEngine;

public class MainMenuUIController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;

    public void OnButtonClick(GameObject button) {
        if (button.CompareTag("Start Button"))
        {
            global.StartGame();
        } 
        else if (button.CompareTag("Exit Button"))
        {
            Application.Quit();
        }
    }
}
