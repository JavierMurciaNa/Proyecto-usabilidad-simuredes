using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared placement and typography for the activity checklists.</summary>
public static class ChecklistLayout
{
    public static void Apply(Canvas canvas, string[] firstStageRows, string[] secondStageRows)
    {
        if (canvas == null) return;

        Camera camera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (camera != null)
        {
            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            canvas.transform.SetParent(camera.transform, false);
            // Keep the checklist beside the left edge of the view, at a readable size.
            canvas.transform.localPosition = new Vector3(-0.75f, 0.38f, 1.5f);
            canvas.transform.localRotation = Quaternion.identity;
            canvas.transform.localScale = Vector3.one * 0.0008f;
            canvas.worldCamera = camera;
            if (canvasRect != null) canvasRect.sizeDelta = new Vector2(1500f, 900f);
        }

        RectTransform panel = canvas.transform.Find("ToastPanel") as RectTransform;
        if (panel == null) return;

        panel.anchorMin = new Vector2(0f, 1f);
        panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(18f, -18f);
        panel.sizeDelta = new Vector2(760f, 790f);

        foreach (Text text in panel.GetComponentsInChildren<Text>(true))
        {
            if (text.text == "Prueba de desplazamiento" ||
                text.text == "Prueba de interacción" ||
                text.text == "Prueba de cableado")
            {
                RectTransform title = text.rectTransform;
                title.anchorMin = new Vector2(0f, 1f);
                title.anchorMax = new Vector2(0f, 1f);
                title.pivot = new Vector2(0f, 1f);
                title.anchoredPosition = new Vector2(24f, -24f);
                title.sizeDelta = new Vector2(712f, 72f);
                text.fontSize = 52;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 42;
                text.resizeTextMaxSize = 52;
                text.alignment = TextAnchor.MiddleCenter;
                text.raycastTarget = false;
            }
            else if (text.text.StartsWith("Toma los bloques"))
            {
                // The checklist is self-explanatory; detailed steps live in F1 help.
                text.gameObject.SetActive(false);
            }
        }

        PlaceRows(panel, firstStageRows);
        PlaceRows(panel, secondStageRows);
    }

    private static void PlaceRows(Transform panel, string[] rowNames)
    {
        if (rowNames == null) return;
        for (int index = 0; index < rowNames.Length; index++)
        {
            RectTransform row = panel.Find(rowNames[index]) as RectTransform;
            if (row == null) continue;

            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 0.5f);
            row.anchoredPosition = new Vector2(26f, -142f - index * 104f);
            row.sizeDelta = new Vector2(690f, 82f);

            Toggle toggle = row.GetComponent<Toggle>();
            if (toggle == null) continue;

            PlaceGraphic(toggle.targetGraphic, new Vector2(26f, 0f), 48f);
            PlaceGraphic(toggle.graphic, new Vector2(26f, 0f), 36f);

            Text label = toggle.GetComponentInChildren<Text>(true);
            if (label == null) continue;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(0f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(68f, 0f);
            labelRect.sizeDelta = new Vector2(600f, 72f);
            label.fontSize = 42;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 34;
            label.resizeTextMaxSize = 42;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
        }
    }

    private static void PlaceGraphic(Graphic graphic, Vector2 position, float size)
    {
        if (graphic == null) return;
        RectTransform rect = graphic.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);
    }
}
