using UnityEngine;

/// <summary>Registra el movimiento y la rotación de un objeto para completar objetivos de interacción.</summary>
public class InteractableTracker : MonoBehaviour
{
    [Header("Thresholds")]
    public float moveThreshold = 0.5f;
    public float rotateThreshold = 45f;

    private Vector3 lastPosition;
    private Quaternion lastLocalRotation;
    private float accumulatedRotationX;
    private float accumulatedRotationY;
    private bool isHeld;
    private bool desktopRotationTracking;

    // Flags para bloquear eventos ya completados
    private bool movementDone = false;
    private bool rotateXDone  = false;
    private bool rotateYDone  = false;

    void Awake()
    {
        var grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null)
        {
            grab.selectEntered.AddListener(_ => BeginInteraction());
            grab.selectExited.AddListener(_ => EndInteraction());
        }
    }

    public void BeginInteraction()
    {
        lastPosition = transform.position;
        lastLocalRotation = transform.localRotation;
        accumulatedRotationX = 0f;
        accumulatedRotationY = 0f;
        desktopRotationTracking = false;
        isHeld = true;
    }

    public void BeginDesktopInteraction()
    {
        BeginInteraction();
        // En escritorio contamos el giro aplicado por el ratón. Así no
        // confundimos un cambio de padre al separar el objeto con un giro real.
        desktopRotationTracking = true;
    }

    public void RecordDesktopRotation(float degreesX, float degreesY)
    {
        if (!isHeld || !desktopRotationTracking) return;
        accumulatedRotationX += Mathf.Abs(degreesX);
        accumulatedRotationY += Mathf.Abs(degreesY);
    }

    public void EndInteraction()
    {
        if (!isHeld) return;
        isHeld = false;
        CheckChanges();
    }

    void Update()
    {
        if (!isHeld || desktopRotationTracking)
            return;

        Quaternion deltaRotation = Quaternion.Inverse(lastLocalRotation) * transform.localRotation;
        deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
            angle = 360f - angle;

        // Acumular cada cambio detectado evita que una vuelta completa parezca cero al soltar.
        accumulatedRotationX += angle * Mathf.Abs(axis.x);
        accumulatedRotationY += angle * Mathf.Abs(axis.y);
        lastLocalRotation = transform.localRotation;
    }

    void CheckChanges()
    {
        float distance     = Vector3.Distance(transform.position, lastPosition);
        bool completedMovement = !movementDone && distance >= moveThreshold;
        bool completedX = !rotateXDone && accumulatedRotationX >= rotateThreshold;
        bool completedY = !rotateYDone && accumulatedRotationY >= rotateThreshold;

        // Registrar cada acción por separado para que una no bloquee a las otras.
        if (completedMovement)
            movementDone = true;
        if (completedX)
            rotateXDone = true;
        if (completedY)
            rotateYDone = true;

        // Notificar cada acción completada; las llamadas actualizan sus toggles.
        if (InitialTestManager.Instance == null) return;
        if (completedMovement)
            InitialTestManager.Instance.ShowToast("Movimiento");
        if (completedX)
            InitialTestManager.Instance.ShowToast("Giro en X");
        if (completedY)
            InitialTestManager.Instance.ShowToast("Giro en Y");

    }

    // Llamar esto desde resetTest() para reiniciar los flags
    public void ResetFlags()
    {
        movementDone = false;
        rotateXDone  = false;
        rotateYDone  = false;
        accumulatedRotationX = 0f;
        accumulatedRotationY = 0f;
        desktopRotationTracking = false;
    }
}
