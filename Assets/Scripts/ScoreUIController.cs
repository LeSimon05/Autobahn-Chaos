using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScoreUIController : MonoBehaviour
{
    [SerializeField] private Sprite[] digitSprites;

    private List<GameObject> digitObjects;

    void Start()
    {
        digitObjects = new List<GameObject>();
        UpdateScore(0);
    }

    public void UpdateScore(int score)
    {
        foreach(GameObject digitObj in digitObjects)
        {
            Destroy(digitObj);
        }

        string scoreStr = score.ToString();
        for (int i = 0; i < scoreStr.Length; i++)
        {
            int digit = scoreStr[i] - '0';
            Image newDigit = CreateDigit(digit, i);
            SetPosition(newDigit, i, scoreStr.Length);

            digitObjects.Add(newDigit.gameObject);
        }
    }

    Image CreateDigit(int digit, int index)
    {
        GameObject newDigit = new GameObject("Digit" + index);
        newDigit.transform.SetParent(transform, false);

        Image image = newDigit.AddComponent<Image>();
        image.sprite = digitSprites[digit];
        image.rectTransform.anchoredPosition = Vector2.zero;
        image.rectTransform.sizeDelta = new Vector2(60, 100);

        return image;
    }

    void SetPosition(Image digit, int index, int totalDigits)
    {
        float totalWidth = totalDigits * 60 + (totalDigits - 1) * 20;
        float startX = -totalWidth / 2 + 30;
        digit.rectTransform.anchoredPosition = new Vector2(startX + index * 60 + index * 20, 0);
    }
}
