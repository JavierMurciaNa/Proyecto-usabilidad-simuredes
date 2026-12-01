using UnityEngine;

/// <summary>Detecta al jugador en un marcador y notifica el avance de la actividad.</summary>
public class StepMarker : MonoBehaviour
{
    string markerName;
    private bool waitForPlayerToLeave;
    private Collider markerCollider;
    private Collider playerCollider;

    public void Start()
    {
        markerName = gameObject.name;
        markerCollider = GetComponent<Collider>();
    }

    public void RequirePlayerToLeaveBeforeRetrigger()
    {
        markerCollider = GetComponent<Collider>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        playerCollider = player != null ? player.GetComponent<Collider>() : null;
        waitForPlayerToLeave = playerCollider != null && markerCollider != null &&
            markerCollider.bounds.Intersects(playerCollider.bounds);
    }

    public void ResetForNewRun()
    {
        waitForPlayerToLeave = false;
        playerCollider = null;
        markerCollider = GetComponent<Collider>();
        markerName = gameObject.name;
    }

    private void Update()
    {
        if (!waitForPlayerToLeave) return;
        if (markerCollider == null) markerCollider = GetComponent<Collider>();
        if (playerCollider == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerCollider = player.GetComponent<Collider>();
        }

        if (markerCollider != null && playerCollider != null &&
            !markerCollider.bounds.Intersects(playerCollider.bounds))
            waitForPlayerToLeave = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (waitForPlayerToLeave) return;

        var controller = GetComponentInParent<FirstTestController>();
        if (controller == null)
            controller = FindFirstObjectByType<FirstTestController>();
        if (controller == null)
        {
            Debug.LogError("No se encontró FirstTestController para el marcador " + markerName + ".", this);
            return;
        }

        if (controller.HandleStepMarker(markerName))
            gameObject.SetActive(false);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            waitForPlayerToLeave = false;
    }

}
