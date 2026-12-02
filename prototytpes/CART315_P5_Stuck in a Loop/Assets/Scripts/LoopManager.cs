
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(1000)]
public class LoopManager : MonoBehaviour
{
    [Header("Loop Settings")]
    [Min(1f)]
    public float loopDuration = 15f;

    public float warningTime = 3f;

    [Header("Player")]
    public PlayerReset playerReset;
    public PlayerInteraction playerInteraction;

    [Header("Fall Reset Settings")]
    public bool enableFallReset = true;
    public float fallResetHeight = -3f;

    [Header("Resettable Objects")]
    public ResettableObject[] resettableObjects;

    [Header("UI References")]
    public TMP_Text timerText;
    public TMP_Text loopText;

    [Header("UI Colors")]
    public Color normalColor = Color.white;

    public Color warningColor =
        new Color(1f, 0.255f, 0.255f);

    public Color completionColor =
        new Color(0.345f, 0.902f, 0.604f);

    private float remainingTime;
    private int loopCount = 1;

    private bool isCompleted;

    private float totalPlayTime;

    public float RemainingTime => remainingTime;
    public int LoopCount => loopCount;
    public float LoopDuration => loopDuration;

    public bool IsCompleted => isCompleted;
    public float TotalPlayTime => totalPlayTime;

    private void Start()
    {
        if (playerReset == null)
        {
            Debug.LogError(
                "Player Reset is not assigned!",
                this
            );

            enabled = false;
            return;
        }

        // Automatically locate Player Interaction
        if (playerInteraction == null)
        {
            playerInteraction =
                playerReset.GetComponent<PlayerInteraction>();
        }

        remainingTime = loopDuration;

        isCompleted = false;
        totalPlayTime = 0f;

        UpdateUI();
    }

    private void LateUpdate()
    {
        // Stop all time loops after completion.
        if (isCompleted)
        {
            return;
        }

        // Reset if the player falls into the pit.
        if (enableFallReset &&
            playerReset.transform.position.y <
            fallResetHeight)
        {
            Debug.Log(
                "Player fell into the pit."
            );

            ResetLoop();
            return;
        }

        // Pause the timer when player control is released.
        if (!playerReset.HasControl)
        {
            return;
        }

        // Manual reset
        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetLoop();
            return;
        }

        // Countdown
        remainingTime -= Time.deltaTime;

        // Automatic reset
        if (remainingTime <= 0f)
        {
            ResetLoop();
            return;
        }

        UpdateUI();
    }

    public void ResetLoop()
    {
        // Never reset after completing the game
        if (isCompleted)
        {
            return;
        }

        // Release held objects
        if (playerInteraction != null)
        {
            playerInteraction.ResetInteraction();
        }

        // Restore the player
        playerReset.ResetPlayer();

        // Restore all non-anchored physical objects
        if (resettableObjects != null)
        {
            foreach (ResettableObject obj
                in resettableObjects)
            {
                if (obj != null)
                {
                    obj.ResetObject();
                }
            }
        }

        Physics.SyncTransforms();

        loopCount++;
        remainingTime = loopDuration;

        UpdateUI();

        Debug.Log(
            "Time reset. Starting Loop " + loopCount
        );
    }

    public void CompleteGame()
    {
        if (isCompleted)
        {
            return;
        }

        isCompleted = true;

        if (playerInteraction != null)
        {
            playerInteraction.enabled = false;
        }

        UpdateUI();

        Debug.Log("LOOP BROKEN");
        Debug.Log("Total Loops: " + loopCount);

        Debug.Log(
            "Total Play Time: " +
            totalPlayTime.ToString("F2") +
            " seconds"
        );
    }

    private void UpdateUI()
    {
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(
                Mathf.Max(remainingTime, 0f)
            );

            int minutes = seconds / 60;
            int displaySeconds = seconds % 60;

            timerText.text =
                $"{minutes:00}:{displaySeconds:00}";

            if (isCompleted)
            {
                timerText.color = completionColor;
            }
            else
            {
                timerText.color =
                    remainingTime <= warningTime
                    ? warningColor
                    : normalColor;
            }
        }

        if (loopText != null)
        {
            loopText.text =
                $"LOOP {loopCount:000}";
        }
    }
}
