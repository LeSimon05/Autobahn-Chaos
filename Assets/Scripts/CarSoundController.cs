using System.Collections;
using UnityEngine;

public class CarSoundController : MonoBehaviour
{
    [SerializeField] private bool debugMode = false;
    [SerializeField] private GlobalSettings global;
    [SerializeField] private AudioClip vollgasLoop; // seamless and with steady revs, twice as fast as the idle sound
    [SerializeField] private Animator bodyAnimator; // while it plays a hit, the tires have no grip
    private readonly float crossfadeDuration = 0.25f;
    private float volume;
    private AudioSource activeAudioSource;
    private AudioSource inactiveAudioSource;
    private Coroutine pitchChangeCoroutine;
    private float targetPitch;
    private float revs; // pitch of the engine as long as the tires have grip
    private int currentGear;
    private int nextGearToDownshiftAt;
    private int howManyTimesToDownshift;
    private bool downShifting = false;
    private bool braking = false;
    private bool stopped = false;
    private readonly float downshiftPitch = 1.5f;
    private readonly float afterDownshiftPitch = 2.5f;
    private readonly float upshiftPitch = 3f;
    private readonly float afterUpshiftPitch = 2.0f;
    private const float redlinePitch = 3f; // wheels spin, also the highest pitch that Unity allows
    private const float lockedPitch = 1f; // wheels lock, far below the 1.5 of normal braking
    private bool slipping;
    private float slip; // 0 with full grip, 1 without any
    private float slipPitch;
    // Vollgas only: km/h at the end of 4th to 8th gear. Every gear is 8 km/h longer than the one before,
    // because the car also gains speed faster. So the time between two upshifts stays about the same.
    private static readonly int[] gearEnds = { 170, 198, 234, 278, UIController.speedBarEnd };
    private const int firstGear = 4;
    private const float vollgasLowestPitch = 1.5f; // start of 4th gear
    private const float vollgasHighestPitch = 2.25f; // end of every gear, Unity allows up to 3
    private const float fadeInDuration = 1f;
    private bool followsSpeed;
    private float smoothKmh;
    private float kmhVelocity;

    void Awake()
    {
        SetAudioSources();
        volume = global.GetCarVolume();
        revs = activeAudioSource.pitch;
        followsSpeed = global.GetMode() == GameMode.Vollgas;
        activeAudioSource.volume = followsSpeed ? 0f : volume; // Vollgas starts at high revs, so it fades in
    }

    void Start()
    {
        if (followsSpeed)
        {
            smoothKmh = global.GetStartScore(); // the speed can still be the one of the last run here
            currentGear = firstGear;
            revs = vollgasLowestPitch;
            activeAudioSource.clip = vollgasLoop;
            activeAudioSource.Play();
            return;
        }

        SetShiftSettings();
        CheckState();
    }

    private void SetAudioSources() {
        activeAudioSource = gameObject.GetComponents<AudioSource>()[0];
        inactiveAudioSource = gameObject.GetComponents<AudioSource>()[1];
    }

    private void SetShiftSettings() {
        currentGear = 1;
        nextGearToDownshiftAt = Random.Range(4,8);
        howManyTimesToDownshift = Random.Range(1, nextGearToDownshiftAt - 1);
    }

    void Update()
    {
        if (stopped)
            return;

        if (!global.IsRunning())
        {
            stopped = true;
            StopAllCoroutines(); // rev changes and crossfades
            StartCoroutine(FadeOutAndStop());
            return;
        }

        // Unity stops all sounds when the audio device changes (e.g. headphones unplugged)
        if (!activeAudioSource.isPlaying)
            activeAudioSource.Play();

        if (followsSpeed)
        {
            FollowSpeed();
            FadeIn();
        }
        else
            FadeInFadeOut();
    }

    // after the coroutines and the Animator, so it knows the revs and the hit of this frame
    void LateUpdate()
    {
        if (stopped)
            return;

        bool hit = !bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle");
        if (hit && !slipping)
            slipPitch = braking && global.GetMode() == GameMode.Classic ? lockedPitch : redlinePitch;
        slipping = hit;
        slip = Mathf.MoveTowards(slip, hit ? 1f : 0f, Time.deltaTime / (hit ? 0.1f : 0.2f));

        float pitch = Mathf.Lerp(revs, slipPitch, slip);
        activeAudioSource.pitch = pitch;
        inactiveAudioSource.pitch = pitch;
    }

    private void FollowSpeed()
    {
        // The speed jumps by 1 km/h with every wave. With less smoothing the revs would rise in steps.
        smoothKmh = Mathf.SmoothDamp(smoothKmh, global.GetKmh(), ref kmhVelocity, 1f);

        int upshifts = 0;
        while (upshifts < gearEnds.Length - 1 && smoothKmh >= gearEnds[upshifts])
            upshifts++;
        currentGear = firstGear + upshifts;
        int gearStart = upshifts == 0 ? global.GetStartScore() : gearEnds[upshifts - 1];
        // every gear starts a bit higher than the one before, and the last one stays at its highest pitch
        float lowestPitch = vollgasLowestPitch + 0.075f * upshifts;
        float pitch = Mathf.Lerp(lowestPitch, vollgasHighestPitch, Mathf.InverseLerp(gearStart, gearEnds[upshifts], smoothKmh));
        // only an upshift is fast enough to be limited by this, it takes 0.2 s
        float shiftSpeed = (vollgasHighestPitch - vollgasLowestPitch) / 0.2f;
        revs = Mathf.MoveTowards(revs, pitch, shiftSpeed * Time.deltaTime);
    }

    private void FadeIn()
    {
        // the first frame after loading the scene is long and would skip a part of the fade
        float step = Mathf.Min(Time.deltaTime, 0.05f) / fadeInDuration;
        activeAudioSource.volume = Mathf.MoveTowards(activeAudioSource.volume, volume, volume * step);
    }

    private IEnumerator FadeOutAndStop()
    {
        StartCoroutine(AudioController.AdjustVolume(inactiveAudioSource, 0f, crossfadeDuration, null));
        yield return AudioController.AdjustVolume(activeAudioSource, 0f, crossfadeDuration, null);
        activeAudioSource.Stop();
        inactiveAudioSource.Stop();
    }

    private void FadeInFadeOut()
    {
        if (activeAudioSource.isPlaying && activeAudioSource.clip != null)
        {
            float timeUntilEnd = activeAudioSource.clip.length - activeAudioSource.time;
            // the revs can jump to the redline during the crossfade, it still has to be over before the clip ends
            float adjustedTimeUntilEnd = timeUntilEnd / redlinePitch;
            
            if (adjustedTimeUntilEnd <= crossfadeDuration && activeAudioSource.volume == volume)
            {
                LogToConsole($"Starting crossfade. Adjusted time until end: {adjustedTimeUntilEnd:F2} seconds");
                CrossfadeToOtherSource();
            }
        }
    }

    private void CheckState()
    {
        if(!global.IsRunning()) {
            return;
        }
        LogToConsole($"Current Gear: {currentGear}, Next Gear to Downshift At: {nextGearToDownshiftAt}, How Many Times to Downshift: {howManyTimesToDownshift}");

        if (downShifting)
        {
            if (revs <= downshiftPitch) 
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
                braking = true;
                RevTo(downshiftPitch);
            }
            else
            {
                LogToConsole("Else block");
            }
        }
        else
        {
            braking = false;
            if(revs >= upshiftPitch) 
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
                RevTo(Random.Range(revs, upshiftPitch - 0.1f), GetRevvingTime());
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
        if (pitchChangeCoroutine != null)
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

        float startPitch = revs;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            revs = Mathf.Lerp(startPitch, targetPitch, elapsed / duration);
            yield return null;
        }

        revs = targetPitch;
        pitchChangeCoroutine = null;
        CheckState();
    }

    private void CrossfadeToOtherSource()
    {
        SwitchAudioComponents();

        activeAudioSource.Play();
        StartCoroutines();
    }

    private void SwitchAudioComponents() {
        AudioSource tempSource = activeAudioSource;
        activeAudioSource = inactiveAudioSource;
        inactiveAudioSource = tempSource;
    }

    private void StartCoroutines() {
        StartCoroutine(AudioController.AdjustVolume(activeAudioSource, volume, crossfadeDuration, null));
        StartCoroutine(AudioController.AdjustVolume(inactiveAudioSource, 0f, crossfadeDuration, null));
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
