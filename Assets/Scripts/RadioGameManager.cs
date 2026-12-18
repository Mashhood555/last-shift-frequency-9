using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RadioChannel = RadioCallData.RadioChannel;

/// <summary>
/// Runs one night shift: title, the queue of radio calls, the low battery
/// lockout and the ending. Call content lives in RadioCallData assets.
/// </summary>
public class RadioGameManager : MonoBehaviour
{
    public enum GameState
    {
        Title,
        Idle,
        CallWaiting,
        InCall,
        BatteryLockout,
        Ending
    }

    private const string BatteryMessage = "LOW BATTERY: Enough power for ONE final transmission.";

    [Header("Calls (in order)")]
    [SerializeField] private RadioCallData[] calls;

    [Header("Title")]
    [SerializeField] private GameObject titleScreen;
    [SerializeField] private Button startButton;

    [Header("Dialogue")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text callerText;
    [SerializeField] private TMP_Text transcriptText;
    [SerializeField] private Button choiceButton1;
    [SerializeField] private Button choiceButton2;
    [SerializeField] private Button choiceButton3;

    [Header("Battery")]
    [SerializeField] private GameObject batteryWarning;
    [SerializeField] private TMP_Text warningText;

    [Header("Ending")]
    [SerializeField] private GameObject endingScreen;
    [SerializeField] private TMP_Text endingTitleText;
    [SerializeField] private TMP_Text endingBodyText;
    [SerializeField] private Button playAgainButton;

    [Header("Desk")]
    [SerializeField] private DeskButton buttonA;
    [SerializeField] private DeskButton buttonB;
    [SerializeField] private MapInspector map;
    [SerializeField] private PhoneHandset phone;

    [Header("Audio (assign a clip on each source)")]
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource staticSource;
    [SerializeField] private AudioSource batterySource;
    [SerializeField] private AudioSource callAmbienceSource;

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float idleRainVolume = 0.45f;
    [SerializeField] private float rainFadePerSecond = 0.5f;

    [Header("Pacing (seconds)")]
    [SerializeField] private float delayBetweenCalls = 2.5f;
    [SerializeField] private float delayAfterLockout = 4.5f;

    public GameState State { get; private set; }

    private Button[] choiceButtons;
    private RadioCallData currentCall;
    private int callIndex;
    private bool map2Correct;
    private bool map3Correct;
    private RadioChannel? savedChannel;
    private Coroutine pendingCall;
    private float targetRainVolume;

    // Naming the culprit on channel B gets the telephone line cut.
    private bool PhoneLineCut => savedChannel == RadioChannel.B;

    private void Awake()
    {
        choiceButtons = new[] { choiceButton1, choiceButton2, choiceButton3 };

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i; // Captured per button.
            choiceButtons[i].onClick.AddListener(() => HandleChoice(index));
            TMP_Text label = choiceButtons[i].GetComponentInChildren<TMP_Text>(true);
            label.margin = new Vector4(20f, 4f, 20f, 4f);
            FitText(label);
        }

        FitText(transcriptText);
        startButton.onClick.AddListener(BeginShift);
        playAgainButton.onClick.AddListener(BeginShift);
    }

    private void OnEnable()
    {
        buttonA.OnButtonClicked += HandleRadioButton;
        buttonB.OnButtonClicked += HandleRadioButton;
        phone.OnClicked += HandlePhone;
    }

    private void OnDisable()
    {
        buttonA.OnButtonClicked -= HandleRadioButton;
        buttonB.OnButtonClicked -= HandleRadioButton;
        phone.OnClicked -= HandlePhone;
    }

    private void Start()
    {
        if (ambienceSource != null && ambienceSource.clip != null)
        {
            ambienceSource.loop = true;
            ambienceSource.volume = idleRainVolume;
            ambienceSource.Play();
        }

        ResetShift();
        State = GameState.Title;
        titleScreen.SetActive(true);
    }

    private void Update()
    {
        if (ambienceSource != null)
        {
            ambienceSource.volume = Mathf.MoveTowards(
                ambienceSource.volume, targetRainVolume, rainFadePerSecond * Time.deltaTime);
        }
    }

    // ---- Flow ----

    private void BeginShift()
    {
        ResetShift();
        QueueNextCall(delayBetweenCalls);
    }

    /// <summary>Clears all progress and hides every panel.</summary>
    private void ResetShift()
    {
        if (pendingCall != null)
        {
            StopCoroutine(pendingCall);
            pendingCall = null;
        }

        callIndex = 0;
        currentCall = null;
        map2Correct = false;
        map3Correct = false;
        savedChannel = null;

        titleScreen.SetActive(false);
        endingScreen.SetActive(false);
        dialoguePanel.SetActive(false);
        SetBatteryAlarm(false);
        StopBlinking();
        map.ResetToDesk();
        phone.ResetToCradle();
        ClearAmbience();
    }

    private void QueueNextCall(float delay)
    {
        State = GameState.Idle;
        pendingCall = StartCoroutine(NextCallAfter(delay));
    }

    private IEnumerator NextCallAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        pendingCall = null;

        if (callIndex >= calls.Length)
        {
            ShowEnding();
            yield break;
        }

        currentCall = calls[callIndex];
        PlayStatic();
        ApplyAmbience(currentCall);

        if (!PhoneLineCut)
        {
            phone.SetRinging(true);
        }

        if (currentCall.channel == RadioChannel.Both && savedChannel == null)
        {
            StartLockout();
        }
        else
        {
            StartWaiting();
        }
    }

    private void StartWaiting()
    {
        State = GameState.CallWaiting;

        // Once a channel is saved, it is the only one with power.
        RadioChannel channel = AnswerChannel();
        Blink(channel);

        string answer = PhoneLineCut
            ? "The telephone is dead. Press button " + channel + " on the radio to answer."
            : "Pick up the telephone, or press button " + channel + " on the radio.";

        ShowMessage("INCOMING - CHANNEL " + channel, answer + " Click the paper map to study it.");
    }

    private void StartLockout()
    {
        State = GameState.BatteryLockout;
        SetBatteryAlarm(true);
        Blink(RadioChannel.Both);
        ShowCurrentCall();
    }

    private void LockChannel(RadioChannel channel)
    {
        savedChannel = channel;
        SetBatteryAlarm(false);
        StopBlinking();
        phone.HangUp();
        ClearAmbience();
        PlayStatic();

        ShowMessage(
            "CHANNEL " + channel + " LOCKED IN",
            channel == RadioChannel.A
                ? "You talk Miller's convoy onto the high road, turn by turn. On B, Nora says, \"Then nobody will ever know who...\" A door breaks. Channel B goes dark for good."
                : "\"Commissioner Warren Pike,\" Nora says into the open air. \"Pike ordered the gates.\" On A, Miller is still asking which way to turn. Channel A goes dark. Then your telephone line is cut.");

        callIndex++;
        QueueNextCall(delayAfterLockout);
    }

    private void ShowEnding()
    {
        State = GameState.Ending;
        dialoguePanel.SetActive(false);
        map.ResetToDesk();
        phone.HangUp();

        string title;
        string body;

        if (!map2Correct || !map3Correct)
        {
            title = "Static and Regret";
            body = "Someone trusted your directions and drove into the dark. You call their frequency until sunrise. Nothing answers but static.";
        }
        else if (savedChannel == RadioChannel.A)
        {
            title = "Heroic";
            body = "You stayed with Miller until the last truck cleared the ridge. Every voice you guided makes it to morning. Channel B never comes back.";
        }
        else
        {
            title = "Hidden Truth";
            body = "It went out live: at 11:40, Commissioner Warren Pike ordered the Harlan Dam gates opened, drowning the valley to keep the river off Pike's own Eastbank land. Your line was cut nine seconds too late to stop it. By noon the whole county knows the name. Miller's convoy never got its route. You chose what they paid for it.";
        }

        endingTitleText.text = title;
        endingBodyText.text = body;
        endingScreen.SetActive(true);
    }

    // ---- Input ----

    private void HandleRadioButton(RadioChannel channel)
    {
        if (State == GameState.BatteryLockout)
        {
            LockChannel(channel);
        }
        else if (State == GameState.CallWaiting && channel == AnswerChannel())
        {
            Answer();
        }
    }

    private void HandlePhone()
    {
        if (PhoneLineCut)
        {
            return;
        }

        if (State == GameState.CallWaiting)
        {
            Answer();
        }
        else if (State == GameState.BatteryLockout)
        {
            // Lifting the handset does not choose a channel.
            phone.Lift();
        }
    }

    private void Answer()
    {
        State = GameState.InCall;
        StopBlinking();

        if (!PhoneLineCut)
        {
            phone.Lift();
        }

        PlayStatic();
        ShowCurrentCall();
    }

    private void HandleChoice(int index)
    {
        if (currentCall == null || index >= currentCall.choices.Length)
        {
            return;
        }

        RadioCallData.CallChoice choice = currentCall.choices[index];

        if (State == GameState.BatteryLockout)
        {
            if (choice.setsSaveA)
            {
                LockChannel(RadioChannel.A);
            }
            else if (choice.setsSaveB)
            {
                LockChannel(RadioChannel.B);
            }
        }
        else if (State == GameState.InCall)
        {
            if (currentCall.callNumber == 2)
            {
                map2Correct = choice.isCorrectMapAnswer;
            }
            else if (currentCall.callNumber == 3)
            {
                map3Correct = choice.isCorrectMapAnswer;
            }

            dialoguePanel.SetActive(false);
            phone.HangUp();
            callIndex++;

            // The last call's ambience (the dawn) carries on into the ending.
            if (callIndex < calls.Length)
            {
                ClearAmbience();
            }

            QueueNextCall(delayBetweenCalls);
        }
    }

    // ---- Presentation ----

    private RadioChannel AnswerChannel()
    {
        return savedChannel ?? currentCall.channel;
    }

    private void ShowCurrentCall()
    {
        ShowMessage(currentCall.callerName, currentCall.TranscriptFor(savedChannel));

        for (int i = 0; i < choiceButtons.Length && i < currentCall.choices.Length; i++)
        {
            choiceButtons[i].GetComponentInChildren<TMP_Text>(true).text = currentCall.choices[i].text;
            choiceButtons[i].gameObject.SetActive(true);
        }
    }

    /// <summary>Shows the dialogue panel with no choices.</summary>
    private void ShowMessage(string heading, string body)
    {
        dialoguePanel.SetActive(true);
        callerText.text = heading;
        transcriptText.text = body;

        foreach (Button button in choiceButtons)
        {
            button.gameObject.SetActive(false);
        }
    }

    private void Blink(RadioChannel channel)
    {
        buttonA.SetBlinking(channel != RadioChannel.B);
        buttonB.SetBlinking(channel != RadioChannel.A);
    }

    private void StopBlinking()
    {
        buttonA.SetBlinking(false);
        buttonB.SetBlinking(false);
    }

    private void SetBatteryAlarm(bool active)
    {
        batteryWarning.SetActive(active);
        warningText.text = BatteryMessage;

        if (batterySource == null || batterySource.clip == null)
        {
            return;
        }

        if (active)
        {
            batterySource.loop = true;
            batterySource.Play();
        }
        else
        {
            batterySource.Stop();
        }
    }

    private void PlayStatic()
    {
        if (staticSource != null && staticSource.clip != null)
        {
            staticSource.Play();
        }
    }

    private void ApplyAmbience(RadioCallData call)
    {
        targetRainVolume = call.rainVolume;
        callAmbienceSource.Stop();
        callAmbienceSource.clip = call.ambience;

        if (call.ambience != null)
        {
            callAmbienceSource.loop = true;
            callAmbienceSource.Play();
        }
    }

    private void ClearAmbience()
    {
        targetRainVolume = idleRainVolume;
        callAmbienceSource.Stop();
    }

    // Lets long lines shrink instead of spilling out of their boxes.
    private static void FitText(TMP_Text text)
    {
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = 16f;
        text.enableAutoSizing = true;
    }
}
