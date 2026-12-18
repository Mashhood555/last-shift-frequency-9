using System;
using UnityEngine;

/// <summary>
/// Data for a single radio call. Create one asset per call via
/// Assets > Create > LastShift > Radio Call.
/// Holds content only; game flow and state live in the manager.
/// </summary>
[CreateAssetMenu(fileName = "RadioCall", menuName = "LastShift/Radio Call")]
public class RadioCallData : ScriptableObject
{
    /// <summary>Frequency a call arrives on, or a desk button answers.</summary>
    public enum RadioChannel
    {
        A,
        B,
        Both
    }

    /// <summary>One dialogue option offered to the player during a call.</summary>
    [Serializable]
    public struct CallChoice
    {
        [Tooltip("Text shown on the choice button.")]
        public string text;

        [Tooltip("True if this choice gives the caller the correct map location.")]
        public bool isCorrectMapAnswer;

        [Tooltip("Picking this choice saves channel A.")]
        public bool setsSaveA;

        [Tooltip("Picking this choice saves channel B.")]
        public bool setsSaveB;
    }

    [Header("Identity")]
    [Tooltip("Order of this call in the shift (1-based).")]
    public int callNumber;

    public string callerName;
    public RadioChannel channel;

    [Tooltip("Map grid cell the caller refers to, e.g. B2.")]
    public string mapCell;

    [Header("Dialogue")]
    [TextArea(4, 10)]
    public string transcript;

    [Tooltip("Optional: replaces the transcript once channel A has been saved.")]
    [TextArea(4, 10)]
    public string transcriptIfSavedA;

    [Tooltip("Optional: replaces the transcript once channel B has been saved.")]
    [TextArea(4, 10)]
    public string transcriptIfSavedB;

    [Header("Atmosphere")]
    [Tooltip("Looping clip heard for as long as this call lasts.")]
    public AudioClip ambience;

    [Tooltip("Rain volume during this call.")]
    [Range(0f, 1f)]
    public float rainVolume = 0.45f;

    [Tooltip("Player responses (the dialogue panel has room for up to 3).")]
    public CallChoice[] choices;

    /// <summary>The transcript to show, given which channel (if any) was saved.</summary>
    public string TranscriptFor(RadioChannel? savedChannel)
    {
        string variant = savedChannel == RadioChannel.A ? transcriptIfSavedA
            : savedChannel == RadioChannel.B ? transcriptIfSavedB
            : null;

        return string.IsNullOrEmpty(variant) ? transcript : variant;
    }
}
