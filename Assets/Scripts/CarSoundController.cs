using System.Collections;
using UnityEngine;

public class CarSoundController : MonoBehaviour
{
    [SerializeField] private bool debugMode = false;
    [SerializeField] private GlobalSettings global;
    private AudioSource audioSource;
    private Coroutine pitchChangeCoroutine;
    private float targetPitch;
    private int currentGear;
    private int nextGearToDownshiftAt;
    private int howManyTimesToDownshift;
    private bool downShifting = false;
    private readonly float downshiftPitch = 1.5f;
    private readonly float afterDownshiftPitch = 2.5f;
    private readonly float upshiftPitch = 3f;
    private readonly float afterUpshiftPitch = 2.0f;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
        currentGear = 1;
        nextGearToDownshiftAt = Random.Range(4,8);
        howManyTimesToDownshift = Random.Range(1, nextGearToDownshiftAt - 1);
        CheckState();
    }

    private void CheckState()
    {
        if(!global.IsRunning()) {
            return;
        }
        LogToConsole($"Current Gear: {currentGear}, Next Gear to Downshift At: {nextGearToDownshiftAt}, How Many Times to Downshift: {howManyTimesToDownshift}");

        if (downShifting)
        {
            if (audioSource.pitch <= downshiftPitch) 
            {
                LogToConsole("downshifting");
                howManyTimesToDownshift--;
                if (howManyTimesToDownshift <= 0)
                {
                    nextGearToDownshiftAt = Random.Range(4,8);
                    howManyTimesToDownshift = Random.Range(1, nextGearToDownshiftAt - 1);
                    downShifting = false;
                }
                Downshift();
            }
            else if (howManyTimesToDownshift > 0)
            {
                LogToConsole("revving down");
                RevTo(downshiftPitch);
            }
            else
            {
                LogToConsole("Else block");
            }
        }
        else
        {
            if(audioSource.pitch >= upshiftPitch) 
            {
                LogToConsole("upshifting");
                Upshift();
            }
            else if (currentGear < nextGearToDownshiftAt)
            {
                LogToConsole("revving up");
                RevTo(upshiftPitch, GetRevvingTime());
            } 
            else
            {
                LogToConsole("ready to downshift, revving to random pitch first");
                downShifting = true;
                RevTo(Random.Range(audioSource.pitch, upshiftPitch - 0.1f), GetRevvingTime());
            }
        }
    }

    private void Upshift()
    {
        currentGear++;
        RevTo(afterUpshiftPitch, 0.2f);
    }

    private void Downshift()
    {
        currentGear--;
        RevTo(afterDownshiftPitch, 0.2f);
    }

    private void RevTo(float pitch, float duration = 2f)
    {
        targetPitch = pitch;
        while (pitchChangeCoroutine != null)
        {
            StopCoroutine(pitchChangeCoroutine);
        }
        pitchChangeCoroutine = StartCoroutine(SmoothPitchChange(targetPitch, duration));
    }

    private IEnumerator SmoothPitchChange(float targetPitch, float duration)
    {
        if(!global.IsRunning()){
            yield break;
        }

        float startPitch = audioSource.pitch;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            audioSource.pitch = Mathf.Lerp(startPitch, targetPitch, elapsed / duration);
            yield return null;
        }

        audioSource.pitch = targetPitch;
        pitchChangeCoroutine = null;
        CheckState();
    }

    private float GetRevvingTime()
    {
        return 2f + 5f * (currentGear/8f);
    }

    private void LogToConsole(object message)
    {
        if (debugMode)
        {
            Debug.Log(message);
        }
    }
}
