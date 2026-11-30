
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(PlayerReset))]
[RequireComponent(typeof(PlayerInteraction))]
[DefaultExecutionOrder(1100)]
public class TimeAnchorSystem : MonoBehaviour
{
    [Header("References")]
    public LoopManager loopManager;

    [Header("Anchor Settings")]
    [Min(1)]
    public int anchorsPerLoop = 1;

    public TimeAnchorObject[] anchorObjects;

    public BridgeController[] bridgeObjects;

    [Header("UI References")]
    public TMP_Text anchorBudgetText;
    public TMP_Text anchoredCountText;

    [Header("UI Colors")]
    public Color availableColor =
        new Color(0.208f, 0.851f, 1f);

    public Color exhaustedColor =
        new Color(1f, 0.54f, 0.2f);

    private PlayerReset playerReset;
    private PlayerInteraction playerInteraction;

    private int usedThisLoop;
    private int lastLoopCount;

    private readonly HashSet<TimeAnchorObject>
        registeredObjects =
        new HashSet<TimeAnchorObject>();

    private readonly HashSet<BridgeController>
        registeredBridges =
        new HashSet<BridgeController>();

    public int RemainingAnchors =>
        Mathf.Max(0, anchorsPerLoop - usedThisLoop);

    public int AnchoredCount
    {
        get
        {
            int count = 0;

            // Count anchored physical objects
            foreach (TimeAnchorObject obj
                in registeredObjects)
            {
                if (obj != null && obj.IsAnchored)
                {
                    count++;
                }
            }

            // Count anchored bridges
            foreach (BridgeController bridge
                in registeredBridges)
            {
                if (bridge != null && bridge.IsAnchored)
                {
                    count++;
                }
            }

            return count;
        }
    }

    private void Awake()
    {
        playerReset =
            GetComponent<PlayerReset>();

        playerInteraction =
            GetComponent<PlayerInteraction>();
    }

    private void Start()
    {
        if (loopManager == null ||
            playerInteraction.playerCamera == null)
        {
            Debug.LogError(
                "Time Anchor references are missing!",
                this
            );

            enabled = false;
            return;
        }

        // Register physical objects
        if (anchorObjects != null)
        {
            foreach (TimeAnchorObject obj
                in anchorObjects)
            {
                if (obj != null)
                {
                    registeredObjects.Add(obj);
                }
            }
        }

        // Register bridge mechanisms
        if (bridgeObjects != null)
        {
            foreach (BridgeController bridge
                in bridgeObjects)
            {
                if (bridge != null)
                {
                    registeredBridges.Add(bridge);
                }
            }
        }

        lastLoopCount = loopManager.LoopCount;

        usedThisLoop = 0;

        UpdateHUD();
    }

    private void LateUpdate()
    {
        // Restore anchor budget
        if (loopManager.LoopCount != lastLoopCount)
        {
            lastLoopCount = loopManager.LoopCount;

            usedThisLoop = 0;

            UpdateHUD();

            return;
        }

        if (!playerReset.HasControl)
        {
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (!Keyboard.current.qKey.wasPressedThisFrame)
        {
            return;
        }

        // Do not process E and Q together
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        // Cannot anchor while carrying a cube
        if (playerInteraction.IsHolding)
        {
            Debug.Log(
                "Drop the object before anchoring."
            );

            return;
        }

        TryToggleAnchor();
    }

    private void TryToggleAnchor()
    {
        if (!playerInteraction.TryGetClosestHit(
            playerInteraction.interactionDistance,
            out RaycastHit hit))
        {
            return;
        }

        // Detect a physical anchor object
        TimeAnchorObject physicalObject =
            hit.collider
                .GetComponentInParent<TimeAnchorObject>();

        // Detect a bridge control panel
        BridgeController bridge =
            hit.collider
                .GetComponentInParent<BridgeController>();

        bool validObject =
            physicalObject != null &&
            registeredObjects.Contains(physicalObject);

        bool validBridge =
            bridge != null &&
            registeredBridges.Contains(bridge);

        if (!validObject && !validBridge)
        {
            return;
        }

        bool wasAnchored = validObject
            ? physicalObject.IsAnchored
            : bridge.IsAnchored;

        if (!wasAnchored && RemainingAnchors <= 0)
        {
            Debug.Log(
                "No anchors remaining this loop."
            );

            return;
        }

        bool success;

        if (validObject)
        {
            success = wasAnchored
                ? physicalObject.TryUnanchor()
                : physicalObject.TryAnchor();
        }
        else
        {
            success = wasAnchored
                ? bridge.TryUnanchor()
                : bridge.TryAnchor();
        }

        if (!success)
        {
            Debug.Log(
                "Anchor failed. Object or mechanism " +
                "is not ready."
            );

            return;
        }

        if (!wasAnchored)
        {
            usedThisLoop++;
        }

        UpdateHUD();
    }

    private void UpdateHUD()
    {
        if (anchorBudgetText != null)
        {
            anchorBudgetText.text =
                $"ANCHOR: {RemainingAnchors}/{anchorsPerLoop}";

            anchorBudgetText.color =
                RemainingAnchors > 0
                    ? availableColor
                    : exhaustedColor;
        }

        if (anchoredCountText != null)
        {
            anchoredCountText.text =
                $"ANCHORED: {AnchoredCount}";
        }
    }
}
