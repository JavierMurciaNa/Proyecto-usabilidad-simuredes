using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>Encaja equipos en el rack y conecta cables a los puertos disponibles.</summary>
public class SnapToRack : MonoBehaviour
{
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private Rigidbody rb;

    private List<RackSlot> nearbySlots = new List<RackSlot>();
    private RackSlot snappedSlot;
    private Quaternion originalRotation;
    private Transform originalParent;
    private bool connectedToPort;
    private Vector3 interactionStartPosition;
    private Quaternion interactionStartRotation;
    private Transform interactionStartParent;
    private RackSlot interactionStartSlot;
    private bool interactionStartKinematic;
    private bool interactionStartGravity;

    public bool IsBeingGrabbed => isBeingGrabbed;
    public bool IsConnectedToPort => connectedToPort;

    void Awake()
    {
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        originalRotation = transform.rotation;
        originalParent = transform.parent;

        if (grabInteractable != null)
        {
            grabInteractable.selectExited.AddListener(_ => EndInteraction());
            grabInteractable.selectEntered.AddListener(_ => BeginInteraction());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (gameObject.name == "RJ45") return;
        RackSlot slot = other.GetComponentInParent<RackSlot>();
        if (slot != null && !slot.isOccupied)
        {
            if (!nearbySlots.Contains(slot))
            {
                nearbySlots.Add(slot);
                slot.Highlight(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        RackSlot slot = other.GetComponentInParent<RackSlot>();
        if (slot != null && nearbySlots.Contains(slot))
        {
            slot.Highlight(false);
            nearbySlots.Remove(slot);
        }
    }

    private RackSlot GetClosestSlot()
    {
        RackSlot closest = null;
        float minDist = float.MaxValue;

        foreach (var slot in nearbySlots)
        {
            if (slot == null || slot.isOccupied) continue;
            Collider slotCollider = slot.GetComponent<Collider>();
            if (slotCollider == null) continue;

            float dist = Vector3.Distance(transform.position, slotCollider.bounds.center);
            if (dist < minDist)
            {
                minDist = dist;
                closest = slot;
            }
        }

        return closest;
    }

    public void EndInteraction()
    {
        if (isBeingGrabbed)
        {
            isBeingGrabbed = false;
            if (WireTestManager.Instance != null && WireTestManager.Instance.IsCableActivityActive)
            {
                transform.SetParent(interactionStartParent, true);
                transform.SetPositionAndRotation(interactionStartPosition, interactionStartRotation);
                snappedSlot = interactionStartSlot;
                if (snappedSlot != null)
                {
                    snappedSlot.isOccupied = true;
                    snappedSlot.Highlight(true);
                }
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = interactionStartKinematic;
                    rb.useGravity = interactionStartGravity;
                }
                WireTestManager.Instance.ShowToast(gameObject.name == "RJ45" ? "ErrorCableDrop" : "ErrorRackPlacement");
                return;
            }
            RackSlot closestSlot = GetClosestSlot();
            if (closestSlot != null && !closestSlot.isOccupied)
            {
                SnapIntoSlot(closestSlot);
                return;
            }
            // Si no encaja en ninguna slot, deja físicas libres para que siga cayendo/volviendo
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }
    }

    private bool isBeingGrabbed = false;

    public void BeginInteraction()
    {
        interactionStartPosition = transform.position;
        interactionStartRotation = transform.rotation;
        interactionStartParent = transform.parent;
        interactionStartSlot = snappedSlot;
        interactionStartKinematic = rb != null && rb.isKinematic;
        interactionStartGravity = rb != null && rb.useGravity;
        isBeingGrabbed = true;
        if (connectedToPort)
        {
            connectedToPort = false;
            transform.SetParent(originalParent, true);
        }

        if (snappedSlot != null)
        {
            snappedSlot.isOccupied = false;
            snappedSlot.Highlight(false);
            snappedSlot = null;
        }

        transform.SetParent(null);

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    public void ResetSnap()
    {
        isBeingGrabbed = false;
        connectedToPort = false;
        if (snappedSlot != null)
        {
            snappedSlot.isOccupied = false;
            snappedSlot.Highlight(false);
            snappedSlot = null;
        }
        foreach (var slot in nearbySlots)
            if (slot != null && !slot.isOccupied) slot.Highlight(false);
        nearbySlots.Clear();
        transform.SetParent(originalParent, true);
    }

    public void ConnectToPort(Transform port)
    {
        if (port == null || connectedToPort) return;
        isBeingGrabbed = false;
        connectedToPort = true;
        transform.SetParent(port, true);
        transform.position = port.position;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        if (WireTestManager.Instance != null)
            WireTestManager.Instance.ShowToast("RJ45");
    }

    public bool TrySnapIntoSlot(RackSlot slot)
    {
        if (slot == null || slot.isOccupied || connectedToPort) return false;
        isBeingGrabbed = false;
        SnapIntoSlot(slot);
        return snappedSlot == slot;
    }

    private void SnapIntoSlot(RackSlot slot)
    {
        if (slot == null || slot.isOccupied) return;

        transform.SetParent(slot.transform);

        Collider slotCollider = slot.GetComponent<Collider>();
        if (slotCollider != null)
        {
            transform.position = slotCollider.bounds.center;
            
        }
        else
        {
            transform.position = slot.transform.position;
        }

        transform.rotation = originalRotation;

        slot.isOccupied = true;
        slot.Highlight(true);
        snappedSlot = slot;
        if (WireTestManager.Instance != null)
            WireTestManager.Instance.ShowToast(gameObject.name);
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
