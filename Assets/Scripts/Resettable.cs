using UnityEngine;

/// <summary>Guarda y restaura la posición, rotación y estado inicial de un objeto.</summary>
public class Resettable : MonoBehaviour
{
    // Estado inicial guardado
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Vector3 initialScale;
    private bool initialActive;
    private InteractableTracker tracker;

    // Para objetos con Rigidbody
    private Rigidbody rb;
    private SnapToRack snapToRack;
    private bool initialKinematic;
    private bool initialUseGravity;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        snapToRack = GetComponent<SnapToRack>();
        tracker = GetComponent<InteractableTracker>(); // mismo objeto
        SaveState();
    }

    public void SaveState()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialScale    = transform.localScale;
        initialActive   = gameObject.activeSelf;
        if (rb != null)
        {
            initialKinematic = rb.isKinematic;
            initialUseGravity = rb.useGravity;
        }
    }

    public void ResetState()
    {
        if (snapToRack != null)
            snapToRack.ResetSnap();

        // Restaurar transform
        transform.position   = initialPosition;
        transform.rotation   = initialRotation;
        transform.localScale = initialScale;
        gameObject.SetActive(initialActive);

        // Detener física si tiene Rigidbody
        if (rb != null)
        {
            rb.linearVelocity        = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = initialKinematic;
            rb.useGravity = initialUseGravity;
        }

        if (tracker != null){
            tracker.ResetFlags();
        }
    }
}
