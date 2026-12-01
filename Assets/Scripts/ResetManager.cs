using UnityEngine;
using UnityEngine.UI;   // si usas botón de UI
// using UnityEngine.XR.Interaction.Toolkit.Interactables; // si usas botón XR

/// <summary>Restablece los objetos y marcadores asignados al estado de inicio de la práctica.</summary>
public class ResetManager : MonoBehaviour
{
    [Header("Objetos a resetear")]
    [SerializeField] private Resettable[] resettableObjects;
    [Header("Marcadores a resetear")]
    [SerializeField] private GameObject[] markerObjects;
    [SerializeField] private GameObject[] hideMarkerObjects;

    [Header("Botón (opcional si lo asignas por Inspector)")]
    [SerializeField] private Button resetButton;

    void Start()
    {
        // Si usas botón UI
        if (resetButton != null)
            resetButton.onClick.AddListener(ResetAll);
    }

    public void ResetAll()
    {
        // Libera primero cualquier objeto que el jugador aún esté arrastrando.
        foreach (KeyboardVRCameraController controller in FindObjectsByType<KeyboardVRCameraController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            controller.ReleaseHeldObjectForReset();

        if (resettableObjects != null)
        {
            foreach (var obj in resettableObjects)
                if (obj != null) obj.ResetState();
        }

        if (markerObjects != null)
        {
            for (int i = 0; i < markerObjects.Length; i++)
                if (markerObjects[i] != null) markerObjects[i].SetActive(true);
        }

        if (hideMarkerObjects != null)
        {
            for (int i = 0; i < hideMarkerObjects.Length; i++)
                if (hideMarkerObjects[i] != null) hideMarkerObjects[i].SetActive(false);
        }

        foreach (StepMarker marker in FindObjectsByType<StepMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            marker.ResetForNewRun();

        if (InitialTestManager.Instance != null)
            InitialTestManager.Instance.ShowToast("Reset");
        if (PacketTracerMenu.Instance != null)
            PacketTracerMenu.Instance.ResetActivityState();
    }
}
