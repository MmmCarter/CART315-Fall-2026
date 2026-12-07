using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1400)]
public class GameFeedback : MonoBehaviour
{
    [Header("Game References")]
    public LoopManager loopManager;
    public PlayerInteraction playerInteraction;
    public TimeAnchorSystem anchorSystem;

    [Header("Room 1")]
    public PressurePlate pressurePlate;

    [Header("Room 2")]
    public BridgeController bridge;

    [Header("Room 3")]
    public SequenceSwitch switchA;
    public SequenceSwitch switchB;
    public SequenceExit sequenceExit;

    [Header("Global Audio Sources")]
    public AudioSource ambientSource;
    public AudioSource sfxSource;

    [Header("World Audio Sources")]
    public AudioSource plateSource;
    public AudioSource doorSource;
    public AudioSource bridgeSource;
    public AudioSource panelASource;
    public AudioSource panelBSource;

    [Header("Interaction Clips")]
    public AudioClip pickupClip;
    public AudioClip dropClip;
    public AudioClip buttonClip;
    public AudioClip plateClip;

    [Header("Mechanism Clips")]
    public AudioClip doorOpenClip;
    public AudioClip doorCloseClip;
    public AudioClip barrierOffClip;

    [Header("Time System Clips")]
    public AudioClip anchorClip;
    public AudioClip resetClip;

    [Header("Completion Clips")]
    public AudioClip exitUnlockClip;
    public AudioClip completionClip;

    [Header("Ambient Settings")]
    [Range(0f, 1f)]
    public float ambientVolume = 0.18f;

    [Range(0f, 1f)]
    public float completionAmbientVolume = 0.04f;

    public float ambientFadeSpeed = 0.2f;

    [Header("Sound Levels")]
    [Range(0f, 1f)]
    public float interactionVolume = 0.65f;

    [Range(0f, 1f)]
    public float mechanismVolume = 0.7f;

    [Range(0f, 1f)]
    public float anchorVolume = 0.85f;

    [Range(0f, 1f)]
    public float resetVolume = 0.9f;

    [Range(0f, 1f)]
    public float completionVolume = 0.85f;

    [Header("Reset Visual Effect")]
    public Image resetFlash;

    public Color flashColor =
        new Color(0.639f, 0.91f, 1f);

    [Range(0f, 1f)]
    public float flashMaxAlpha = 0.32f;

    [Min(0.05f)]
    public float flashDuration = 0.38f;

    private float flashRemaining;
    private bool initialized;

    // Store previous game state
    private struct GameState
    {
        public int loop;
        public int anchors;

        public bool holding;
        public bool platePressed;

        public float bridgeProgress;

        public bool switchAActive;
        public bool switchBActive;

        public bool exitUnlocked;
        public bool completed;
    }

    private GameState previousState;

    private void Start()
    {
        if (loopManager == null ||
            playerInteraction == null ||
            anchorSystem == null)
        {
            Debug.LogError(
                "GameFeedback: required references are missing!",
                this
            );

            enabled = false;
            return;
        }

        flashRemaining = 0f;
        SetFlashAlpha(0f);

        // Start the continuous ambient sound
        if (ambientSource != null)
        {
            ambientSource.loop = true;
            ambientSource.volume = ambientVolume;

            if (ambientSource.clip != null &&
                !ambientSource.isPlaying)
            {
                ambientSource.Play();
            }
        }

        previousState = CaptureState();

        initialized = true;
    }

    private void LateUpdate()
    {
        if (!initialized)
        {
            return;
        }

        UpdateResetFlash();
        UpdateAmbient();

        GameState current = CaptureState();

        // Completion has priority over other feedback
        if (current.completed)
        {
            if (!previousState.completed)
            {
                StopTransientSounds();

                flashRemaining = 0f;
                SetFlashAlpha(0f);

                PlaySound(
                    completionClip,
                    completionVolume
                );
            }

            previousState = current;
            return;
        }

        // New loop always plays the reset effect
        if (current.loop != previousState.loop)
        {
            HandleLoopReset();

            previousState = current;
            return;
        }

        CheckPickupFeedback(current);
        CheckPressurePlateFeedback(current);
        CheckBridgeFeedback(current);
        CheckSequenceFeedback(current);
        CheckAnchorFeedback(current);
        CheckExitFeedback(current);

        previousState = current;
    }

    private GameState CaptureState()
    {
        GameState state = new GameState();

        state.loop = loopManager.LoopCount;

        state.anchors = anchorSystem.AnchoredCount;

        state.holding =
            playerInteraction.IsHolding;

        state.platePressed =
            pressurePlate != null &&
            pressurePlate.IsPressed;

        state.bridgeProgress =
            bridge != null
                ? bridge.ExtensionProgress
                : 0f;

        state.switchAActive =
            switchA != null &&
            switchA.IsActivated;

        state.switchBActive =
            switchB != null &&
            switchB.IsActivated;

        state.exitUnlocked =
            sequenceExit != null &&
            sequenceExit.IsUnlocked;

        state.completed =
            loopManager.IsCompleted;

        return state;
    }

    private void CheckPickupFeedback(
        GameState current)
    {
        if (current.holding ==
            previousState.holding)
        {
            return;
        }

        if (current.holding)
        {
            PlaySound(
                pickupClip,
                interactionVolume
            );
        }
        else
        {
            PlaySound(
                dropClip,
                interactionVolume
            );
        }
    }

    private void CheckPressurePlateFeedback(
        GameState current)
    {
        if (current.platePressed ==
            previousState.platePressed)
        {
            return;
        }

        PlaySound(
            plateClip,
            mechanismVolume * 0.65f,
            plateSource
        );

        AudioClip doorClip =
            current.platePressed
                ? doorOpenClip
                : doorCloseClip;

        PlaySound(
            doorClip,
            mechanismVolume,
            doorSource
        );
    }

    private void CheckBridgeFeedback(
        GameState current)
    {
        if (previousState.bridgeProgress <= 0.00001f &&
            current.bridgeProgress > 0.00001f)
        {
            PlaySound(
                buttonClip,
                interactionVolume * 0.65f,
                bridgeSource
            );
        }
    }

    private void CheckSequenceFeedback(
        GameState current)
    {
        if (current.switchAActive &&
            !previousState.switchAActive)
        {
            PlayPanelActivation(panelASource);
        }

        if (current.switchBActive &&
            !previousState.switchBActive)
        {
            PlayPanelActivation(panelBSource);
        }
    }

    private void PlayPanelActivation(
        AudioSource source)
    {
        PlaySound(
            buttonClip,
            interactionVolume * 0.65f,
            source
        );

        PlaySound(
            barrierOffClip,
            mechanismVolume,
            source
        );
    }

    private void CheckAnchorFeedback(
        GameState current)
    {
        if (current.anchors >
            previousState.anchors)
        {
            PlaySound(
                anchorClip,
                anchorVolume
            );
        }
    }

    private void CheckExitFeedback(
        GameState current)
    {
        if (current.exitUnlocked &&
            !previousState.exitUnlocked)
        {
            PlaySound(
                exitUnlockClip,
                completionVolume
            );
        }
    }

    private void HandleLoopReset()
    {
        // Stop sounds that belong to the old loop
        StopTransientSounds();

        // Play the reset sound
        PlaySound(
            resetClip,
            resetVolume
        );

        flashRemaining = flashDuration;

        SetFlashAlpha(flashMaxAlpha);
    }

    private void UpdateResetFlash()
    {
        if (flashRemaining <= 0f)
        {
            return;
        }

        flashRemaining = Mathf.Max(
            0f,
            flashRemaining - Time.unscaledDeltaTime
        );

        float progress =
            flashRemaining /
            Mathf.Max(0.05f, flashDuration);

        float alpha =
            flashMaxAlpha *
            Mathf.SmoothStep(0f, 1f, progress);

        SetFlashAlpha(alpha);
    }

    private void SetFlashAlpha(float alpha)
    {
        if (resetFlash == null)
        {
            return;
        }

        Color color = flashColor;

        color.a = Mathf.Clamp01(alpha);

        resetFlash.color = color;
    }

    private void UpdateAmbient()
    {
        if (ambientSource == null)
        {
            return;
        }

        float targetVolume =
            loopManager.IsCompleted
                ? completionAmbientVolume
                : ambientVolume;

        ambientSource.volume =
            Mathf.MoveTowards(
                ambientSource.volume,
                targetVolume,
                Mathf.Max(0f, ambientFadeSpeed) *
                Time.unscaledDeltaTime
            );
    }

    private void PlaySound(
        AudioClip clip,
        float volume,
        AudioSource preferredSource = null)
    {
        if (clip == null)
        {
            return;
        }

        AudioSource source =
            preferredSource != null &&
            preferredSource.isActiveAndEnabled
                ? preferredSource
                : sfxSource;

        if (source == null ||
            !source.isActiveAndEnabled)
        {
            return;
        }

        source.PlayOneShot(
            clip,
            Mathf.Clamp01(volume)
        );
    }

    private void StopTransientSounds()
    {
        StopSource(sfxSource);
        StopSource(plateSource);
        StopSource(doorSource);
        StopSource(bridgeSource);
        StopSource(panelASource);
        StopSource(panelBSource);
    }

    private void StopSource(AudioSource source)
    {
        // Never interrupt the ambient loop
        if (source != null &&
            source != ambientSource)
        {
            source.Stop();
        }
    }

    private void OnDisable()
    {
        flashRemaining = 0f;

        SetFlashAlpha(0f);

        StopTransientSounds();

        if (ambientSource != null)
        {
            ambientSource.Stop();
        }
    }
}
