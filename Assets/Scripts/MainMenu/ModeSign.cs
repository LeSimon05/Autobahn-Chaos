using TMPro;
using UnityEngine;

// Shows the selected game mode in the menu, every click selects the next one
public class ModeSign : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private TextMeshProUGUI headerText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private Animator animator;

    // same order as in GameMode
    private static readonly string[] names = { "CLASSIC", "KEIN\nTEMPOLIMIT", "VOLLGAS" };
    private static readonly string[] infos = { "STEADY SPEED", "GETS FASTER", "ONE HIT ENDS IT" };

    void Start()
    {
        UpdateTexts();
    }

    public void ShowNextMode()
    {
        global.SelectNextMode();
        animator.SetTrigger("Flip");
    }

    // called by the clip "Sign Flip" at the moment when only the edge of the sign is visible
    public void UpdateTexts()
    {
        int mode = (int) global.GetMode();
        headerText.text = "MODE " + (mode + 1) + "/" + names.Length;
        nameText.text = names[mode];
        infoText.text = infos[mode];
    }
}
