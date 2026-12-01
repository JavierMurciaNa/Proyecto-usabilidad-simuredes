using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using UnityEngine.InputSystem;
 
public class WireTestManager : MonoBehaviour
{
    public static WireTestManager Instance;
 
    [Header("UI")]
    public GameObject toastPanel;
    public GameObject FMarker;
    public Text toastText;

    public GameObject CLIPanel;
    public GameObject DevicesPanel;
    public GameObject HelpPanel;

    public GameObject Keyboard;
 
    [Header("Canvas")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private float hideDelay = 5f;
 
    [Header("Sonido")]
    public AudioSource audioSource;
    public AudioClip successSound;
    public AudioClip finalSound;
    public AudioClip resetSound;
 
    [Header("Toggles")]
    public Toggle miToggleCA;
    public Toggle miToggleCB;
    public Toggle miToggleW;
 
    [Header("Ajustes")]
    public float duration = 3f;
    public float fadeSpeed = 1f;
 
    private CanvasGroup canvasGroup;
    private float timerValue;
    private bool timerRunning;
    private bool consoleStageOpened;
    private Coroutine consoleEntranceRoutine;
    private DesktopCliHelpOverlay desktopHelpOverlay;
    private KeyboardVRCameraController desktopPlayerController;
    private bool playerControllerWasEnabled;

    public bool IsCableActivityActive => targetCanvas != null && targetCanvas.gameObject.activeInHierarchy;

    public void SetChecklistVisible(bool visible)
    {
        if (targetCanvas != null)
            targetCanvas.gameObject.SetActive(visible);
    }
 
    // ── Ciclo de vida ──────────────────────────────────────────────
 
    void Awake()
    {
        Instance = this;
        if (toastPanel == null)
            toastPanel = GameObject.Find("ToastPanel");
        if (toastText == null && toastPanel != null)
            toastText = toastPanel.GetComponentInChildren<Text>(true);
        if (canvasGroup == null && toastPanel != null)
            canvasGroup = toastPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null && toastPanel != null)
            canvasGroup = toastPanel.AddComponent<CanvasGroup>();
        if (FMarker == null) FMarker = GameObject.Find("F");
        if (targetCanvas == null)
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (canvas.gameObject.name == "WireCanvas") { targetCanvas = canvas; break; }
        }
        if (audioSource == null) audioSource = FindFirstObjectByType<AudioSource>();
        desktopPlayerController = FindFirstObjectByType<KeyboardVRCameraController>(FindObjectsInactive.Include);
        playerControllerWasEnabled = desktopPlayerController != null && desktopPlayerController.enabled;
        if (miToggleCA == null) miToggleCA = FindToggle("ElementA");
        if (miToggleCB == null) miToggleCB = FindToggle("ElementB");
        if (miToggleW == null) miToggleW = FindToggle("WireT");
        if (toastPanel != null) toastPanel.SetActive(false);
        if (targetCanvas != null) targetCanvas.gameObject.SetActive(false);
        if (FMarker != null) FMarker.SetActive(false);
    }

    private static Toggle FindToggle(string objectName)
    {
        foreach (Toggle toggle in FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (toggle.gameObject.name == objectName) return toggle;
        return null;
    }

    void Start()
    {
        ArrangeWireChecklistInColumn();
    }

    private void ArrangeWireChecklistInColumn()
    {
        ChecklistLayout.Apply(targetCanvas,
            new[] { "ElementA", "ElementB", "WireT" },
            new string[0]);

        Transform panel = targetCanvas != null ? targetCanvas.transform.Find("ToastPanel") : null;
        if (panel == null) return;
        foreach (Toggle toggle in panel.GetComponentsInChildren<Toggle>(true))
            ConfigureWireCompletionVisual(toggle, toggle.GetComponentInChildren<Text>(true));
    }

    private static void ConfigureWireCompletionVisual(Toggle toggle, Text label)
    {
        if (toggle == null) return;
        toggle.interactable = false;
        var background = toggle.targetGraphic;
        var checkmark = toggle.graphic;

        void UpdateVisual(bool completed)
        {
            if (background != null)
                background.color = completed
                    ? new Color(0.05f, 0.72f, 0.25f, 1f)
                    : new Color(0.92f, 0.94f, 0.97f, 1f);

            if (checkmark != null)
                checkmark.color = Color.white;

            if (label != null)
            {
                label.color = completed
                    ? new Color(0f, 0.62f, 0.12f, 1f)
                    : new Color(0.196f, 0.196f, 0.196f, 1f);
                label.fontStyle = completed ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        toggle.onValueChanged.AddListener(UpdateVisual);
        UpdateVisual(toggle.isOn);
    }

    public void PositionCableChecklistLeft()
    {
        ChecklistLayout.Apply(targetCanvas,
            new[] { "ElementA", "ElementB", "WireT" },
            new string[0]);
    }

    void Update()
    {
        if (timerRunning)
            timerValue += Time.deltaTime;

        if (consoleStageOpened && UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseConsoleStage();
        }

    }
 
    // ── API pública ────────────────────────────────────────────────
 
    public void ShowToast(string message)
    {
        StopAllCoroutines();

        if (message == "F")
            HideToastImmediately();
 
        string msg = HandleMessage(message);
 
        if (toastText != null && toastPanel != null && canvasGroup != null && !string.IsNullOrEmpty(msg))
        {
            toastText.text = msg;
            toastPanel.SetActive(true);
            bool isError = message.StartsWith("Error");
            if (!isError && audioSource != null && audioSource.clip != null) audioSource.Play();
            StartCoroutine(AnimateToast());
        }
 
    }
 
    public void ResetTest()
    {
        StopAllCoroutines();
        HideToastImmediately();
        consoleStageOpened = false;
        if (FMarker != null) FMarker.SetActive(false);
        if (miToggleCA != null) miToggleCA.isOn = false;
        if (miToggleCB != null) miToggleCB.isOn = false;
        if (miToggleW != null) miToggleW.isOn = false;
        timerRunning = false;
        if (HelpPanel != null) HelpPanel.SetActive(false);
        if (CLIPanel != null) CLIPanel.SetActive(false);
        if (DevicesPanel != null) DevicesPanel.SetActive(false);
        if (Keyboard != null) Keyboard.SetActive(false);
        if (desktopHelpOverlay != null)
        {
            desktopHelpOverlay.SetCliControls(false);
            desktopHelpOverlay.SetActivityVisible(false);
        }
        RestorePlayerControl(true);
        if (consoleEntranceRoutine != null)
        {
            StopCoroutine(consoleEntranceRoutine);
            consoleEntranceRoutine = null;
        }
        timerValue = 0f;
        if (targetCanvas != null) targetCanvas.gameObject.SetActive(false);
    }
 
    // ── Lógica interna ─────────────────────────────────────────────
 
    /// <summary>Procesa el mensaje entrante, actualiza estado y devuelve el texto a mostrar.</summary>
    private string HandleMessage(string message)
    {
        switch (message)
        {
            case "Cube1":
                if (miToggleCA != null) miToggleCA.isOn = true;
                CheckTimer();
                return ResolveRackMessage($"Primer equipo en el rack. Avance: {CompletedCableSteps()}/3.");
 
            case "Cube2":
                if (miToggleCB != null) miToggleCB.isOn = true;
                CheckTimer();
                return ResolveRackMessage($"Segundo equipo en el rack. Avance: {CompletedCableSteps()}/3.");
 
            case "RJ45":
                if (miToggleW != null) miToggleW.isOn = true;
                CheckTimer();
                return ResolveRackMessage($"Cable conectado. Avance: {CompletedCableSteps()}/3.");

            case "ErrorRackPlacement":
                return "El equipo volvió a su lugar. Sujétalo y apunta a una ranura libre del rack.";

            case "ErrorCableDrop":
                return "El cable volvió a su soporte. Apunta al puerto de consola y pulsa E para conectarlo.";

            case "ErrorAimRack":
                return "Apunta con la mira a una ranura libre; se pondra verde cuando puedas colocar el equipo.";

            case "ErrorAimPort":
                return "Apunta con la mira al puerto de consola; despues pulsa E para conectar el cable.";

            case "ErrorSlotUnavailable":
                return "Esa ranura ya está ocupada. Apunta a otra ranura libre del rack.";
 
            case "F":
                if (FMarker != null) FMarker.SetActive(false);
                if (!AllComplete())
                    return "Primero completa los tres pasos del cableado.";
                SetAudioClip(successSound);
                OpenConsoleStage();
                return "Empieza el ejercicio con el CLI";
 
            default:
                Debug.LogWarning($"[WireTestManager] Mensaje desconocido: {message}");
                return string.Empty;
        }
    }
 
    /// <summary>Devuelve el mensaje correcto según si el rack está completo o no,
    /// y actualiza el sonido y el marcador F.</summary>
    private string ResolveRackMessage(string defaultMsg)
    {
        bool allDone = AllComplete();
        SetAudioClip(allDone ? finalSound : successSound);
        if (FMarker != null) FMarker.SetActive(allDone);
        if (allDone)
        {
            if (targetCanvas != null) targetCanvas.gameObject.SetActive(false);
            ShowActivityHelp("Cableado completo · Punto F", "La lista terminó. Acércate al cartel F para abrir la consola CLI.");
            return "Cableado completo. Ve al cartel F para iniciar la consola CLI.";
        }
        return defaultMsg;
    }
 
    private bool AllComplete() =>
        miToggleCA != null && miToggleCB != null && miToggleW != null &&
        miToggleCA.isOn && miToggleCB.isOn && miToggleW.isOn;

    private int CompletedCableSteps() =>
        (miToggleCA != null && miToggleCA.isOn ? 1 : 0) +
        (miToggleCB != null && miToggleCB.isOn ? 1 : 0) +
        (miToggleW != null && miToggleW.isOn ? 1 : 0);
 
    /// <summary>Arranca el timer con el primer toggle activo; lo detiene cuando los tres lo están.</summary>
    private void CheckTimer()
    {
        bool anyActive = (miToggleCA != null && miToggleCA.isOn) ||
            (miToggleCB != null && miToggleCB.isOn) || (miToggleW != null && miToggleW.isOn);
        bool allActive  = AllComplete();
 
        if (!timerRunning && anyActive)
        {
            timerValue   = 0f;
            timerRunning = true;
            Debug.Log("[WireTestManager] Timer iniciado.");
        }
 
        if (timerRunning && allActive)
        {
            timerRunning = false;
            Debug.Log($"[WireTestManager] Timer detenido: {timerValue:F2}s");
            SaveTimerToFile(timerValue);
        }
    }
 
    private void SaveTimerToFile(float timeValue)
    {
        string path = Application.persistentDataPath + "/tiempos.txt";
        string line  = $"{System.DateTime.Now:yyyy-MM-dd HH:mm:ss} | Ejercicio de cableado | Tiempo: {timeValue:F2} segundos";
        File.AppendAllText(path, line + "\n");
        Debug.Log($"[WireTestManager] Guardado en: {path}");
    }

    private void SetAudioClip(AudioClip clip)
    {
        if (audioSource != null) audioSource.clip = clip;
    }

    private void PresentConsoleForDesktop()
    {
        Camera camera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (camera == null) return;

        PositionConsoleCanvas(CLIPanel, camera, new Vector3(0f, -0.12f, 1.45f), 0.0024f, 10);
        PositionConsoleCanvas(HelpPanel, camera, new Vector3(-0.82f, 0.42f, 1.45f), 0.0016f, 11);
        PositionConsoleCanvas(DevicesPanel, camera, new Vector3(0.82f, 0.42f, 1.45f), 0.0016f, 12);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OpenConsoleStage()
    {
        if (consoleStageOpened) return;
        consoleStageOpened = true;
        PresentConsoleForDesktop();
        if (desktopPlayerController != null) desktopPlayerController.enabled = false;
        if (HelpPanel != null) HelpPanel.SetActive(false);
        if (CLIPanel != null) CLIPanel.SetActive(true);
        if (DevicesPanel != null) DevicesPanel.SetActive(true);
        if (Keyboard != null) Keyboard.SetActive(true);
        desktopHelpOverlay = DesktopCliHelpOverlay.EnsureCreated();
        desktopHelpOverlay.SetCliControls(true);
        desktopHelpOverlay.ShowActivityHelp("Actividad F · Consola CLI",
            "Escribe un comando y pulsa Enter. Ejemplos de router: enable, show ip interface brief, configure terminal, interface g0/0, ip address 192.168.1.1 255.255.255.0, no shutdown y end.\n\n" +
            "Pulsa un ejemplo de esta ayuda para insertarlo en el campo; luego pulsa Enter. Usa flecha arriba/abajo para revisar comandos anteriores. Si aparece un error, comprueba el modo actual y el nombre de interfaz.\n\n" +
            "Esc cierra el CLI; aléjate del cartel F y vuelve a entrar para abrirlo otra vez.");
        consoleEntranceRoutine = StartCoroutine(AnimateConsoleEntrance());
    }

    private void CloseConsoleStage()
    {
        if (!consoleStageOpened) return;
        consoleStageOpened = false;
        if (consoleEntranceRoutine != null)
        {
            StopCoroutine(consoleEntranceRoutine);
            consoleEntranceRoutine = null;
        }
        if (CLIPanel != null) CLIPanel.SetActive(false);
        if (DevicesPanel != null) DevicesPanel.SetActive(false);
        if (HelpPanel != null) HelpPanel.SetActive(false);
        if (Keyboard != null) Keyboard.SetActive(false);
        desktopHelpOverlay?.SetCliControls(false);
        RestorePlayerControl(true);
        if (FMarker != null)
        {
            FMarker.SetActive(true);
            StepMarker marker = FMarker.GetComponent<StepMarker>();
            if (marker == null) marker = FMarker.GetComponentInChildren<StepMarker>(true);
            marker?.RequirePlayerToLeaveBeforeRetrigger();
            ShowActivityHelp("Punto F · Volver al CLI", "Para reabrir la consola, aléjate del cartel F y vuelve a entrar en su zona.");
        }
    }

    private void ShowActivityHelp(string title, string instructions)
    {
        desktopHelpOverlay = DesktopCliHelpOverlay.EnsureCreated();
        desktopHelpOverlay.ShowActivityHelp(title, instructions);
    }

    private void RestorePlayerControl(bool lockCursor)
    {
        if (desktopPlayerController != null && playerControllerWasEnabled)
            desktopPlayerController.enabled = true;

        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;
    }

    private void HideToastImmediately()
    {
        if (toastPanel != null) toastPanel.SetActive(false);
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    private IEnumerator AnimateConsoleEntrance()
    {
        Camera camera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (camera == null) yield break;

        var panels = new[]
        {
            (panel: CLIPanel, target: new Vector3(0f, -0.12f, 1.45f), offset: new Vector3(0f, -0.12f, 0.18f), scale: 0.0024f),
            (panel: DevicesPanel, target: new Vector3(0.82f, 0.42f, 1.45f), offset: new Vector3(0.12f, 0f, 0.12f), scale: 0.0016f)
        };

        foreach (var item in panels)
        {
            if (item.panel == null) continue;
            var canvas = item.panel.GetComponent<Canvas>();
            if (canvas == null) continue;
            var group = item.panel.GetComponent<CanvasGroup>();
            if (group == null) group = item.panel.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            item.panel.transform.SetParent(camera.transform, false);
            item.panel.transform.localPosition = item.target + item.offset;
            item.panel.transform.localRotation = Quaternion.identity;
            item.panel.transform.localScale = Vector3.one * item.scale * 0.94f;
        }

        const float duration = 0.55f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            foreach (var item in panels)
            {
                if (item.panel == null) continue;
                var canvas = item.panel.GetComponent<Canvas>();
                if (canvas == null) continue;
                var group = item.panel.GetComponent<CanvasGroup>();
                item.panel.transform.localPosition = Vector3.Lerp(item.target + item.offset, item.target, eased);
                item.panel.transform.localScale = Vector3.one * item.scale * Mathf.Lerp(0.94f, 1f, eased);
                if (group != null) group.alpha = eased;
            }
            yield return null;
        }

        foreach (var item in panels)
        {
            if (item.panel == null) continue;
            var canvas = item.panel.GetComponent<Canvas>();
            if (canvas == null) continue;
            var group = item.panel.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;
            item.panel.transform.localPosition = item.target;
            item.panel.transform.localScale = Vector3.one * item.scale;
        }

        consoleEntranceRoutine = null;
    }

    private static void PositionConsoleCanvas(GameObject panel, Camera camera, Vector3 localPosition, float scale, int sortingOrder)
    {
        if (panel == null) return;
        Canvas canvas = panel.GetComponent<Canvas>();
        if (canvas == null) return;

        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = sortingOrder;
        panel.transform.SetParent(camera.transform, false);
        panel.transform.localPosition = localPosition;
        panel.transform.localRotation = Quaternion.identity;
        panel.transform.localScale = Vector3.one * scale;
    }
 
    // ── Corrutinas ─────────────────────────────────────────────────
 
    private IEnumerator AnimateToast()
    {
        // Fade in
        if (canvasGroup == null || toastPanel == null) yield break;
        canvasGroup.alpha = 0f;
        while (canvasGroup.alpha < 1f)
        {
            canvasGroup.alpha += Time.deltaTime * fadeSpeed;
            yield return null;
        }
 
        yield return new WaitForSeconds(duration);
 
        // Fade out
        while (canvasGroup.alpha > 0f)
        {
            canvasGroup.alpha -= Time.deltaTime * fadeSpeed;
            yield return null;
        }
 
        if (toastPanel != null) toastPanel.SetActive(false);
    }
}
