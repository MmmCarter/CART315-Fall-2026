
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[DefaultExecutionOrder(1300)]
public class SequenceExit : MonoBehaviour
{
    [Header("References")]
    public LoopManager loopManager;

    [Header("Sequence Requirements")]
    public SequenceSwitch switchA;
    public SequenceSwitch switchB;

    [Header("Earlier Room Requirements")]
    public bool requireEarlierAnchors = true;

    public TimeAnchorObject requiredCube;
    public BridgeController requiredBridge;
    public PressurePlate requiredPressurePlate;

    [Header("Exit Gate")]
    public GameObject finalGate;

    [Header("Exit Indicator")]
    public Renderer indicatorRenderer;
    public Material lockedMaterial;
    public Material unlockedMaterial;

    [Header("Completion UI")]
    public GameObject completionMessage;

    private BoxCollider exitZone;

    private bool isUnlocked;

    public bool IsUnlocked => isUnlocked;

    private void Awake()
    {
        exitZone = GetComponent<BoxCollider>();
    }

    private void Start()
    {
        if (completionMessage != null)
        {
            completionMessage.SetActive(false);
        }

        if (finalGate != null)
        {
            finalGate.SetActive(true);
        }

        if (loopManager == null ||
            switchA == null ||
            switchB == null ||
            switchA == switchB ||
            finalGate == null)
        {
            Debug.LogError(
                "Sequence Exit references are missing " +
                "or invalid!",
                this
            );

            enabled = false;
            return;
        }

        if (requireEarlierAnchors &&
            (requiredCube == null ||
             requiredBridge == null ||
             requiredPressurePlate == null))
        {
            Debug.LogError(
                "Earlier room references are missing!",
                this
            );

            enabled = false;
            return;
        }

        if (loopManager.playerReset == null)
        {
            Debug.LogError(
                "Player Reset is missing!",
                this
            );

            enabled = false;
            return;
        }

        exitZone.isTrigger = true;

        RefreshGate();
    }

    private void LateUpdate()
    {
        if (loopManager.IsCompleted)
        {
            return;
        }

        RefreshGate();

        if (!isUnlocked)
        {
            return;
        }

        // Check whether the player has entered the final exit area
        if (IsPlayerInsideExit())
        {
            CompleteSequence();
        }
    }

    private bool AllRequirementsMet()
    {
        // Both sequence switches must be activated and anchored
        if (!switchA.IsActivated ||
            !switchA.IsAnchored ||
            !switchB.IsActivated ||
            !switchB.IsAnchored)
        {
            return false;
        }

        if (requireEarlierAnchors)
        {
            if (requiredCube == null ||
                requiredBridge == null ||
                requiredPressurePlate == null)
            {
                return false;
            }

            if (!requiredCube.IsAnchored ||
                !requiredPressurePlate.IsPressed ||
                !requiredBridge.IsAnchored ||
                !requiredBridge.IsExtended)
            {
                return false;
            }
        }

        return true;
    }

    private void RefreshGate()
    {
        bool shouldUnlock = AllRequirementsMet();

        if (shouldUnlock != isUnlocked)
        {
            Debug.Log(
                shouldUnlock
                    ? "Final Exit unlocked."
                    : "Final Exit locked.",
                this
            );
        }

        isUnlocked = shouldUnlock;

        if (finalGate.activeSelf != !isUnlocked)
        {
            finalGate.SetActive(!isUnlocked);

            Physics.SyncTransforms();
        }

        if (indicatorRenderer != null)
        {
            Material targetMaterial = isUnlocked
                ? unlockedMaterial
                : lockedMaterial;

            if (targetMaterial != null &&
                indicatorRenderer.sharedMaterial !=
                targetMaterial)
            {
                indicatorRenderer.sharedMaterial =
                    targetMaterial;
            }
        }
    }

    private bool IsPlayerInsideExit()
    {
        Transform player =
            loopManager.playerReset.transform;

        Vector3 localPosition =
            transform.InverseTransformPoint(
                player.position
            ) - exitZone.center;

        Vector3 halfSize =
            exitZone.size * 0.5f;

        return
            Mathf.Abs(localPosition.x) <= halfSize.x &&
            Mathf.Abs(localPosition.y) <= halfSize.y &&
            Mathf.Abs(localPosition.z) <= halfSize.z;
    }

    private void CompleteSequence()
    {
        loopManager.CompleteGame();

        if (completionMessage != null)
        {
            completionMessage.SetActive(true);
        }

        Debug.Log(
            "All required anchors preserved. " +
            "Experiment complete.",
            this
        );
    }
}
