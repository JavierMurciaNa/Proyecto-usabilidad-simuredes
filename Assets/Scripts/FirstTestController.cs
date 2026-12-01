using UnityEngine;

/// <summary>Coordina el avance de la práctica inicial cuando se activan sus marcadores.</summary>
public class FirstTestController : MonoBehaviour
{
    private void Awake()
    {
        if (InitialTestManager.Instance == null &&
            FindFirstObjectByType<InitialTestManager>(FindObjectsInactive.Include) == null)
            gameObject.AddComponent<InitialTestManager>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public bool HandleStepMarker(string markerName)
    {
        if (markerName == "F")
        {
            var manager = WireTestManager.Instance != null
                ? WireTestManager.Instance
                : FindFirstObjectByType<WireTestManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                Debug.LogError("No se encontró WireTestManager en la escena para procesar el marcador F.", this);
                return false;
            }
            manager.ShowToast(markerName);
        }
        else
        {
            var manager = InitialTestManager.Instance != null
                ? InitialTestManager.Instance
                : FindFirstObjectByType<InitialTestManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                Debug.LogError("No se encontró InitialTestManager en la escena para procesar el marcador " + markerName + ".", this);
                return false;
            }
            manager.ShowToast(markerName);
        }
        return true;
    }
}
