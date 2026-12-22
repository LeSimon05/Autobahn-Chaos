using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonController : MonoBehaviour, IPointerUpHandler
{
    private float targetRotationX;
    private float rotationX;
    private RectTransform rectTransform;
    private Image image;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        image = GetComponent<Image>();
    }

    public void AnimateClick()
    {
        targetRotationX = -45f; 
    }

    public void AnimateRelease()
    {
        targetRotationX = 0f; 
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateRelease();
    }

    // The Animator sets the rotation in every frame, so the tilt has to be added after it
    void LateUpdate()
    {
        if (rotationX == targetRotationX && rotationX == 0f)
            return;

        rotationX = Mathf.Lerp(rotationX, targetRotationX, Time.deltaTime * 20f);
        if (Mathf.Abs(rotationX - targetRotationX) < 0.1f)
            rotationX = targetRotationX;
        rectTransform.localRotation *= Quaternion.Euler(rotationX, 0f, 0f);

        // a tilted pedal looks shorter, but the clickable area has to keep its height
        float height = rectTransform.rect.height;
        float tiltedHeight = height * Mathf.Cos(rotationX * Mathf.Deg2Rad);
        image.raycastPadding = new Vector4(0f, 0f, 0f, height - height * height / tiltedHeight);
    }
}
