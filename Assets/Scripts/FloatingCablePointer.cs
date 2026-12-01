using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shows a small floating arrow over the RJ45 cable during activity E.</summary>
public sealed class FloatingCablePointer : MonoBehaviour
{
    private static FloatingCablePointer instance;
    private static Material arrowMaterial;

    private Transform cable;
    private SnapToRack cableSnap;
    private GameObject arrow;
    private bool activityRequested;
    private float startTime;

    public static void SetActivityVisible(bool visible)
    {
        if (!visible)
        {
            if (instance != null) instance.activityRequested = false;
            return;
        }

        if (instance == null)
        {
            instance = FindFirstObjectByType<FloatingCablePointer>(FindObjectsInactive.Include);
            if (instance == null)
                instance = new GameObject("Floating RJ45 Cable Pointer").AddComponent<FloatingCablePointer>();
        }

        instance.activityRequested = true;
        instance.FindCable();
        instance.BuildArrow();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        startTime = Time.time;
        FindCable();
        BuildArrow();
    }

    private void FindCable()
    {
        GameObject cableObject = GameObject.Find("RJ45");
        if (cableObject == null) return;

        cable = cableObject.transform;
        cableSnap = cableObject.GetComponent<SnapToRack>();
    }

    private void BuildArrow()
    {
        if (arrow != null) return;

        arrow = new GameObject("RJ45 Pointer Arrow");
        arrow.transform.SetParent(transform, false);
        CreateArrowPart("Arrow Stem", new Vector3(0f, -0.06f, 0f), Vector3.zero,
            new Vector3(0.055f, 0.28f, 0.055f));
        CreateArrowPart("Arrow Head Left", new Vector3(-0.055f, -0.22f, 0f),
            new Vector3(0f, 0f, 35f), new Vector3(0.04f, 0.18f, 0.055f));
        CreateArrowPart("Arrow Head Right", new Vector3(0.055f, -0.22f, 0f),
            new Vector3(0f, 0f, -35f), new Vector3(0.04f, 0.18f, 0.055f));
        arrow.SetActive(false);
    }

    private void CreateArrowPart(string partName, Vector3 localPosition, Vector3 localRotation, Vector3 localScale)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(arrow.transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localEulerAngles = localRotation;
        part.transform.localScale = localScale;

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null) Destroy(partCollider);

        MeshRenderer renderer = part.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = CreateArrowMaterial();
    }

    private static Material CreateArrowMaterial()
    {
        if (arrowMaterial != null) return arrowMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        arrowMaterial = new Material(shader)
        {
            color = new Color(0.12f, 0.85f, 1f, 1f),
            name = "RJ45 Pointer Cyan"
        };
        if (arrowMaterial.HasProperty("_BaseColor")) arrowMaterial.SetColor("_BaseColor", arrowMaterial.color);
        if (arrowMaterial.HasProperty("_Color")) arrowMaterial.SetColor("_Color", arrowMaterial.color);
        return arrowMaterial;
    }

    private void Update()
    {
        if (!activityRequested)
        {
            SetArrowActive(false);
            return;
        }

        if (cable == null) FindCable();
        if (cable == null)
        {
            SetArrowActive(false);
            return;
        }

        WireTestManager manager = WireTestManager.Instance;
        if (manager != null && (!manager.IsCableActivityActive ||
                                (manager.miToggleW != null && manager.miToggleW.isOn)))
        {
            SetArrowActive(false);
            return;
        }

        if (cableSnap != null && (cableSnap.IsBeingGrabbed || cableSnap.IsConnectedToPort))
        {
            SetArrowActive(false);
            return;
        }

        SetArrowActive(true);
        Collider cableCollider = cable.GetComponentInChildren<Collider>();
        Vector3 cablePosition = cableCollider != null ? cableCollider.bounds.center : cable.position;
        float height = cableCollider != null ? cableCollider.bounds.extents.y + 0.52f : 0.65f;
        transform.position = cablePosition + Vector3.up * (height + Mathf.Sin((Time.time - startTime) * 2.5f) * 0.07f);

        Camera playerCamera = Camera.main;
        if (playerCamera != null)
        {
            Vector3 towardCamera = playerCamera.transform.position - transform.position;
            towardCamera.y = 0f;
            if (towardCamera.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(towardCamera.normalized, Vector3.up);
        }
    }

    private void SetArrowActive(bool active)
    {
        if (arrow != null && arrow.activeSelf != active)
            arrow.SetActive(active);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (arrowMaterial != null)
        {
            Destroy(arrowMaterial);
            arrowMaterial = null;
        }
    }
}
