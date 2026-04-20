using System.Collections;
using UnityEngine;

public class ButtonController : MonoBehaviour
{
    private float targetRotationX;
    private Coroutine currentRotationCoroutine;

    public void AnimateClick()
    {
        targetRotationX = -45f; 
        StartAnimation();
    }

    public void AnimateRelease()
    {
        targetRotationX = 0f; 
        StartAnimation();
    }

    private void StartAnimation()
    {   
        if (currentRotationCoroutine != null)
        {
            StopCoroutine(currentRotationCoroutine);
        }
        currentRotationCoroutine = StartCoroutine(RotateBack());  
    }

    private IEnumerator RotateBack()
    {
        while (Mathf.Abs(transform.rotation.eulerAngles.x - targetRotationX) > 0.1f)
        {
            float newX = Mathf.LerpAngle(transform.rotation.eulerAngles.x, targetRotationX, Time.deltaTime * 20f);
            transform.rotation = Quaternion.Euler(newX, transform.rotation.eulerAngles.y, transform.rotation.eulerAngles.z);
            yield return null;
        }
        transform.rotation = Quaternion.Euler(targetRotationX, transform.rotation.eulerAngles.y, transform.rotation.eulerAngles.z);
        currentRotationCoroutine = null;
    }
}
