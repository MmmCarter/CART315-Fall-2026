
using UnityEngine;

[DefaultExecutionOrder(1060)]
public class SequenceSwitch : MonoBehaviour
{
    [Header("References")]
    public LoopManager loopManager;
    public GameObject barrier;

    [Header("Panel Appearance")]
    public Renderer[] panelRenderers;

    public Material inactiveMaterial;
    public Material activeMaterial;
    public Material anchoredMaterial;

    private bool isActivated;
    private bool isAnchored;
    private bool initialized;

    private int lastLoopCount;

    public bool IsActivated => isActivated;
    public bool IsAnchored => isAnchored;

    public bool CanActivate =>
        initialized &&
        isActiveAndEnabled &&
        !isActivated &&
        !isAnchored;

    private void Start()
    {
        if (loopManager == null ||
            barrier == null)
        {
            Debug.LogError(
                "Sequence Switch references are missing.",
                this
            );

            enabled = false;
            return;
        }

        lastLoopCount = loopManager.LoopCount;

        isActivated = false;
        isAnchored = false;
        initialized = true;

        ApplyState();
    }

    private void LateUpdate()
    {
        if (loopManager.LoopCount != lastLoopCount)
        {
            lastLoopCount = loopManager.LoopCount;

            ResetSwitch();
        }
    }

    public bool TryActivate()
    {
        if (!CanActivate)
        {
            return false;
        }

        isActivated = true;

        ApplyState();

        Debug.Log(
            gameObject.name + " activated.",
            this
        );

        return true;
    }

    public bool TryAnchor()
    {
        // The switch must be activated first
        if (!initialized ||
            !isActiveAndEnabled ||
            !isActivated ||
            isAnchored)
        {
            return false;
        }

        isAnchored = true;

        ApplyState();

        Debug.Log(
            gameObject.name + " anchored.",
            this
        );

        return true;
    }

    public bool TryUnanchor()
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            !isAnchored)
        {
            return false;
        }

        isAnchored = false;

        ApplyState();

        Debug.Log(
            gameObject.name + " unanchored.",
            this
        );

        return true;
    }

    public void ResetSwitch()
    {
        if (!initialized || isAnchored)
        {
            return;
        }

        isActivated = false;

        ApplyState();

        Debug.Log(
            gameObject.name + " reset.",
            this
        );
    }

    private void ApplyState()
    {
        barrier.SetActive(!isActivated);

        Material targetMaterial =
            inactiveMaterial;

        if (isAnchored)
        {
            targetMaterial = anchoredMaterial;
        }
        else if (isActivated)
        {
            targetMaterial = activeMaterial;
        }

        if (panelRenderers != null &&
            targetMaterial != null)
        {
            foreach (Renderer panelRenderer
                in panelRenderers)
            {
                if (panelRenderer != null)
                {
                    panelRenderer.sharedMaterial =
                        targetMaterial;
                }
            }
        }

        Physics.SyncTransforms();
    }
}
