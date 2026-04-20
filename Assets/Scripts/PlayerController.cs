using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    InputAction startAction;
    InputAction engageLaneSwitchAction;
    InputAction moveAction;
    private bool swipeConsumed = false;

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
    private float time;

    private Transform transform;

    private Transform parent;
    [SerializeField] private float laneSwitchDuration = 0.2f; // Dauer des Slide (Sekunden)
    [SerializeField] private float tiltAngle = 15f;         // Grad beim seitlichen Kippen
    [SerializeField] private float wobbleFrequency = 1.75f;    // Hz des Wackelns
    [SerializeField] private float wobbleDuration = 0.75f;  // Dauer des abklingenden Wackelns
    private Coroutine laneMoveCoroutine;
    private Coroutine rotationCoroutine;
    private Coroutine wobbleCoroutine;
    private float currentAngle = 0f;
    [SerializeField] private Transform pivotPoint;

    void Start()
    {
        InputActionAsset inputActions = InputSystem.actions;
        startAction = inputActions.FindAction("Start");
        engageLaneSwitchAction = inputActions.FindAction("EngageLaneSwitch");
        moveAction = inputActions.FindAction("Move");

        transform = GetComponent<Transform>();
        canvasUI = canvas.GetComponent<UIController>();
        canvasUI.UpdateHealth(health);
        canvasUI.UpdateFuel(fuel);
        parent = transform.parent.gameObject.transform;
    }

    void Update()
    {
        if (!global.IsRunning())
        {
            if(startAction.WasPressedThisFrame())
                global.StartGame();

            return;
        }

        if (moveAction.WasPerformedThisFrame() && !swipeConsumed)
        {
            swipeConsumed = true;
            Vector2 input = moveAction.ReadValue<Vector2>();
            Debug.Log("Swipe detected: " + input);
            if (input.x < 0)
                Move(-1);
            else if (input.x > 0)
                Move(1);
        }

        if (engageLaneSwitchAction.WasReleasedThisFrame())
        {
            swipeConsumed = false;
            Debug.Log("Lane switch released");
        }

        float fuelTime;
        if (drivingOnEmergencyLane)
            fuelTime = 0.03125f;
        else
            fuelTime = 0.25f;

        time += Time.deltaTime;
        if (time > fuelTime && !godMode)
        {
            time = 0;
            fuel -= 1;
            canvasUI.UpdateFuel(fuel);
        }

        if (fuel <= 0 && !godMode)
            global.EndGame();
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

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (godMode)
            return;

        switch (collision.gameObject.tag)
        {
            case "Tier 1 Obstacle":
                health-=50;
                break;
            case "Tier 2 Obstacle":
                health-=20;
                break;
            case "Tier 3 Obstacle":
                health-=10;
                break;
            case "Fuel Can":
                fuel = 100;
                Destroy(collision.gameObject);
                break;
        }

        canvasUI.UpdateHealth(health);

        if (health <= 0)
            global.EndGame();
    }
}
