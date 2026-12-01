using UnityEngine;

/// <summary>Desktop/XR independent trigger that accepts the RJ45 cable plug.</summary>
[RequireComponent(typeof(BoxCollider))]
public class ConsolePortReceiver : MonoBehaviour
{
    [SerializeField] private Vector3 triggerSize = new Vector3(0.12f, 0.08f, 0.08f);
    private BoxCollider portCollider;

    private void Awake()
    {
        ApplyColliderSettings();
    }

    private void OnValidate()
    {
        ApplyColliderSettings();
    }

    private void ApplyColliderSettings()
    {
        if (portCollider == null) portCollider = GetComponent<BoxCollider>();
        if (portCollider == null) return;
        portCollider.isTrigger = true;
        portCollider.size = triggerSize;
    }

    public bool TryConnect(SnapToRack cable)
    {
        if (cable == null || cable.gameObject.name != "RJ45") return false;
        cable.ConnectToPort(transform);
        return true;
    }
}
