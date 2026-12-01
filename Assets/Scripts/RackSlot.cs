using UnityEngine;
  

/// <summary>Resalta una ranura del rack y controla si puede recibir un equipo.</summary>
public class RackSlot : MonoBehaviour
{
    public bool isOccupied = false;
    public Renderer slotRenderer;
    public Material normalMaterial;
    public Material highlightMaterial;

    private void OnTriggerEnter(Collider other)
    {
        if (isOccupied) return;

        // Solo resaltar si el objeto que entra es interactuable
        if (IsGrabbable(other))
        {
            Highlight(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isOccupied) return;

        if (IsGrabbable(other))
        {
            Highlight(false);
        }
    }

    public void Highlight(bool state)
    {
        if (slotRenderer != null)
            slotRenderer.material = state ? highlightMaterial : normalMaterial;
    }

    private static bool IsGrabbable(Collider other)
    {
        SnapToRack snap = other.GetComponentInParent<SnapToRack>();
        if (snap != null)
            return snap.gameObject.name != "RJ45";

        var grab = other.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        return grab != null && grab.gameObject.name != "RJ45";
    }

    void Awake()
    {
        slotRenderer = GetComponentInParent<Renderer>();
        if (slotRenderer != null)
            normalMaterial = slotRenderer.material;
    }

}
