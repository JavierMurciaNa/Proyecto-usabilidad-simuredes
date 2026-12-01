using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;
using System.Collections;
using UnityEngine.InputSystem;
using System.Text.RegularExpressions;
using System.Collections.Generic;

/// <summary>Muestra la sesión Telnet y envía los comandos escritos en la interfaz.</summary>
public class TelnetUI : MonoBehaviour
{
    public int maxOutputChars = 10000;

    public TelnetClient telnetClient;
    public TMP_Text outputText;
    public TMP_InputField inputField;
    public ScrollRect scrollRect;

    private StringBuilder cliBuffer   = new StringBuilder(); // texto crudo
    private StringBuilder cleanBuffer = new StringBuilder(); // texto ya limpio

    public static System.Action<bool> OnCapsChanged;
    private bool capsActive = false;
    private readonly List<string> commandHistory = new List<string>();
    private int historyOffset = -1;
    private string historyDraft = string.Empty;
    private bool diagnosticHintShown;
    private string latestCommandOutput = string.Empty;

    private static readonly Regex RxCsi    = new Regex(@"\x1B\[[0-9;?]*[@-~]", RegexOptions.Compiled);
    private static readonly Regex RxOsc    = new Regex(@"\x1B].[^\x1B]*\x07",  RegexOptions.Compiled);
    private static readonly Regex RxEsc    = new Regex(@"\x1B.",               RegexOptions.Compiled);
    private static readonly Regex RxCtrl   = new Regex(@"[\x00-\x08\x0B\x0C\x0E-\x1F]", RegexOptions.Compiled);
    private static readonly Regex RxCc     = new Regex(@"[\p{Cc}&&[^\n\t]]",  RegexOptions.Compiled);
    private static readonly Regex RxMultiN = new Regex(@"\n{3,}",              RegexOptions.Compiled);

    private bool _pendingUIUpdate = false;
    public float uiRefreshRate = 0.05f; // máximo 20 refrescos por segundo

    void Start()
    {
        inputField.ActivateInputField();
    }

    void OnEnable()
    {
        telnetClient.OnDataReceived.AddListener(AppendOutput);
        inputField.onSubmit.AddListener(OnSubmit);
        inputField.ActivateInputField();
        StartCoroutine(UIRefreshLoop());
        StartCoroutine(MaintainFocus());
    }

    void OnDisable()
    {
        telnetClient.OnDataReceived.RemoveListener(AppendOutput);
        inputField.onSubmit.RemoveListener(OnSubmit);
        StopAllCoroutines();
    }

    private void Update()
    {
        if (inputField == null || !inputField.isFocused || Keyboard.current == null) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame && commandHistory.Count > 0)
        {
            if (historyOffset < 0) historyDraft = inputField.text;
            historyOffset = Mathf.Min(historyOffset + 1, commandHistory.Count - 1);
            inputField.text = commandHistory[commandHistory.Count - 1 - historyOffset];
            inputField.caretPosition = inputField.text.Length;
        }
        else if (Keyboard.current.downArrowKey.wasPressedThisFrame && historyOffset >= 0)
        {
            historyOffset--;
            inputField.text = historyOffset < 0
                ? historyDraft
                : commandHistory[commandHistory.Count - 1 - historyOffset];
            inputField.caretPosition = inputField.text.Length;
        }
    }

    IEnumerator MaintainFocus()
{
    while (true)
    {
        if (!inputField.isFocused)
        {
            yield return new WaitForSeconds(0.3f); // evita spam
            inputField.ActivateInputField();
            inputField.caretPosition = inputField.text.Length;
        }
        yield return null;
    }
}

    public void AppendOutput(string text)
    {
        cliBuffer.Append(text);

        string newClean = CleanTelnetText(text); // ← solo el texto nuevo
        cleanBuffer.Append(newClean);
        latestCommandOutput += newClean;
        if (latestCommandOutput.Length > 800)
            latestCommandOutput = latestCommandOutput.Substring(latestCommandOutput.Length - 800);
        AppendCommandDiagnosticHint();

        // Limitar tamaño de ambos buffers
        if (cliBuffer.Length > maxOutputChars)
        {
            int excess = cliBuffer.Length - maxOutputChars;
            cliBuffer.Remove(0, excess);

            if (excess < cleanBuffer.Length)
                cleanBuffer.Remove(0, excess);
            else
                cleanBuffer.Clear();
        }

        _pendingUIUpdate = true;
    }

    private void AppendCommandDiagnosticHint()
    {
        if (diagnosticHintShown) return;
        string output = latestCommandOutput;
        string hint = null;
        if (output.IndexOf("% Invalid input", System.StringComparison.OrdinalIgnoreCase) >= 0)
            hint = "Ayuda: el símbolo ^ marca dónde falla. Revisa la sintaxis y el modo actual del equipo.";
        else if (output.IndexOf("% Incomplete command", System.StringComparison.OrdinalIgnoreCase) >= 0)
            hint = "Ayuda: faltan argumentos. Escribe ? después del comando para ver las opciones.";
        else if (output.IndexOf("% Ambiguous command", System.StringComparison.OrdinalIgnoreCase) >= 0)
            hint = "Ayuda: escribe más letras del comando para que el equipo pueda identificarlo.";
        else if (output.IndexOf("Unknown command", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 output.IndexOf("Unrecognized command", System.StringComparison.OrdinalIgnoreCase) >= 0)
            hint = "Ayuda: ese comando no está disponible para este equipo o modo.";

        if (hint == null) return;
        cleanBuffer.Append("\n[Guía] ").Append(hint).Append('\n');
        diagnosticHintShown = true;
    }

    IEnumerator UIRefreshLoop()
    {
        var wait = new WaitForSeconds(uiRefreshRate);
        while (true)
        {
            if (_pendingUIUpdate)
            {
                _pendingUIUpdate = false;
                outputText.SetText(cleanBuffer); // ← SetText evita allocations extra de TMP

                // Espera un frame para que el layout esté listo antes del scroll
                yield return null;
                scrollRect.verticalNormalizedPosition = 0f;
            }
            yield return wait;
        }
    }

    string CleanTelnetText(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        // 1) Eliminar secuencias CSI/ANSI
        input = RxCsi.Replace(input, string.Empty);
        // 2) Eliminar OSC y secuencias ESC simples
        input = RxOsc.Replace(input, string.Empty);
        input = RxEsc.Replace(input, string.Empty);
        // 3) Remover caracteres de control no imprimibles
        input = RxCtrl.Replace(input, string.Empty);
        input = RxCc.Replace(input, string.Empty);
        // 4) Normalizar saltos de línea
        input = input.Replace("\r\n", "\n").Replace("\r", "\n");
        // 5) Colapsar múltiples saltos de línea
        input = RxMultiN.Replace(input, "\n\n");

        return input;
    }

    public void SendCommand(string rawCommand)
    {
        bool isPureEnter = rawCommand == "\r" || rawCommand == "\n" || rawCommand == "\r\n";
        string command = isPureEnter ? "" : rawCommand.TrimEnd('\r', '\n');

        if (!string.IsNullOrWhiteSpace(command))
        {
            commandHistory.Add(command);
            if (commandHistory.Count > 100) commandHistory.RemoveAt(0);
        }
        historyOffset = -1;
        historyDraft = string.Empty;
        diagnosticHintShown = false;
        latestCommandOutput = string.Empty;

        // Limitar tamaño del buffer
        if (cliBuffer.Length > maxOutputChars)
        {
            int excess = cliBuffer.Length - maxOutputChars;
            cliBuffer.Remove(0, excess);

            if (excess < cleanBuffer.Length)
                cleanBuffer.Remove(0, excess);
            else
                cleanBuffer.Clear();
        }

        try
        {
            // IMPORTANTE: TelnetClient agregará CRLF
            telnetClient?.Send(command);
        }
        catch (System.Exception ex)
        {
            AppendOutput($"[Telnet] Error enviando: {ex.Message}\n");
        }

        inputField.text = "";
        inputField.ActivateInputField();
    }

    void OnSubmit(string text)
    {
        if (string.IsNullOrEmpty(text))
            SendCommand("\r");
        else
            SendCommand(text + "\r");
    }

    public void InsertExampleCommand(string command)
    {
        if (inputField == null || string.IsNullOrWhiteSpace(command)) return;
        inputField.text = command;
        inputField.caretPosition = command.Length;
        inputField.ActivateInputField();
        historyOffset = -1;
        historyDraft = string.Empty;
    }

    public void VirtualKeyPress(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        switch (key.ToLower())
        {
            case "caps":
                capsActive = !capsActive;
                OnCapsChanged?.Invoke(capsActive);
                return;

            case "entrar":
                if (string.IsNullOrEmpty(inputField.text))
                    SendCommand("\r");
                else
                    SendCommand(inputField.text + "\r");
                return;

            case "retroceso":
                if (inputField.text.Length > 0)
                    inputField.text = inputField.text.Substring(0, inputField.text.Length - 1);
                break;

            case "espacio":
                inputField.text += " ";
                break;

            case "←":
                if (inputField.caretPosition > 0)
                    inputField.caretPosition--;
                return;

            case "→":
                if (inputField.caretPosition < inputField.text.Length)
                    inputField.caretPosition++;
                return;

            default:
                string value = capsActive ? ApplyCaps(key) : key;
                inputField.text += value;
                break;
        }

        inputField.caretPosition = inputField.text.Length;
    }

    static string ApplyCaps(string value)
    {
        switch (value)
        {
            case "1": return "!";
            case "2": return "@";
            case "3": return "#";
            case "4": return "$";
            case "5": return "%";
            case "6": return "^";
            case "7": return "&";
            case "8": return "*";
            case "9": return "(";
            case "0": return ")";
        }
        return value.ToUpper();
    }

    public void ClearOutput()
    {
        cliBuffer.Clear();
        cleanBuffer.Clear();
        latestCommandOutput = string.Empty;
        diagnosticHintShown = false;
    }
}
