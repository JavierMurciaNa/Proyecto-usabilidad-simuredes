using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Desktop first-person controls. Attach to the player root and assign its camera.
/// WASD/arrows move, Space jumps, mouse looks and left mouse drags Rigidbody objects.
/// </summary>
public class KeyboardVRCameraController : MonoBehaviour
{
    private struct HeldCollisionState
    {
        public Collider heldCollider;
        public bool wasIgnored;
    }

    private const float MinHeldObjectDistance = 1.4f;
    private const float HeldObjectCollisionPadding = 0.03f;

    [Header("Desktop player")]
    public Transform xrRig;
    public Transform mainCamera;
    [Min(0.1f)] public float velocidadMovimiento = 4f;
    [Min(0.1f)] public float alturaSalto = 1.25f;
    [Min(0.1f)] public float sensibilidadMouse = 0.12f;
    [Min(1f)] public float limiteVertical = 80f;
    [Min(0.5f)] public float distanciaInteraccion = 4f;

    // Retained so existing scene references remain valid; desktop mode does not use XR hands.
    public Transform leftController;
    public Transform rightController;

    private float pitch;
    private float yaw;
    private Rigidbody objetoSostenido;
    private bool objetoEraKinematic;
    private bool objetoUsabaGravedad;
    private float distanciaObjeto;
    private InteractableTracker trackerSostenido;
    private SnapToRack rackSostenido;
    private ConsolePortReceiver puertoApuntado;
    private RackSlot ranuraApuntada;
    private CharacterController characterController;
    private readonly List<HeldCollisionState> heldCollisionStates = new List<HeldCollisionState>();
    private float verticalSpeed;
    private Texture2D texturaPuntero;
    private GUIStyle estiloAyuda;
    private float lastInteractionFeedbackTime = -10f;

    private void Start()
    {
        if (xrRig == null) xrRig = transform;
        // StepMarker detects this tag to advance the lab exercises.
        xrRig.tag = "Player";
        characterController = xrRig.GetComponent<CharacterController>();
        // When the component is disabled in the Inspector, allow a no-collision
        // movement pass to help identify misplaced scene colliders.
        if (characterController != null && !characterController.enabled)
            characterController = null;
        if (characterController != null && characterController.center.y < characterController.height * 0.25f)
            characterController.center = new Vector3(characterController.center.x, characterController.height * 0.5f, characterController.center.z);
        if (mainCamera == null) mainCamera = GetComponentInChildren<Camera>()?.transform;
        if (mainCamera == null)
        {
            Debug.LogError("KeyboardVRCameraController necesita una cámara asignada.", this);
            enabled = false;
            return;
        }
        mainCamera.gameObject.tag = "MainCamera";

        // Keep the collision capsule underneath the view. A camera can already
        // be parented while still having a large local offset from DesktopPlayer.
        const float eyeHeight = 1.5f;
        Vector3 cameraPosition = mainCamera.position;
        Quaternion cameraRotation = mainCamera.rotation;
        xrRig.position = new Vector3(cameraPosition.x, cameraPosition.y - eyeHeight, cameraPosition.z);
        if (!mainCamera.IsChildOf(xrRig))
            mainCamera.SetParent(xrRig, true);
        mainCamera.localPosition = new Vector3(0f, eyeHeight, 0f);
        mainCamera.rotation = cameraRotation;

        pitch = mainCamera.localEulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
        yaw = mainCamera.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (mainCamera == null) return;
        ActualizarObjetivoApuntado();
        if (keyboard == null || mouse == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            bool unlock = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlock;
            if (unlock) SoltarObjeto();
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Mover(keyboard);
            Mirar(mouse);
            if (mouse.leftButton.wasPressedThisFrame) IntentarAgarrar();
            if (mouse.leftButton.wasReleasedThisFrame) SoltarObjeto();
            if (keyboard.eKey.wasPressedThisFrame) IntentarColocarOConectar();
        }

        if (objetoSostenido != null && mouse.scroll.ReadValue().y != 0f)
            distanciaObjeto = Mathf.Clamp(
                distanciaObjeto + mouse.scroll.ReadValue().y * 0.002f,
                Mathf.Min(MinHeldObjectDistance, distanciaInteraccion),
                distanciaInteraccion);
    }

    private void FixedUpdate()
    {
        if (objetoSostenido == null || mainCamera == null) return;
        Vector3 posicionActual = objetoSostenido.position;
        Vector3 destino = mainCamera.position + mainCamera.forward * distanciaObjeto;
        Vector3 desplazamiento = destino - posicionActual;
        float distancia = desplazamiento.magnitude;

        // Sweep the held object's collider volume before moving the kinematic
        // Rigidbody. MovePosition alone can carry it through walls or the floor.
        if (distancia > 0.0001f && objetoSostenido.SweepTest(
                desplazamiento / distancia,
                out RaycastHit impacto,
                distancia + HeldObjectCollisionPadding,
                QueryTriggerInteraction.Ignore))
        {
            if (impacto.collider != null && impacto.collider.attachedRigidbody != objetoSostenido)
            {
                float distanciaSegura = Mathf.Clamp(
                    impacto.distance - HeldObjectCollisionPadding,
                    0f,
                    distancia);
                destino = posicionActual + desplazamiento / distancia * distanciaSegura;
            }
        }

        objetoSostenido.MovePosition(destino);
    }

    private void Mover(Keyboard keyboard)
    {
        float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
        Vector3 adelante = mainCamera.forward;
        Vector3 derecha = mainCamera.right;
        adelante.y = 0f;
        derecha.y = 0f;
        Vector3 direccion = (derecha.normalized * x + adelante.normalized * z).normalized;
        Vector3 desplazamiento = direccion * velocidadMovimiento;
        if (characterController != null)
        {
            if (characterController.isGrounded)
            {
                if (verticalSpeed < 0f) verticalSpeed = -2f;
                if (keyboard.spaceKey.wasPressedThisFrame)
                    verticalSpeed = Mathf.Sqrt(2f * alturaSalto * Mathf.Max(0.01f, -Physics.gravity.y));
            }
            else
            {
                verticalSpeed += Physics.gravity.y * Time.deltaTime;
            }

            desplazamiento.y = verticalSpeed;
            characterController.Move(desplazamiento * Time.deltaTime);
        }
        else
        {
            xrRig.position += desplazamiento * Time.deltaTime;
        }
    }

    private void Mirar(Mouse mouse)
    {
        Vector2 delta = mouse.delta.ReadValue() * sensibilidadMouse;
        if (objetoSostenido != null && mouse.rightButton.isPressed)
        {
            float giroY = delta.x * 2f;
            float giroX = -delta.y * 2f;
            objetoSostenido.transform.Rotate(Vector3.up, giroY, Space.Self);
            objetoSostenido.transform.Rotate(Vector3.right, giroX, Space.Self);
            trackerSostenido?.RecordDesktopRotation(giroX, giroY);
            return;
        }
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -limiteVertical, limiteVertical);
        // Rotate the view in place so an offset camera does not orbit the player's pivot.
        mainCamera.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void IntentarAgarrar()
    {
        if (objetoSostenido != null) return;

        if (Physics.Raycast(mainCamera.position, mainCamera.forward, out RaycastHit hit, distanciaInteraccion)
            && hit.rigidbody != null)
        {
            objetoSostenido = hit.rigidbody;
            // Guarda la física antes de que SnapToRack.BeginInteraction la cambie.
            objetoEraKinematic = objetoSostenido.isKinematic;
            objetoUsabaGravedad = objetoSostenido.useGravity;
            trackerSostenido = objetoSostenido.GetComponent<InteractableTracker>();
            rackSostenido = objetoSostenido.GetComponent<SnapToRack>();
            trackerSostenido?.BeginDesktopInteraction();
            rackSostenido?.BeginInteraction();
            distanciaObjeto = Mathf.Clamp(
                hit.distance,
                Mathf.Min(MinHeldObjectDistance, distanciaInteraccion),
                distanciaInteraccion);
            objetoSostenido.linearVelocity = Vector3.zero;
            objetoSostenido.angularVelocity = Vector3.zero;
            objetoSostenido.useGravity = false;
            IgnorePlayerCollisionWithHeldObject(objetoSostenido);
            // El seguimiento del ratón es directo y estable; evita que se acumule fuerza.
            objetoSostenido.isKinematic = true;
        }
    }

    private void IgnorePlayerCollisionWithHeldObject(Rigidbody heldBody)
    {
        RestorePlayerCollisionWithHeldObject();
        if (characterController == null || heldBody == null) return;

        Collider[] heldColliders = heldBody.GetComponentsInChildren<Collider>(true);
        foreach (Collider heldCollider in heldColliders)
        {
            if (heldCollider == null || heldCollider == characterController ||
                !heldCollider.enabled || !heldCollider.gameObject.activeInHierarchy) continue;

            bool wasIgnored = Physics.GetIgnoreCollision(characterController, heldCollider);
            heldCollisionStates.Add(new HeldCollisionState
            {
                heldCollider = heldCollider,
                wasIgnored = wasIgnored
            });

            if (!wasIgnored)
                Physics.IgnoreCollision(characterController, heldCollider, true);
        }
    }

    private void RestorePlayerCollisionWithHeldObject()
    {
        if (characterController != null)
        {
            foreach (HeldCollisionState state in heldCollisionStates)
            {
                if (state.heldCollider != null)
                    Physics.IgnoreCollision(characterController, state.heldCollider, state.wasIgnored);
            }
        }

        heldCollisionStates.Clear();
    }

    private void ActualizarObjetivoApuntado()
    {
        puertoApuntado = null;
        ranuraApuntada = null;

        RaycastHit[] impactos = Physics.RaycastAll(
            mainCamera.position,
            mainCamera.forward,
            Mathf.Max(distanciaInteraccion, 6f),
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit impacto in impactos)
        {
            if (puertoApuntado == null)
                puertoApuntado = impacto.collider.GetComponentInParent<ConsolePortReceiver>();
            if (ranuraApuntada == null)
            {
                RackSlot ranura = impacto.collider.GetComponentInParent<RackSlot>();
                if (ranura != null && !ranura.isOccupied)
                    ranuraApuntada = ranura;
            }
            if (puertoApuntado != null && ranuraApuntada != null)
                break;
        }
    }

    private void IntentarColocarOConectar()
    {
        if (objetoSostenido == null) return;

        bool esCable = objetoSostenido.gameObject.name == "RJ45";
        bool cableActivity = WireTestManager.Instance != null && WireTestManager.Instance.IsCableActivityActive;
        if (!cableActivity) return;

        if (esCable)
        {
            if (puertoApuntado == null)
            {
                if (cableActivity) ShowWirePlacementFeedback("ErrorAimPort");
                return;
            }
            if (rackSostenido != null && puertoApuntado.TryConnect(rackSostenido))
                SoltarObjeto();
            return;
        }

        if (ranuraApuntada == null)
        {
            if (cableActivity) ShowWirePlacementFeedback("ErrorAimRack");
            return;
        }
        if (rackSostenido != null && rackSostenido.TrySnapIntoSlot(ranuraApuntada))
        {
            SoltarObjeto();
            return;
        }
        if (cableActivity) ShowWirePlacementFeedback("ErrorSlotUnavailable");
    }

    private void ShowWirePlacementFeedback(string message)
    {
        if (Time.unscaledTime - lastInteractionFeedbackTime < 1.1f) return;
        lastInteractionFeedbackTime = Time.unscaledTime;
        WireTestManager.Instance?.ShowToast(message);
    }

    private void OnGUI()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        if (texturaPuntero == null)
        {
            texturaPuntero = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texturaPuntero.SetPixel(0, 0, Color.white);
            texturaPuntero.Apply();
        }

        float centroX = Screen.width * 0.5f;
        float centroY = Screen.height * 0.5f;
        bool cableActivity = WireTestManager.Instance != null && WireTestManager.Instance.IsCableActivityActive;
        bool puedeCompletar = cableActivity && objetoSostenido != null && rackSostenido != null &&
            (objetoSostenido.gameObject.name == "RJ45" ? puertoApuntado != null : ranuraApuntada != null);
        GUI.color = puedeCompletar ? new Color(0.2f, 1f, 0.45f, 1f) : Color.white;
        GUI.DrawTexture(new Rect(centroX - 9f, centroY - 1f, 18f, 2f), texturaPuntero);
        GUI.DrawTexture(new Rect(centroX - 1f, centroY - 9f, 2f, 18f), texturaPuntero);
        GUI.DrawTexture(new Rect(centroX - 2f, centroY - 2f, 4f, 4f), texturaPuntero);
        GUI.color = Color.white;

        if (objetoSostenido == null) return;
        if (estiloAyuda == null)
        {
            estiloAyuda = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15
            };
            estiloAyuda.normal.textColor = Color.white;
        }

        string ayuda = cableActivity
            ? puedeCompletar
                ? "Mira verde: pulsa E para " + (objetoSostenido.gameObject.name == "RJ45" ? "conectar" : "colocar")
                : objetoSostenido.gameObject.name == "RJ45"
                    ? "Apunta al puerto de consola; pulsa E cuando la mira este verde"
                    : "Apunta a una ranura libre; pulsa E cuando la mira este verde"
            : "Suelta para registrar el movimiento. Clic derecho + raton para girar X/Y.";
        GUI.Label(new Rect(centroX - 220f, centroY + 18f, 440f, 28f), ayuda, estiloAyuda);
    }

    private void OnDestroy()
    {
        if (texturaPuntero != null)
            Destroy(texturaPuntero);
    }

    public void SetGameplayInputActive(bool active)
    {
        if (active)
        {
            enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        SoltarObjeto();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        enabled = false;
    }

    private void SoltarObjeto()
    {
        if (objetoSostenido == null) return;
        Rigidbody objeto = objetoSostenido;
        SnapToRack rack = rackSostenido;
        // Registra movimiento y giros antes de que SnapToRack pueda reajustar
        // la posición o la rotación al encajar el objeto.
        trackerSostenido?.EndInteraction();
        rack?.EndInteraction();
        // SnapToRack decide si queda fijado o vuelve a caer. Los demás objetos
        // recuperan exactamente la configuración física que tenían al agarrarlos.
        if (rack == null && objeto != null)
        {
            objeto.isKinematic = objetoEraKinematic;
            objeto.useGravity = objetoUsabaGravedad;
        }
        RestorePlayerCollisionWithHeldObject();
        objetoSostenido = null;
        trackerSostenido = null;
        rackSostenido = null;
    }

    public void ReleaseHeldObjectForReset()
    {
        SoltarObjeto();
        puertoApuntado = null;
        ranuraApuntada = null;
    }

    private void OnDisable()
    {
        SoltarObjeto();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
