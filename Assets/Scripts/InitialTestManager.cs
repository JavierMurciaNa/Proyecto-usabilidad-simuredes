using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
 
public class InitialTestManager : MonoBehaviour
{
    public static InitialTestManager Instance;
 
    [Header("UI")]
    public GameObject toastPanel;
    public GameObject DMarker;
    public GameObject EMarker;
    public Text toastText;
 
    [Header("Canvas")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private Canvas targetCanvas2;
    [SerializeField] private float hideDelay = 5f;
 
    [Header("Sonido")]
    public AudioSource audioSource;
    public AudioClip successSound;
    public AudioClip finalSound;
    public AudioClip resetSound;
 
    [Header("Toggles – Marcadores")]
    public Toggle miToggleA;
    public Toggle miToggleB;
    public Toggle miToggleC;
 
    [Header("Toggles – Movimientos")]
    public Toggle miToggleM;
    public Toggle miToggleRX;
    public Toggle miToggleRY;
 
    [Header("Ajustes")]
    public float duration = 3f;
    public float fadeSpeed = 1f;
 
    private CanvasGroup canvasGroup;
    private float timerValue;
    private bool timerRunning;
    private bool markerAComplete, markerBComplete, markerCComplete;
    private bool movementComplete, rotateXComplete, rotateYComplete;
    private Text markerTitle;
    private Text interactionTitle;
    private bool checklistVisualsConfigured;
 
    // ── Ciclo de vida ──────────────────────────────────────────────
 
    void Awake()
    {
        Instance = this;
        if (DMarker == null) DMarker = GameObject.Find("D");
        if (EMarker == null) EMarker = GameObject.Find("E");
        if (audioSource == null) audioSource = FindFirstObjectByType<AudioSource>();
        if (toastPanel == null)
        {
            foreach (var group in FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (group.gameObject.name == "ToastPanel")
                {
                    toastPanel = group.gameObject;
                    canvasGroup = group;
                    break;
                }
            }
        }
        if (miToggleA == null) miToggleA = FindToggle("Punto A", "ToggleA", "Toggle A");
        if (miToggleB == null) miToggleB = FindToggle("Punto B", "ToggleB", "Toggle B");
        if (miToggleC == null) miToggleC = FindToggle("Punto C", "ToggleC", "Toggle C");
        if (miToggleM == null) miToggleM = FindToggle("Movimiento", "Toggle Movimiento");
        if (miToggleRX == null) miToggleRX = FindToggle("Rotación X", "Toggle RotacionX", "Toggle Rotacion X");
        if (miToggleRY == null) miToggleRY = FindToggle("Rotación Y", "Toggle RotacionY", "Toggle Rotacion Y");

        if (toastPanel != null)
        {
            if (canvasGroup == null) canvasGroup = toastPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = toastPanel.AddComponent<CanvasGroup>();
            toastPanel.SetActive(false);
            if (toastText == null) toastText = toastPanel.GetComponentInChildren<Text>(true);
        }

        markerAComplete = miToggleA != null && miToggleA.isOn;
        markerBComplete = miToggleB != null && miToggleB.isOn;
        markerCComplete = miToggleC != null && miToggleC.isOn;
        movementComplete = miToggleM != null && miToggleM.isOn;
        rotateXComplete = miToggleRX != null && miToggleRX.isOn;
        rotateYComplete = miToggleRY != null && miToggleRY.isOn;

        if (targetCanvas != null)
        {
            foreach (Text text in targetCanvas.GetComponentsInChildren<Text>(true))
            {
                if (text.text == "Prueba de desplazamiento") markerTitle = text;
                else if (text.text == "Prueba de interacción") interactionTitle = text;
            }
        }
    }

    private void Start()
    {
        ApplyMarkerStage();
        StandardizeChecklistLayout();
        if (DMarker != null) DMarker.SetActive(false);
        if (EMarker != null) EMarker.SetActive(false);
    }

    public void StandardizeChecklistLayout()
    {
        ChecklistLayout.Apply(
            targetCanvas,
            new[] { "ToggleA", "ToggleB", "ToggleC" },
            new[] { "Toggle Movimiento", "Toggle RotacionX", "Toggle RotacionY" });

        if (checklistVisualsConfigured || targetCanvas == null) return;
        foreach (Toggle toggle in targetCanvas.GetComponentsInChildren<Toggle>(true))
            ConfigureCompletionVisual(toggle, toggle.GetComponentInChildren<Text>(true));
        checklistVisualsConfigured = true;
    }

    private static Toggle FindToggle(params string[] names)
    {
        foreach (var toggle in FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string label = toggle.GetComponentInChildren<Text>(true)?.text ?? string.Empty;
            foreach (string name in names)
                if (toggle.name.Equals(name, System.StringComparison.OrdinalIgnoreCase) ||
                    label.IndexOf(name.Replace("Toggle", "").Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return toggle;
        }
        return null;
    }
 
    void Update()
    {
        if (timerRunning)
            timerValue += Time.deltaTime;
    }
 
    // ── API pública ────────────────────────────────────────────────
 
    public void ShowToast(string message)
    {
        if (message == "D" || message == "E")
        {
            StopAllCoroutines();
            if (toastPanel != null) toastPanel.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            HandleMessage(message);
            return;
        }

        StopAllCoroutines();
 
        string msg = HandleMessage(message);
 
        if (toastPanel == null || toastText == null || canvasGroup == null)
        {
            if (!string.IsNullOrEmpty(msg)) Debug.Log("[InitialTestManager] " + msg);
            return;
        }
        toastText.text = msg;
        toastPanel.SetActive(true);
        if (audioSource != null) audioSource.Play();
        StartCoroutine(AnimateToast());
 
    }
 
    // ── Lógica interna ─────────────────────────────────────────────
 
    /// <summary>Procesa el mensaje, actualiza toggles/timer y devuelve el texto a mostrar.</summary>
    private string HandleMessage(string message)
    {
        switch (message)
        {
            // ── Marcadores A-B-C ──
            case "A":
                markerAComplete = true;
                if (miToggleA != null) miToggleA.isOn = true;
                CheckTimer(0);
                return ResolveMarkerMessage($"Punto A completado. Avance: {CompletedMarkers()}/3.");
 
            case "B":
                markerBComplete = true;
                if (miToggleB != null) miToggleB.isOn = true;
                CheckTimer(0);
                return ResolveMarkerMessage($"Punto B completado. Avance: {CompletedMarkers()}/3.");
 
            case "C":
                markerCComplete = true;
                if (miToggleC != null) miToggleC.isOn = true;
                CheckTimer(0);
                return ResolveMarkerMessage($"Punto C completado. Avance: {CompletedMarkers()}/3.");
 
            // ── Puntos de navegación ──
            case "D":
                if (DMarker != null) DMarker.SetActive(false);
                ShowInteractionStage();
                PlayClip(successSound);
                if (PacketTracerMenu.Instance != null)
                {
                    PacketTracerMenu.Instance.ShowStageDialog(
                        "Prueba de interacciones",
                        "1. Apunta al router o switch y mantén clic izquierdo para sujetarlo.\n\n" +
                        "2. Desplázalo al menos medio metro y suéltalo para completar Movimiento.\n\n" +
                        "3. Sujétalo otra vez y mantén clic derecho mientras mueves el ratón para girarlo al menos 45° en X y en Y.\n\n" +
                        "La mira queda en el centro de la pantalla. Revisa los indicadores verdes para confirmar el avance.");
                }
                return string.Empty;
 
            case "E":
                if (EMarker != null) EMarker.SetActive(false);
                ShowCableStage();
                PlayClip(successSound);
                if (PacketTracerMenu.Instance != null)
                {
                    PacketTracerMenu.Instance.ShowStageDialog(
                        "Prueba de cableado",
                        "1. Mantén clic izquierdo para sujetar cada equipo, apunta a una ranura del rack y pulsa E cuando la mira se ponga verde.\n\n" +
                        "2. Sujeta el cable RJ45, apunta al puerto de consola y pulsa E para conectarlo.\n\n" +
                        "3. Al completar los tres indicadores, ve al cartel F para iniciar la consola CLI. Escribe allí los comandos de la práctica.");
                }
                return string.Empty;
 
            // ── Movimientos M-RX-RY ──
            case "Movimiento":
                movementComplete = true;
                if (miToggleM != null) miToggleM.isOn = true;
                CheckTimer(1);
                return ResolveMovementMessage($"Movimiento completado. Avance: {CompletedMovements()}/3.");
 
            case "Giro en X":
                rotateXComplete = true;
                if (miToggleRX != null) miToggleRX.isOn = true;
                CheckTimer(1);
                return ResolveMovementMessage($"Giro en X completado. Avance: {CompletedMovements()}/3.");
 
            case "Giro en Y":
                rotateYComplete = true;
                if (miToggleRY != null) miToggleRY.isOn = true;
                CheckTimer(1);
                return ResolveMovementMessage($"Giro en Y completado. Avance: {CompletedMovements()}/3.");
 
            // ── Reset ──
            case "Reset":
                PlayClip(resetSound);
                if (WireTestManager.Instance != null) WireTestManager.Instance.ResetTest();
                ResetTest();
                return "El escenario ha sido reseteado";
 
            default:
                Debug.LogWarning($"[InitialTestManager] Mensaje desconocido: {message}");
                return string.Empty;
        }
    }
 
    /// <summary>Actualiza sonido y marcador D según si A-B-C están completos.</summary>
    private string ResolveMarkerMessage(string defaultMsg)
    {
        bool allDone = MarkersComplete();
        PlayClip(allDone ? finalSound : successSound);
        if (DMarker != null) DMarker.SetActive(allDone);
        if (allDone)
        {
            HideProgressCanvas();
            ShowActivityHelp("Siguiente: punto D", "Al llegar a D, toma el router o switch con clic izquierdo, desplázalo y usa clic derecho para girarlo en X y en Y.");
        }
        return allDone ? "¡Felicidades, ve al nuevo punto D!" : defaultMsg;
    }
 
    /// <summary>Actualiza sonido y marcador E según si M-RX-RY están completos.</summary>
    private string ResolveMovementMessage(string defaultMsg)
    {
        bool allDone = MovementsComplete();
        PlayClip(allDone ? finalSound : successSound);
        if (EMarker != null) EMarker.SetActive(allDone);
        if (allDone)
        {
            HideProgressCanvas();
            ShowActivityHelp("Siguiente: punto E", "Al llegar a E, coloca los dos equipos en el rack. Luego conecta el cable RJ45 al puerto de consola y ve al cartel F.");
        }
        return allDone ? "¡Ve al nuevo punto E, para el test de cableado!" : defaultMsg;
    }
 
    private bool MarkersComplete()   => markerAComplete && markerBComplete && markerCComplete;
    private bool MovementsComplete() => movementComplete && rotateXComplete && rotateYComplete;
    private int CompletedMarkers() => (markerAComplete ? 1 : 0) + (markerBComplete ? 1 : 0) + (markerCComplete ? 1 : 0);
    private int CompletedMovements() => (movementComplete ? 1 : 0) + (rotateXComplete ? 1 : 0) + (rotateYComplete ? 1 : 0);
    public void ShowMarkerStage()
    {
        FloatingCablePointer.SetActivityVisible(false);
        ApplyMarkerStage();
        ShowActivityHelp("Actividad A, B y C · Recorrido", "Desplázate hasta los carteles A, B y C para completar el recorrido. Usa WASD o las flechas para caminar, espacio para saltar y el ratón para mirar. Pulsa Esc para liberar o bloquear el cursor.");
    }

    private void ApplyMarkerStage()
    {
        SetToggleVisible(miToggleA, true);
        SetToggleVisible(miToggleB, true);
        SetToggleVisible(miToggleC, true);
        SetToggleVisible(miToggleM, false);
        SetToggleVisible(miToggleRX, false);
        SetToggleVisible(miToggleRY, false);
        if (markerTitle != null) markerTitle.gameObject.SetActive(true);
        if (interactionTitle != null) interactionTitle.gameObject.SetActive(false);
        if (targetCanvas != null) targetCanvas.gameObject.SetActive(true);
        StandardizeChecklistLayout();
        if (targetCanvas2 != null) targetCanvas2.gameObject.SetActive(false);
        if (DMarker != null) DMarker.SetActive(false);
        if (EMarker != null) EMarker.SetActive(false);
    }

    private void ShowInteractionStage()
    {
        FloatingCablePointer.SetActivityVisible(false);
        SetToggleVisible(miToggleA, false);
        SetToggleVisible(miToggleB, false);
        SetToggleVisible(miToggleC, false);
        SetToggleVisible(miToggleM, true);
        SetToggleVisible(miToggleRX, true);
        SetToggleVisible(miToggleRY, true);
        if (markerTitle != null) markerTitle.gameObject.SetActive(false);
        if (interactionTitle != null) interactionTitle.gameObject.SetActive(true);
        if (targetCanvas != null) targetCanvas.gameObject.SetActive(true);
        if (targetCanvas2 != null) targetCanvas2.gameObject.SetActive(false);
        StandardizeChecklistLayout();
        ShowActivityHelp("Actividad D · Movimiento y giros", "Mantén clic izquierdo para sujetar el router o switch. Mueve el ratón y suéltalo para completar Movimiento. Después mantén clic derecho: mueve el ratón verticalmente para girar en X y horizontalmente para girar en Y. Cada giro requiere 45°. Los checks se actualizan al soltar.");
    }

    private void ShowCableStage()
    {
        HideProgressCanvas();
        if (targetCanvas2 != null) targetCanvas2.gameObject.SetActive(true);
        if (WireTestManager.Instance != null)
            WireTestManager.Instance.PositionCableChecklistLeft();
        FloatingCablePointer.SetActivityVisible(true);
        ShowActivityHelp("Actividad E · Cableado", "La flecha celeste señala dónde está el cable RJ45. Sujeta cada equipo con clic izquierdo, apunta a una ranura libre y pulsa E cuando la mira esté verde. Si no encaja, volverá a su lugar y verás qué corregir. Después sujeta RJ45, apunta al puerto de consola y pulsa E. Completa los tres checks y ve al cartel F.");
    }

    private void HideProgressCanvas()
    {
        if (targetCanvas != null) targetCanvas.gameObject.SetActive(false);
    }

    private static void SetToggleVisible(Toggle toggle, bool visible)
    {
        if (toggle != null) toggle.gameObject.SetActive(visible);
    }

    private void ConfigureCompletionVisual(Toggle toggle, Text label)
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
            if (checkmark != null) checkmark.color = Color.white;
            if (label != null)
            {
                label.color = completed
                    ? new Color(0.02f, 0.36f, 0.12f, 1f)
                    : new Color(0.196f, 0.196f, 0.196f, 1f);
                label.fontStyle = completed ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        toggle.onValueChanged.AddListener(UpdateVisual);
        toggle.onValueChanged.AddListener(_ => PacketTracerMenu.Instance?.NotifyChecklistChanged());
        UpdateVisual(toggle.isOn);
    }

    private static void ShowActivityHelp(string title, string instructions)
    {
        DesktopCliHelpOverlay.EnsureCreated().ShowActivityHelp(title, instructions);
    }
 
    /// <summary>Gestiona el timer para el grupo indicado (0 = marcadores, 1 = movimientos).</summary>
    private void CheckTimer(int group)
    {
        bool anyActive, allActive;
 
        if (group == 0)
        {
            anyActive = markerAComplete || markerBComplete || markerCComplete;
            allActive = MarkersComplete();
        }
        else
        {
            anyActive = movementComplete || rotateXComplete || rotateYComplete;
            allActive = MovementsComplete();
        }
 
        if (!timerRunning && anyActive)
        {
            timerValue   = 0f;
            timerRunning = true;
            Debug.Log("[InitialTestManager] Timer iniciado.");
        }
 
        if (timerRunning && allActive)
        {
            timerRunning = false;
            Debug.Log($"[InitialTestManager] Timer detenido: {timerValue:F2}s");
            SaveTimerToFile(timerValue, group);
        }
    }
 
    private void SaveTimerToFile(float timeValue, int group)
    {
        string path = Application.persistentDataPath + "/tiempos.txt";
        string tipo = group == 0 ? "Marcadores (A-B-C)" : "Movimientos (M-RX-RY)";
        string line  = $"{System.DateTime.Now:yyyy-MM-dd HH:mm:ss} | {tipo} | Tiempo: {timeValue:F2} segundos";
        File.AppendAllText(path, line + "\n");
        Debug.Log($"[InitialTestManager] Guardado en: {path}");
    }
 
    private void ResetTest()
    {
        markerAComplete = markerBComplete = markerCComplete = false;
        movementComplete = rotateXComplete = rotateYComplete = false;
        if (miToggleA != null) miToggleA.isOn = false;
        if (miToggleB != null) miToggleB.isOn = false;
        if (miToggleC != null) miToggleC.isOn = false;
        if (miToggleM != null) miToggleM.isOn = false;
        if (miToggleRX != null) miToggleRX.isOn = false;
        if (miToggleRY != null) miToggleRY.isOn = false;
        timerRunning    = false;
        timerValue      = 0f;
        ShowMarkerStage();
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
 
        toastPanel.SetActive(false);
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.clip = clip;
        audioSource.Play();
    }
}
