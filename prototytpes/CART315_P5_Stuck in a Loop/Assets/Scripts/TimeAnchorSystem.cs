
using System;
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

    public SequenceSwitch[] sequenceObjects;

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

    private readonly HashSet<SequenceSwitch>
        registeredSwitches =
        new HashSet<SequenceSwitch>();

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

            foreach (SequenceSwitch sequence
                in registeredSwitches)
            {
                if (sequence != null &&
                    sequence.IsAnchored)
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

        // Register sequence switches
        if (sequenceObjects != null)
        {
            foreach (SequenceSwitch sequence
                in sequenceObjects)
            {
                if (sequence != null)
                {
                    registeredSwitches.Add(sequence);
                }
            }
        }

        lastLoopCount = loopManager.LoopCount;

        usedThisLoop = 0;

        UpdateHUD();
    }

    private void LateUpdate()
    {

        // Restore anchor budget in a new loop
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

        // Detect physical objects.
        TimeAnchorObject physicalObject =
            hit.collider
                .GetComponentInParent<TimeAnchorObject>();

        if (physicalObject != null &&
            registeredObjects.Contains(physicalObject))
        {
            ProcessAnchor(
                physicalObject.IsAnchored,
                physicalObject.TryAnchor,
                physicalObject.TryUnanchor
            );

            return;
        }

        // Detect bridge mechanisms.
        BridgeController bridge =
            hit.collider
                .GetComponentInParent<BridgeController>();

        if (bridge != null &&
            registeredBridges.Contains(bridge))
        {
            ProcessAnchor(
                bridge.IsAnchored,
                bridge.TryAnchor,
                bridge.TryUnanchor
            );

            return;
        }

        // Phase 7: detect sequence switches.
        SequenceSwitch sequence =
            hit.collider
                .GetComponentInParent<SequenceSwitch>();

        if (sequence != null &&
            registeredSwitches.Contains(sequence))
        {
            ProcessAnchor(
                sequence.IsAnchored,
                sequence.TryAnchor,
                sequence.TryUnanchor
            );
        }
    }

    private void ProcessAnchor(
        bool wasAnchored,
        Func<bool> anchorAction,
        Func<bool> unanchorAction)
    {
        // Unanchoring does not require a charge.
        if (!wasAnchored &&
            RemainingAnchors <= 0)
        {
            Debug.Log(
                "No anchors remaining this loop."
            );

            return;
        }

        bool success = wasAnchored
            ? unanchorAction()
            : anchorAction();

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
