using UnityEngine;
using UnityEngine.UI;
using Unity.XR.CoreUtils;


/// <summary>Alterna la ubicación del jugador entre la mesa de escritorio y el origen XR.</summary>
public class DeskPosition : MonoBehaviour
{
    public Toggle myToggle;
    public Vector3 deskPosition = new Vector3(-10.4f, 0.04f, -10.7f);
    [Tooltip("Asigna aquí DesktopPlayer para el modo de escritorio.")]
    public Transform desktopPlayer;
    public XROrigin xrOrigin;
    public UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider locomotionProvider;

    void Start()
    {
        if (myToggle != null)
            myToggle.isOn = false;
    }

    public void OnValueChanged(bool isOn)
    {
        if (isOn)
        {
            if (desktopPlayer != null)
                desktopPlayer.position = deskPosition;
            else if (xrOrigin != null)
                xrOrigin.transform.position = deskPosition;

            if (locomotionProvider != null)
                locomotionProvider.enabled = false;
        }
        else if (locomotionProvider != null)
        {
            locomotionProvider.enabled = true;
        }
    }
}
