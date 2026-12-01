using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections;

/// <summary>
/// Builds the Packet Tracer entry menu at runtime so it can be used in desktop
/// and XR builds without requiring a separately authored UI prefab.
/// </summary>
public class PacketTracerMenu : MonoBehaviour
{
    public static PacketTracerMenu Instance { get; private set; }

    [SerializeField] private GameObject statusCanvas;
    private Transform menuCanvasRoot;
    private GameObject menuPanel;
    private GameObject stageDialog;
    private bool experienceStarted;
    private bool movementInstructionShown;
    private bool wiringInstructionShown;
    private GameObject instructionPanel;
    private Coroutine instructionRoutine;
    private Button startButton;
    private KeyboardVRCameraController playerController;
    private bool statusChecklistWasActive;
    private bool wireChecklistWasActive;

    private void Start()
    {
        Instance = this;
        if (statusCanvas != null)
            statusCanvas.SetActive(false);
        CreateMenu();
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        StartCoroutine(PrepareStartMenu());
    }

    private IEnumerator PrepareStartMenu()
    {
        // Let the player controller finish its camera setup before pausing it.
        yield return null;
        playerController = FindFirstObjectByType<KeyboardVRCameraController>(FindObjectsInactive.Include);
        if (playerController != null) playerController.SetGameplayInputActive(false);
        if (statusCanvas != null) statusCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CreateMenu()
    {
        var canvasObject = new GameObject("Packet Tracer Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        menuCanvasRoot = canvasObject.transform;
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        CreatePanel(canvasObject.transform);
    }

    private void CreatePanel(Transform parent)
    {
        var panel = CreateRect("Menu Panel", parent);
        menuPanel = panel.gameObject;
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        var background = panel.gameObject.AddComponent<Image>();
        background.color = new Color(0.025f, 0.055f, 0.1f, 0.9f);

        var title = CreateText("Title", panel, "LABORATORIO VIRTUAL DE REDES", 48);
        SetCentered(title, new Vector2(1500f, 72f), new Vector2(0f, 370f));
        title.GetComponent<TextMeshProUGUI>().color = Color.white;

        var subtitle = CreateText("Subtitle", panel, "Explora, configura y conecta equipos de red en un laboratorio interactivo.", 23);
        SetCentered(subtitle, new Vector2(1300f, 48f), new Vector2(0f, 310f));
        subtitle.GetComponent<TextMeshProUGUI>().color = new Color(0.72f, 0.84f, 0.96f);

        var infoRect = CreateRect("Controls Card", panel);
        infoRect.anchorMin = new Vector2(0.5f, 0.5f);
        infoRect.anchorMax = new Vector2(0.5f, 0.5f);
        infoRect.sizeDelta = new Vector2(960f, 440f);
        infoRect.anchoredPosition = new Vector2(0f, 35f);
        Image cardImage = infoRect.gameObject.AddComponent<Image>();
        cardImage.color = new Color(0.055f, 0.105f, 0.18f, 0.98f);
        Outline cardOutline = infoRect.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.28f, 0.58f, 0.82f, 0.35f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        var mode = CreateText("Available Mode", infoRect, "CONTROLES DE ESCRITORIO", 27);
        mode.anchorMin = new Vector2(0.07f, 0.82f);
        mode.anchorMax = new Vector2(0.93f, 0.96f);
        mode.offsetMin = Vector2.zero;
        mode.offsetMax = Vector2.zero;
        mode.GetComponent<TextMeshProUGUI>().color = new Color(0.43f, 0.82f, 1f);

        CreateControlRow(infoRect, "W A S D  /  FLECHAS", "Moverse por el laboratorio", 0);
        CreateControlRow(infoRect, "ESPACIO", "Saltar", 1);
        CreateControlRow(infoRect, "RATÓN", "Mirar alrededor", 2);
        CreateControlRow(infoRect, "CLIC IZQUIERDO", "Sujetar y mover equipos", 3);
        CreateControlRow(infoRect, "CLIC DERECHO + RATÓN", "Girar el equipo sujetado", 4);
        CreateControlRow(infoRect, "E", "Colocar o conectar cuando la mira esté verde", 5);
        CreateControlRow(infoRect, "ESC", "Liberar o recuperar el cursor", 6);

        var handMode = CreateText("Hand Mode Notice", panel,
            "La interacción con manos no está disponible en esta versión.", 17);
        SetCentered(handMode, new Vector2(1100f, 38f), new Vector2(0f, -225f));
        handMode.GetComponent<TextMeshProUGUI>().color = new Color(0.7f, 0.75f, 0.82f);

        var buttonRect = CreateRect("Iniciar Button", panel);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(340f, 74f);
        buttonRect.anchoredPosition = new Vector2(0f, -325f);

        var buttonImage = buttonRect.gameObject.AddComponent<Image>();
        buttonImage.color = new Color(0.05f, 0.43f, 0.78f, 1f);
        startButton = buttonRect.gameObject.AddComponent<Button>();
        startButton.targetGraphic = buttonImage;
        startButton.onClick.AddListener(StartExperience);
        ConfigureStartButtonHover(buttonRect, buttonImage, startButton);

        var label = CreateText("Iniciar Label", buttonRect, "Iniciar", 30);
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = Vector2.zero;
        label.offsetMax = Vector2.zero;
        label.GetComponent<TextMeshProUGUI>().color = Color.white;
        label.GetComponent<TextMeshProUGUI>().raycastTarget = false;

        var hint = CreateText("Startup Hint", panel, "La práctica empieza cuando pulses Iniciar.", 18);
        SetCentered(hint, new Vector2(900f, 36f), new Vector2(0f, -390f));
        hint.GetComponent<TextMeshProUGUI>().color = new Color(0.78f, 0.84f, 0.9f);
    }

    private static void CreateControlRow(Transform parent, string key, string description, int row)
    {
        RectTransform keyRect = CreateRect("Key " + row, parent);
        keyRect.anchorMin = new Vector2(0f, 0.5f);
        keyRect.anchorMax = new Vector2(0f, 0.5f);
        keyRect.pivot = new Vector2(0f, 0.5f);
        keyRect.sizeDelta = new Vector2(250f, 42f);
        keyRect.anchoredPosition = new Vector2(64f, 105f - row * 48f);
        Image keyBackground = keyRect.gameObject.AddComponent<Image>();
        keyBackground.color = new Color(0.08f, 0.22f, 0.36f, 1f);

        RectTransform keyLabel = CreateText("Label", keyRect, key, 17);
        keyLabel.anchorMin = Vector2.zero;
        keyLabel.anchorMax = Vector2.one;
        keyLabel.offsetMin = new Vector2(8f, 2f);
        keyLabel.offsetMax = new Vector2(-8f, -2f);
        TMP_Text keyText = keyLabel.GetComponent<TMP_Text>();
        keyText.color = new Color(0.68f, 0.88f, 1f);
        keyText.alignment = TextAlignmentOptions.Center;
        keyText.enableAutoSizing = true;
        keyText.fontSizeMin = 13f;
        keyText.fontSizeMax = 17f;
        keyText.raycastTarget = false;

        RectTransform descriptionRect = CreateText("Action " + row, parent, description, 20);
        descriptionRect.anchorMin = new Vector2(0f, 0.5f);
        descriptionRect.anchorMax = new Vector2(0f, 0.5f);
        descriptionRect.pivot = new Vector2(0f, 0.5f);
        descriptionRect.sizeDelta = new Vector2(560f, 42f);
        descriptionRect.anchoredPosition = new Vector2(345f, 105f - row * 48f);
        TMP_Text descriptionText = descriptionRect.GetComponent<TMP_Text>();
        descriptionText.color = new Color(0.94f, 0.96f, 1f);
        descriptionText.fontStyle = FontStyles.Normal;
        descriptionText.alignment = TextAlignmentOptions.MidlineLeft;
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMin = 16f;
        descriptionText.fontSizeMax = 20f;
        descriptionText.raycastTarget = false;
    }

    private static void SetCentered(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private void ConfigureStartButtonHover(RectTransform buttonRect, Image buttonImage, Button button)
    {
        var colors = button.colors;
        colors.normalColor = new Color(0.05f, 0.43f, 0.78f, 1f);
        colors.highlightedColor = new Color(0.12f, 0.62f, 1f, 1f);
        colors.pressedColor = new Color(0.03f, 0.32f, 0.62f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        var eventTrigger = button.gameObject.AddComponent<EventTrigger>();
        AddPointerEvent(eventTrigger, EventTriggerType.PointerEnter, _ =>
        {
            buttonRect.localScale = Vector3.one * 1.06f;
            buttonImage.color = colors.highlightedColor;
        });
        AddPointerEvent(eventTrigger, EventTriggerType.PointerExit, _ =>
        {
            buttonRect.localScale = Vector3.one;
            buttonImage.color = colors.normalColor;
        });
    }

    private static void AddPointerEvent(EventTrigger trigger, EventTriggerType eventType, UnityEngine.Events.UnityAction<BaseEventData> action)
    {
        var entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(action);
        trigger.triggers.Add(entry);
    }

    public void ShowStageDialog(string titleText, string instructionText)
    {
        if (menuCanvasRoot == null)
            return;

        statusChecklistWasActive = statusCanvas != null && statusCanvas.activeSelf;
        wireChecklistWasActive = WireTestManager.Instance != null && WireTestManager.Instance.IsCableActivityActive;
        if (statusCanvas != null) statusCanvas.SetActive(false);
        WireTestManager.Instance?.SetChecklistVisible(false);

        if (instructionRoutine != null)
        {
            StopCoroutine(instructionRoutine);
            instructionRoutine = null;
        }
        if (instructionPanel != null)
        {
            Destroy(instructionPanel);
            instructionPanel = null;
        }

        if (playerController == null)
            playerController = FindFirstObjectByType<KeyboardVRCameraController>(FindObjectsInactive.Include);
        playerController?.SetGameplayInputActive(false);
        DesktopCliHelpOverlay.SetGameplayPaused(true);
        if (stageDialog != null)
            Destroy(stageDialog);

        var canvas = menuCanvasRoot.GetComponent<Canvas>();
        if (canvas != null)
            canvas.sortingOrder = 200;

        var panel = CreateRect("Stage Instruction Dialog", menuCanvasRoot);
        stageDialog = panel.gameObject;
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1080f, 700f);
        panel.anchoredPosition = Vector2.zero;

        var background = stageDialog.AddComponent<Image>();
        background.color = new Color(0.025f, 0.055f, 0.1f, 0.98f);

        var headingRect = CreateRect("Dialog Title", panel);
        headingRect.anchorMin = new Vector2(0.06f, 0.82f);
        headingRect.anchorMax = new Vector2(0.94f, 0.96f);
        headingRect.offsetMin = Vector2.zero;
        headingRect.offsetMax = Vector2.zero;
        var heading = headingRect.gameObject.AddComponent<TextMeshProUGUI>();
        heading.text = titleText;
        heading.font = TMP_Settings.defaultFontAsset;
        heading.fontSize = 38f;
        heading.fontStyle = FontStyles.Bold;
        heading.alignment = TextAlignmentOptions.Center;
        heading.color = Color.white;
        heading.raycastTarget = false;

        var bodyRect = CreateRect("Dialog Instructions", panel);
        bodyRect.anchorMin = new Vector2(0.08f, 0.31f);
        bodyRect.anchorMax = new Vector2(0.92f, 0.76f);
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = Vector2.zero;
        var body = bodyRect.gameObject.AddComponent<TextMeshProUGUI>();
        body.text = instructionText;
        body.font = TMP_Settings.defaultFontAsset;
        body.fontSize = 27f;
        body.enableAutoSizing = true;
        body.fontSizeMin = 22f;
        body.fontSizeMax = 27f;
        body.alignment = TextAlignmentOptions.TopLeft;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.color = new Color(0.88f, 0.93f, 1f, 1f);
        body.raycastTarget = false;

        var hintRect = CreateRect("Continue Hint", panel);
        hintRect.anchorMin = new Vector2(0.06f, 0.2f);
        hintRect.anchorMax = new Vector2(0.94f, 0.27f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;
        var hint = hintRect.gameObject.AddComponent<TextMeshProUGUI>();
        hint.text = "Lee los pasos y pulsa Continuar para volver a la práctica.";
        hint.font = TMP_Settings.defaultFontAsset;
        hint.fontSize = 20f;
        hint.fontStyle = FontStyles.Bold;
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(0.4f, 0.75f, 1f, 1f);
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.raycastTarget = false;

        var continueRect = CreateRect("Continue Button", panel);
        continueRect.anchorMin = new Vector2(0.5f, 0.075f);
        continueRect.anchorMax = new Vector2(0.5f, 0.075f);
        continueRect.sizeDelta = new Vector2(280f, 60f);
        var continueImage = continueRect.gameObject.AddComponent<Image>();
        continueImage.color = new Color(0.05f, 0.43f, 0.78f, 1f);
        Button continueButton = continueRect.gameObject.AddComponent<Button>();
        continueButton.targetGraphic = continueImage;
        continueButton.onClick.AddListener(CloseStageDialog);
        var continueLabel = CreateText("Continue Label", continueRect, "Continuar", 26);
        continueLabel.anchorMin = Vector2.zero;
        continueLabel.anchorMax = Vector2.one;
        continueLabel.offsetMin = Vector2.zero;
        continueLabel.offsetMax = Vector2.zero;
        continueLabel.GetComponent<TextMeshProUGUI>().color = Color.white;
        continueLabel.GetComponent<TextMeshProUGUI>().raycastTarget = false;
    }

    private void CloseStageDialog()
    {
        if (stageDialog != null)
            Destroy(stageDialog);
        stageDialog = null;

        if (statusCanvas != null) statusCanvas.SetActive(statusChecklistWasActive);
        WireTestManager.Instance?.SetChecklistVisible(wireChecklistWasActive);
        statusChecklistWasActive = false;
        wireChecklistWasActive = false;

        if (experienceStarted)
        {
            playerController?.SetGameplayInputActive(true);
            DesktopCliHelpOverlay.SetGameplayPaused(false);
        }
    }

    private void StartExperience()
    {
        if (experienceStarted)
            return;

        experienceStarted = true;
        if (menuPanel != null) menuPanel.SetActive(false);
        if (playerController == null)
            playerController = FindFirstObjectByType<KeyboardVRCameraController>(FindObjectsInactive.Include);
        playerController?.SetGameplayInputActive(true);
        ShowTasksAfterWelcome();
    }

    private void ShowTasksAfterWelcome()
    {
        if (statusCanvas != null)
        {
            PositionStatusPanel();
            ArrangeStatusInColumn();
            statusCanvas.SetActive(true);
            if (InitialTestManager.Instance != null)
                InitialTestManager.Instance.ShowMarkerStage();
            ShowInstruction("Desplázate hasta los carteles A, B y C.", 8f);
        }
    }

    public void ResetActivityState()
    {
        movementInstructionShown = false;
        wiringInstructionShown = false;

        if (instructionRoutine != null)
        {
            StopCoroutine(instructionRoutine);
            instructionRoutine = null;
        }
        if (instructionPanel != null)
        {
            Destroy(instructionPanel);
            instructionPanel = null;
        }
        if (stageDialog != null)
        {
            Destroy(stageDialog);
            stageDialog = null;
        }

        if (statusCanvas != null && experienceStarted)
        {
            PositionStatusPanel();
            ArrangeStatusInColumn();
            statusCanvas.SetActive(true);
            ShowInstruction("Desplázate hasta los carteles A, B y C.", 8f);
        }
    }

    private void PositionStatusPanel()
    {
        if (InitialTestManager.Instance != null)
            InitialTestManager.Instance.StandardizeChecklistLayout();
    }

    private void ArrangeStatusInColumn()
    {
        if (InitialTestManager.Instance != null)
            InitialTestManager.Instance.StandardizeChecklistLayout();
    }

    private void CheckInstructionProgress()
    {
        var panel = statusCanvas != null ? statusCanvas.transform.Find("ToastPanel") : null;
        if (panel == null)
            return;

        if (!movementInstructionShown && AreTogglesComplete(panel, "ToggleA", "ToggleB", "ToggleC"))
        {
            movementInstructionShown = true;
            ShowInstruction("Ve al punto D. Allí, mueve el objeto y gíralo en los ejes X e Y.", 9f);
        }

        if (!wiringInstructionShown && AreTogglesComplete(panel, "Toggle Movimiento", "Toggle RotacionX", "Toggle RotacionY"))
        {
            wiringInstructionShown = true;
            ShowInstruction("¡Prueba de acciones completada! Ve al punto E para iniciar el test de cableado.", 9f);
        }
    }

    public void NotifyChecklistChanged()
    {
        CheckInstructionProgress();
    }

    private static bool AreTogglesComplete(Transform panel, params string[] names)
    {
        foreach (var name in names)
        {
            var item = panel.Find(name);
            var toggle = item != null ? item.GetComponent<Toggle>() : null;
            if (toggle == null || !toggle.isOn)
                return false;
        }

        return true;
    }

    private void ShowInstruction(string message, float duration)
    {
        if (menuCanvasRoot == null || !experienceStarted)
            return;

        if (instructionRoutine != null)
            StopCoroutine(instructionRoutine);
        if (instructionPanel != null)
            Destroy(instructionPanel);

        var toastRect = CreateRect("Temporary Instruction", menuCanvasRoot);
        toastRect.anchorMin = new Vector2(0.5f, 1f);
        toastRect.anchorMax = new Vector2(0.5f, 1f);
        toastRect.pivot = new Vector2(0.5f, 1f);
        toastRect.sizeDelta = new Vector2(600f, 112f);
        toastRect.anchoredPosition = new Vector2(0f, -22f);

        var background = toastRect.gameObject.AddComponent<Image>();
        background.color = new Color(0.025f, 0.055f, 0.1f, 0.92f);
        background.raycastTarget = false;

        var messageRect = CreateRect("Instruction Text", toastRect);
        messageRect.anchorMin = Vector2.zero;
        messageRect.anchorMax = Vector2.one;
        messageRect.offsetMin = new Vector2(30f, 18f);
        messageRect.offsetMax = new Vector2(-30f, -18f);

        var text = messageRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = message;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 25f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.color = Color.white;
        text.raycastTarget = false;

        instructionPanel = toastRect.gameObject;
        instructionRoutine = StartCoroutine(HideInstructionAfterDelay(instructionPanel, duration));
    }

    private IEnumerator HideInstructionAfterDelay(GameObject panel, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (panel != null)
            Destroy(panel);
        if (instructionPanel == panel)
            instructionPanel = null;
        instructionRoutine = null;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        var gameObject = new GameObject(objectName, typeof(RectTransform));
        var rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform CreateText(string objectName, Transform parent, string value, int fontSize)
    {
        var rect = CreateRect(objectName, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        return rect;
    }
}
