
using UnityEngine;

[DefaultExecutionOrder(1050)]
public class BridgeController : MonoBehaviour
{
    [Header("References")]
    public LoopManager loopManager;
    public Transform bridge;

    [Header("Bridge Settings")]
    public float retractedLength = 0.4f;
    public float extendedLength = 10f;

    [Min(0.1f)]
    public float extensionDuration = 4f;

    [Header("Bridge Appearance")]
    public Renderer bridgeRenderer;
    public Material normalBridgeMaterial;
    public Material anchoredMaterial;
    public Material anchoredBridgeMaterial;

    [Header("Control Panel Appearance")]
    public Renderer[] panelRenderers;
    public Material inactiveMaterial;
    public Material activeMaterial;

    private Vector3 bridgeStart;
    private Vector3 bridgeDirection;
    private Vector3 originalScale;

    private float currentLength;
    private bool extensionRequested;
    private bool isAnchored;
    private bool initialized;

    private int lastLoopCount;

    public bool IsAnchored => isAnchored;

    public bool IsExtended =>
        initialized &&
        currentLength >= extendedLength - 0.001f;

    public bool CanActivate =>
        initialized &&
        isActiveAndEnabled &&
        !extensionRequested &&
        !isAnchored;

    public float ExtensionProgress =>
        Mathf.InverseLerp(
            retractedLength,
            extendedLength,
            currentLength
        );

    private void Start()
    {
        if (loopManager == null ||
            bridge == null)
        {
            Debug.LogError(
                "Bridge references are missing.",
                this
            );

            enabled = false;
            return;
        }

        if (retractedLength <= 0f ||
            extendedLength <= retractedLength)
        {
            Debug.LogError(
                "Invalid bridge lengths.",
                this
            );

            enabled = false;
            return;
        }

        if (bridgeRenderer == null)
        {
            bridgeRenderer =
                bridge.GetComponent<Renderer>();
        }

        // Store bridge geometry
        originalScale = bridge.localScale;

        bridgeDirection = bridge.forward;

        bridgeStart = bridge.position -
            bridgeDirection * (retractedLength * 0.5f);

        lastLoopCount = loopManager.LoopCount;

        currentLength = retractedLength;

        extensionRequested = false;
        isAnchored = false;
        initialized = true;

        ApplyBridgeLength();
        UpdateAppearance();
    }

    private void LateUpdate()
    {
        if (loopManager.LoopCount != lastLoopCount)
        {
            lastLoopCount = loopManager.LoopCount;

            ResetBridge();

            return;
        }

        if (isAnchored)
        {
            return;
        }

        if (loopManager.playerReset != null &&
            !loopManager.playerReset.HasControl)
        {
            return;
        }

        if (!extensionRequested || IsExtended)
        {
            return;
        }

        float extensionSpeed =
            (extendedLength - retractedLength) /
            Mathf.Max(0.1f, extensionDuration);

        currentLength = Mathf.MoveTowards(
            currentLength,
            extendedLength,
            extensionSpeed * Time.deltaTime
        );

        ApplyBridgeLength();

        // Update panel when the bridge is fully extended
        if (IsExtended)
        {
            UpdateAppearance();

            Debug.Log(
                "Bridge fully extended.",
                this
            );
        }
    }

    public bool TryActivate()
    {
        if (!CanActivate)
        {
            return false;
        }

        extensionRequested = true;

        UpdateAppearance();

        Debug.Log(
            "Bridge extension started.",
            this
        );

        return true;
    }

    public bool TryAnchor()
    {
        // Only fully extended bridges can be anchored
        if (!initialized ||
            !isActiveAndEnabled ||
            isAnchored ||
            !extensionRequested ||
            !IsExtended)
        {
            return false;
        }

        isAnchored = true;

        currentLength = extendedLength;

        ApplyBridgeLength();
        UpdateAppearance();

        Debug.Log(
            "Bridge anchored.",
            this
        );

        return true;
    }

    public bool TryUnanchor()
    {
        if (!initialized || !isAnchored)
        {
            return false;
        }

        isAnchored = false;

        UpdateAppearance();

        Debug.Log(
            "Bridge unanchored.",
            this
        );

        return true;
    }

    public void ResetBridge()
    {
        if (!initialized)
        {
            return;
        }

        if (isAnchored)
        {
            return;
        }

        extensionRequested = false;

        currentLength = retractedLength;

        ApplyBridgeLength();
        UpdateAppearance();

        Debug.Log(
            "Bridge retracted by time reset.",
            this
        );
    }

    private void ApplyBridgeLength()
    {

        bridge.localScale = new Vector3(
            originalScale.x,
            originalScale.y,
            currentLength
        );

        bridge.position = bridgeStart +
            bridgeDirection * (currentLength * 0.5f);

        Physics.SyncTransforms();
    }

    private void UpdateAppearance()
    {
        // Bridge appearance
        if (bridgeRenderer != null)
        {
            Material targetBridgeMaterial =
                isAnchored
                    ? (anchoredBridgeMaterial != null
                        ? anchoredBridgeMaterial
                        : anchoredMaterial)
                    : normalBridgeMaterial;

            if (targetBridgeMaterial != null)
            {
                bridgeRenderer.sharedMaterial =
                    targetBridgeMaterial;
            }
        }

        // Control panel appearance
        Material panelMaterial = inactiveMaterial;

        if (isAnchored)
        {
            panelMaterial = anchoredMaterial;
        }
        else if (IsExtended)
        {
            panelMaterial = activeMaterial;
        }

        if (panelRenderers == null ||
            panelMaterial == null)
        {
            return;
        }

        foreach (Renderer panelRenderer
            in panelRenderers)
        {
            if (panelRenderer != null)
            {
                panelRenderer.sharedMaterial =
                    panelMaterial;
            }
        }
    }
}

