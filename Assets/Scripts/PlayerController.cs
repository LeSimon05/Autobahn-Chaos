using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    InputAction moveAction;
    private const float steerThreshold = 0.5f;   // how far a stick has to be pushed (0-1)
    private const float swipeThreshold = 0.03f;  // how far a finger has to move (share of the screen width)
    private bool steerConsumed = false;
    private Vector2 swipe;

    [SerializeField]
    private bool godMode = false;

    [SerializeField]
    private GlobalSettings global;

    [SerializeField] private GameObject canvas;
    private UIController canvasUI;

    [SerializeField]
    private int lane;

    private bool drivingOnEmergencyLane = false;
    private int health = 100;
    private int fuel = 100;
    private float burnedFuel; // part of the next fuel unit that is already used up

    private Transform parent;
    [SerializeField] private float laneSwitchDuration = 0.2f; // Dauer des Slide (Sekunden)
    [SerializeField] private float tiltAngle = 15f;         // Grad beim seitlichen Kippen
    [SerializeField] private float wobbleFrequency = 1.75f;    // Hz des Wackelns
    [SerializeField] private float wobbleDuration = 0.75f;  // Dauer des abklingenden Wackelns
    private Coroutine laneMoveCoroutine;
    private Coroutine rotationCoroutine;
    private Coroutine wobbleCoroutine;
    private float currentAngle = 0f;
    private const float maxSkidSideways = 1.2f;
    [SerializeField] private Transform pivotPoint;
    [SerializeField] private AudioSource hitSource;
    [SerializeField] private AudioClip potholeHit;
    [SerializeField] private AudioClip branchHit;
    [SerializeField] private AudioClip coneHit;
    [SerializeField] private AudioClip refuelSound;
    [SerializeField] private Animator bodyAnimator; // only moves the picture of the car, not its collider

    void Start()
    {
        InputActionAsset inputActions = InputSystem.actions;
        moveAction = inputActions.FindAction("Move");

        canvasUI = canvas.GetComponent<UIController>();
        canvasUI.UpdateHealth(health);
        canvasUI.UpdateFuel(fuel);
        parent = transform.parent.gameObject.transform;
    }

    void Update()
    {
        if (!global.IsRunning())
            return;

        Steer();

        float fuelTime;
        if (drivingOnEmergencyLane)
            fuelTime = 0.03125f;
        else
            fuelTime = 0.25f;

        if (!godMode)
            burnedFuel += Time.deltaTime * global.GetSpeedFactor() / fuelTime;

        if (burnedFuel >= 1f)
        {
            int units = (int) burnedFuel;
            burnedFuel -= units;
            fuel -= units;
            canvasUI.UpdateFuel(fuel);
        }

        if (fuel <= 0 && !godMode)
            EndGame(null);
    }

    // obstacle: what the car crashed into, null if it ran out of fuel
    private void EndGame(string obstacle)
    {
        global.EndGame(obstacle != null);
        foreach (ParticleSystem exhaust in GetComponentsInChildren<ParticleSystem>())
            exhaust.Stop();
        canvasUI.ShowFuelBurning(false);
        canvasUI.ShowDeathScreen(obstacle);
    }

    // One lane per key press, stick push or swipe
    private void Steer()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Touchscreen touchscreen = Touchscreen.current;
        bool touching = touchscreen != null && (touchscreen.press.isPressed || touchscreen.press.wasReleasedThisFrame);
        int direction = 0;

        if (touching)
        {
            if (touchscreen.press.wasPressedThisFrame)
            {
                swipe = Vector2.zero;
                steerConsumed = false;
            }

            // a finger only sends small steps, so add them up until it is clearly a sideways swipe
            swipe += input;
            if (Mathf.Abs(swipe.x) >= swipeThreshold * Screen.width && Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y))
                direction = (int) Mathf.Sign(swipe.x);
        }
        else
        {
            swipe = Vector2.zero;
            if (Mathf.Abs(input.x) >= steerThreshold)
                direction = (int) Mathf.Sign(input.x);
            else
                steerConsumed = false;
        }

        if (direction != 0 && !steerConsumed)
        {
            steerConsumed = true;
            Move(direction);
        }
    }

    void Move(int direction) {
        if (lane + direction >= -1 && lane + direction <= 2) {
            lane += direction;
            float targetX = lane * global.GetLaneWidth();

            // Stoppe vorherige Bewegung, falls vorhanden
            if (laneMoveCoroutine != null)
                StopCoroutine(laneMoveCoroutine);
            if (rotationCoroutine != null)
                StopCoroutine(rotationCoroutine);
            if (wobbleCoroutine != null)
                StopCoroutine(wobbleCoroutine);

            laneMoveCoroutine = StartCoroutine(SlideToX(targetX, laneSwitchDuration, direction));

        }
        if (lane == 2) 
            drivingOnEmergencyLane = true;
        else
            drivingOnEmergencyLane = false;
        canvasUI.ShowFuelBurning(drivingOnEmergencyLane);
    }

    private IEnumerator SlideToX(float targetX, float duration, int dir)
    {
        Vector3 startPos = parent.position;
        float startX = startPos.x;

        // bestimme Richtung (falls dir == 0)
        int directionSign = dir;
        if (directionSign == 0)
            directionSign = (targetX > startX) ? 1 : (targetX < startX ? -1 : 0);

        // Rotation: Startwinkel (kann nicht null sein, falls z.B. durch vorherige Bewegung)
        float startRot = transform.eulerAngles.z;
        // normalisiere auf -180..180
        startRot = Mathf.DeltaAngle(0f, startRot);

        float targetRot = -directionSign * tiltAngle;

        if (duration <= 0f)
        {
            parent.position = new Vector3(targetX, startPos.y, startPos.z);
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            laneMoveCoroutine = null;
            yield break;
        }

        // Slide + Rotation (ease in/out)
        rotationCoroutine = StartCoroutine(SlideAndRotate(startPos, startX, targetX, duration, startRot, targetRot));
        yield return rotationCoroutine;

        // exakte Endwerte setzen (Position & Rotation)
        parent.position = new Vector3(targetX, startPos.y, startPos.z);
        transform.rotation = Quaternion.Euler(0f, 0f, targetRot);
        currentAngle = Mathf.DeltaAngle(0f, transform.eulerAngles.z);

        // gedämpftes Wobble: oszilliert zwischen targetRot und -targetRot (gedämpfte Sinuswelle),
        // endet im letzten Zyklus sauber bei 0.
        wobbleCoroutine = StartCoroutine(WobbleRotate(targetRot));
        yield return wobbleCoroutine;

        // exakte Nullrotation setzen
        transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        currentAngle = 0f;

        laneMoveCoroutine = null;
    }

    // extrahierte Slide+Rotation-Logik
    private IEnumerator SlideAndRotate(Vector3 startPos, float startX, float targetX, float duration, float startRot, float targetRot)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float newX = Mathf.Lerp(startX, targetX, smoothT);
            parent.position = new Vector3(newX, startPos.y, startPos.z);

            float rot = Mathf.LerpAngle(startRot, targetRot, smoothT);
            float delta = Mathf.DeltaAngle(0f, rot - currentAngle);
            transform.RotateAround(pivotPoint.position, Vector3.forward, delta);
            currentAngle = Mathf.DeltaAngle(0f, transform.eulerAngles.z);

            yield return null;
        }
    }

    // extrahierte Wobble-Logik
    private IEnumerator WobbleRotate(float targetRot)
    {
        float wobbleElapsed = 0f;
        float initialPhase = Mathf.PI * 0.5f; // Sin startet bei 1 -> Rotation beginnt bei amplitude (=targetRot)
        while (wobbleElapsed < wobbleDuration)
        {
            wobbleElapsed += Time.deltaTime;
            float dt = Mathf.Clamp01(wobbleElapsed / wobbleDuration);
            float damp = 1f - dt; // lineare Dämpfung von 1 -> 0

            // amplitude basiert auf targetRot (inkl. Vorzeichen), dämpft gegen 0
            float amplitude = targetRot * damp;

            // Phase: startet so, dass Sinus bei 1 beginnt (targetRot), dann läuft weiter mit frequency
            float phase = initialPhase + wobbleElapsed * wobbleFrequency * Mathf.PI * 2f;

            // Rotation ist Sinus * amplitude => oszilliert zwischen +amplitude und -amplitude
            float rot = Mathf.Sin(phase) * amplitude;
            float delta = Mathf.DeltaAngle(0f, rot - currentAngle);
            transform.RotateAround(pivotPoint.position, Vector3.forward, delta);
            currentAngle = Mathf.DeltaAngle(0f, transform.eulerAngles.z);

            yield return null;
        }
    }

    // A crash during a lane change: the wreck still slides a bit towards the new lane. It loses this speed sooner than
    // the one along the road, so its way bends.
    private IEnumerator SkidSideways()
    {
        Vector3 start = parent.position;
        float distance = Mathf.Clamp(lane * global.GetLaneWidth() - start.x, -maxSkidSideways, maxSkidSideways);
        float elapsed = 0f;
        while (distance != 0f && elapsed < GlobalSettings.skidDuration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            float remaining = 1f - Mathf.Clamp01(elapsed / GlobalSettings.skidDuration);
            parent.position = start + Vector3.right * (distance * (1f - Mathf.Pow(remaining, 4f)));
        }
    }

    private void PlaySound(AudioClip sound)
    {
        hitSource.volume = global.GetCarVolume();
        hitSource.PlayOneShot(sound);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (godMode || !global.IsRunning())
            return;

        // every object counts only once, even if the car touches it again
        collision.enabled = false;

        string obstacle = "";
        AudioClip hitSound = null;
        switch (collision.gameObject.tag)
        {
            case "Tier 1 Obstacle":
                health-=50;
                obstacle = "pothole";
                hitSound = potholeHit;
                break;
            case "Tier 2 Obstacle":
                health-=20;
                obstacle = "branch";
                hitSound = branchHit;
                break;
            case "Tier 3 Obstacle":
                health-=10;
                obstacle = "cone";
                hitSound = coneHit;
                break;
            case "Fuel Can":
                fuel = 100;
                canvasUI.UpdateFuel(fuel);
                PlaySound(refuelSound);
                bodyAnimator.SetTrigger("refuel"); // flames out of the exhaust
                Destroy(collision.gameObject);
                break;
        }

        if (obstacle != "" && global.EndsWithFirstHit())
            health = 0;

        canvasUI.UpdateHealth(health);

        if (health <= 0)
        {
            StopAllCoroutines(); // the wreck keeps its angle
            StartCoroutine(SkidSideways());
            bool leansRight = Mathf.DeltaAngle(0f, transform.eulerAngles.z) < 0f; // during a lane change
            bodyAnimator.SetTrigger(leansRight ? "wreck right" : "wreck left");
            EndGame(obstacle);
        }
        else if (hitSound != null) // the last hit has its own sound on the death screen
        {
            PlaySound(hitSound);
            bodyAnimator.SetTrigger(obstacle); // the triggers have the names of the obstacles
        }
    }
}
