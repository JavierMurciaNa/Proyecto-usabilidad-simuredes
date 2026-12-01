using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

/// <summary>
/// Contextual desktop help and control reference, created at runtime.
/// </summary>
public sealed class DesktopCliHelpOverlay : MonoBehaviour
{
    private static DesktopCliHelpOverlay instance;

    private GameObject helpPanel;
    private TMP_Text toggleLabel;
    private TMP_Text titleLabel;
    private TMP_Text bodyLabel;
    private TMP_Text introLabel;
    private RectTransform controlsRowsRoot;
    private GameObject examplesPanel;
    private GameObject helpToggle;
    private bool gameplayPaused;
    private bool cliActive;
    private string currentHelpTitle = string.Empty;

    public static DesktopCliHelpOverlay EnsureCreated()
    {
        if (instance != null) return instance;

        var root = new GameObject("Desktop CLI Help Overlay", typeof(RectTransform));
        instance = root.AddComponent<DesktopCliHelpOverlay>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        BuildUI();
        gameObject.SetActive(false);
    }

    public void SetActivityVisible(bool visible)
    {
        gameObject.SetActive(visible);
        if (helpToggle != null) helpToggle.SetActive(visible);
        if (visible) SetVisible(false);
        if (visible) gameplayPaused = false;
    }

    public static void SetGameplayPaused(bool paused)
    {
        if (instance == null) return;
        instance.gameplayPaused = paused;
        if (instance.helpToggle != null) instance.helpToggle.SetActive(!paused);
        if (paused) instance.SetVisible(false);
    }

    public void SetCliControls(bool cliActive)
    {
        this.cliActive = cliActive;
        RefreshControlReference();
    }

    public void ShowActivityHelp(string title, string instructions)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (helpToggle != null) helpToggle.SetActive(true);
        currentHelpTitle = title ?? string.Empty;
        if (titleLabel != null) titleLabel.text = title;
        if (bodyLabel != null) bodyLabel.text = instructions;
        if (examplesPanel != null)
            examplesPanel.SetActive(title.IndexOf("CLI", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    title.IndexOf("Consola", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (introLabel != null)
            introLabel.text = examplesPanel != null && examplesPanel.activeSelf
                ? "Selecciona un ejemplo para insertarlo. Enter lo envía."
                : "Instrucciones y controles rápidos de esta actividad.";
        RefreshControlReference();
        SetVisible(false);
    }

    private void RefreshControlReference()
    {
        if (controlsRowsRoot == null) return;

        if (currentHelpTitle.IndexOf("CLI", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            currentHelpTitle.IndexOf("Consola", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            RenderControlRows(cliActive
                ? new[]
                {
                    new[] { "ENTER", "Enviar comando" },
                    new[] { "↑ / ↓", "Recorrer historial" },
                    new[] { "ESC", "Cerrar la consola" }
                }
                : new[]
                {
                    new[] { "ZONA F", "Aléjate y vuelve a entrar para abrir el CLI" },
                    new[] { "WASD / FLECHAS", "Moverse" },
                    new[] { "ESPACIO", "Saltar" },
                    new[] { "RATÓN", "Mirar alrededor" }
                });
        }
        else if (currentHelpTitle.IndexOf("cable", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 currentHelpTitle.IndexOf("punto E", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            RenderControlRows(new[]
            {
                new[] { "CLIC IZQ.", "Sujetar equipo o cable" },
                new[] { "RATÓN", "Apuntar al rack o al puerto" },
                new[] { "E", "Colocar o conectar con mira verde" },
                new[] { "WASD / FLECHAS", "Moverse por el laboratorio" },
                new[] { "ESPACIO", "Saltar" }
            });
        }
        else if (currentHelpTitle.IndexOf("interacción", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 currentHelpTitle.IndexOf("giros", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            RenderControlRows(new[]
            {
                new[] { "CLIC IZQ. + RATÓN", "Sujetar y mover" },
                new[] { "CLIC DER. + RATÓN", "Girar el equipo en X / Y" },
                new[] { "WASD / FLECHAS", "Moverse por el laboratorio" },
                new[] { "ESPACIO", "Saltar" },
                new[] { "ESC", "Liberar o recuperar el cursor" }
            });
        }
        else
        {
            RenderControlRows(new[]
            {
                new[] { "WASD / FLECHAS", "Moverse por el laboratorio" },
                new[] { "ESPACIO", "Saltar" },
                new[] { "RATÓN", "Mirar alrededor" },
                new[] { "ESC", "Liberar o recuperar el cursor" }
            });
        }
    }

    private void RenderControlRows(string[][] rows)
    {
        for (int i = controlsRowsRoot.childCount - 1; i >= 0; i--)
        {
            GameObject oldRow = controlsRowsRoot.GetChild(i).gameObject;
            oldRow.SetActive(false);
            Destroy(oldRow);
        }

        for (int i = 0; i < rows.Length; i++)
        {
            RectTransform row = CreateRect("Control Row " + i, controlsRowsRoot);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.sizeDelta = new Vector2(0f, 32f);
            row.anchoredPosition = new Vector2(0f, -i * 35f);
            Image rowBackground = row.gameObject.AddComponent<Image>();
            rowBackground.color = new Color(0.035f, 0.09f, 0.15f, 0.9f);
            rowBackground.raycastTarget = false;

            RectTransform key = CreateRect("Key", row);
            key.anchorMin = new Vector2(0f, 0.5f);
            key.anchorMax = new Vector2(0f, 0.5f);
            key.pivot = new Vector2(0f, 0.5f);
            key.sizeDelta = new Vector2(138f, 26f);
            key.anchoredPosition = new Vector2(4f, 0f);
            Image keyBackground = key.gameObject.AddComponent<Image>();
            keyBackground.color = new Color(0.08f, 0.26f, 0.4f, 1f);
            keyBackground.raycastTarget = false;

            TMP_Text keyText = CreateText("Key Label", key, rows[i][0], 14,
                new Color(0.72f, 0.9f, 1f));
            Stretch(keyText.rectTransform, 3f, 1f);
            keyText.alignment = TextAlignmentOptions.Center;
            keyText.fontStyle = FontStyles.Bold;
            keyText.enableAutoSizing = true;
            keyText.fontSizeMin = 11f;
            keyText.fontSizeMax = 14f;

            TMP_Text actionText = CreateText("Action Label", row, rows[i][1], 15,
                new Color(0.94f, 0.96f, 1f));
            actionText.rectTransform.anchorMin = new Vector2(0f, 0f);
            actionText.rectTransform.anchorMax = new Vector2(1f, 1f);
            actionText.rectTransform.offsetMin = new Vector2(150f, 1f);
            actionText.rectTransform.offsetMax = new Vector2(-4f, -1f);
            actionText.alignment = TextAlignmentOptions.MidlineLeft;
            actionText.enableAutoSizing = true;
            actionText.fontSizeMin = 12f;
            actionText.fontSizeMax = 15f;
        }
    }

    public void SetVisible(bool visible)
    {
        if (helpPanel == null) return;
        helpPanel.SetActive(visible);
        if (toggleLabel != null)
            toggleLabel.text = visible ? "Ayuda abierta  [F1]" : "Ayuda  [F1]";
    }

    public void ToggleFromShortcut()
    {
        ToggleHelp();
    }

    private void ToggleHelp()
    {
        if (!gameObject.activeInHierarchy || helpPanel == null) return;
        SetVisible(!helpPanel.activeSelf);
    }

    private void Update()
    {
        if (!gameplayPaused && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            ToggleHelp();
    }

    private void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        gameObject.AddComponent<GraphicRaycaster>();

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var button = CreateRect("Help Toggle", transform);
        helpToggle = button.gameObject;
        button.anchorMin = new Vector2(1f, 1f);
        button.anchorMax = new Vector2(1f, 1f);
        button.pivot = new Vector2(1f, 1f);
        button.anchoredPosition = new Vector2(-24f, -24f);
        button.sizeDelta = new Vector2(230f, 54f);
        var buttonImage = button.gameObject.AddComponent<Image>();
        buttonImage.color = new Color(0.06f, 0.31f, 0.52f, 0.97f);
        Button helpButton = button.gameObject.AddComponent<Button>();
        helpButton.targetGraphic = buttonImage;
        helpButton.onClick.AddListener(ToggleHelp);
        toggleLabel = CreateText("Help Toggle Label", button, "?  Ayuda  [F1]", 22, Color.white);
        Stretch(toggleLabel.rectTransform, 10f, 4f);
        toggleLabel.alignment = TextAlignmentOptions.Center;
        toggleLabel.raycastTarget = false;

        var panelRect = CreateRect("Activity Help Card", transform);
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-24f, -90f);
        panelRect.sizeDelta = new Vector2(500f, 740f);
        var panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.075f, 0.14f, 0.97f);
        helpPanel = panelRect.gameObject;

        titleLabel = CreateText("Title", panelRect, "AYUDA DE ACTIVIDAD", 26, new Color(0.43f, 0.82f, 1f));
        titleLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.9f);
        titleLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.98f);
        titleLabel.rectTransform.offsetMin = Vector2.zero;
        titleLabel.rectTransform.offsetMax = Vector2.zero;
        titleLabel.alignment = TextAlignmentOptions.MidlineLeft;
        titleLabel.fontStyle = FontStyles.Bold;

        introLabel = CreateText("Help Hint", panelRect,
            "Instrucciones y controles rápidos de esta actividad.", 17, new Color(0.88f, 0.92f, 0.98f));
        introLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.83f);
        introLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.89f);
        introLabel.rectTransform.offsetMin = Vector2.zero;
        introLabel.rectTransform.offsetMax = Vector2.zero;

        bodyLabel = CreateText("Activity Instructions", panelRect,
            "ROUTER / SWITCH\n" +
            "enable\n" +
            "configure terminal\n" +
            "interface g0/0\n" +
            "ip address 192.168.1.1 255.255.255.0\n" +
            "no shutdown  ·  end\n\n" +
            "VERIFICAR\n" +
            "show ip interface brief\n" +
            "ping 192.168.1.10\n\n" +
            "PC (VPCS)\n" +
            "ip 192.168.1.10/24 192.168.1.1\n" +
            "ping 192.168.1.1",
            18, new Color(0.93f, 0.95f, 0.98f));
        bodyLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.49f);
        bodyLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.81f);
        bodyLabel.rectTransform.offsetMin = Vector2.zero;
        bodyLabel.rectTransform.offsetMax = Vector2.zero;
        bodyLabel.alignment = TextAlignmentOptions.TopLeft;
        bodyLabel.textWrappingMode = TextWrappingModes.Normal;
        bodyLabel.enableAutoSizing = true;
        bodyLabel.fontSizeMin = 15f;
        bodyLabel.fontSizeMax = 18f;

        RectTransform controlsCard = CreateRect("Activity Controls Card", panelRect);
        controlsCard.anchorMin = new Vector2(0.04f, 0.17f);
        controlsCard.anchorMax = new Vector2(0.96f, 0.48f);
        controlsCard.offsetMin = Vector2.zero;
        controlsCard.offsetMax = Vector2.zero;
        Image controlsCardImage = controlsCard.gameObject.AddComponent<Image>();
        controlsCardImage.color = new Color(0.07f, 0.15f, 0.24f, 0.98f);
        controlsCardImage.raycastTarget = false;

        TMP_Text controlsHeading = CreateText("Controls Heading", controlsCard,
            "CONTROLES", 16, new Color(0.43f, 0.82f, 1f));
        controlsHeading.rectTransform.anchorMin = new Vector2(0.06f, 0.82f);
        controlsHeading.rectTransform.anchorMax = new Vector2(0.94f, 0.98f);
        controlsHeading.rectTransform.offsetMin = Vector2.zero;
        controlsHeading.rectTransform.offsetMax = Vector2.zero;
        controlsHeading.alignment = TextAlignmentOptions.MidlineLeft;
        controlsHeading.fontStyle = FontStyles.Bold;

        controlsRowsRoot = CreateRect("Activity Control Rows", controlsCard);
        controlsRowsRoot.anchorMin = new Vector2(0.06f, 0.06f);
        controlsRowsRoot.anchorMax = new Vector2(0.94f, 0.8f);
        controlsRowsRoot.offsetMin = Vector2.zero;
        controlsRowsRoot.offsetMax = Vector2.zero;

        examplesPanel = CreateRect("CLI Command Examples", panelRect).gameObject;
        RectTransform examplesRect = examplesPanel.GetComponent<RectTransform>();
        examplesRect.anchorMin = new Vector2(0.04f, 0.025f);
        examplesRect.anchorMax = new Vector2(0.96f, 0.16f);
        examplesRect.offsetMin = Vector2.zero;
        examplesRect.offsetMax = Vector2.zero;
        CreateExampleButton(examplesRect, "Interfaces", "show ip interface brief", 0);
        CreateExampleButton(examplesRect, "Configurar", "configure terminal", 1);
        CreateExampleButton(examplesRect, "Probar ping", "ping 192.168.1.10", 2);
        examplesPanel.SetActive(false);
    }

    private static void CreateExampleButton(RectTransform parent, string label, string command, int index)
    {
        RectTransform buttonRect = CreateRect("Example " + label, parent);
        buttonRect.anchorMin = new Vector2(index / 3f, 0.5f);
        buttonRect.anchorMax = new Vector2(index / 3f, 0.5f);
        buttonRect.pivot = new Vector2(0f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(4f, 0f);
        buttonRect.sizeDelta = new Vector2(112f, 42f);
        Image image = buttonRect.gameObject.AddComponent<Image>();
        image.color = new Color(0.05f, 0.43f, 0.78f, 1f);
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            TelnetUI cli = FindFirstObjectByType<TelnetUI>();
            if (cli != null) cli.InsertExampleCommand(command);
            if (instance != null) instance.SetVisible(false);
        });
        TMP_Text buttonLabel = CreateText("Label", buttonRect, label, 14, Color.white);
        Stretch(buttonLabel.rectTransform, 4f, 2f);
        buttonLabel.alignment = TextAlignmentOptions.Center;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, string value, int size, Color color)
    {
        var rect = CreateRect(name, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect, float horizontalPadding, float verticalPadding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        rect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
    }
}
