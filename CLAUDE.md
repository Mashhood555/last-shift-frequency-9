## Unity MCP rules
- Use unity-mcp tools, never bash. Work only on the objects named in the prompt.
- Set ONE property per call. If a property name fails, retry once using the name from the error. NEVER print or repeat the full list of available properties.
- Read back only the values asked for, as a short list. Do not summarize the scene or list unrelated objects.
- TMP alignment int: 514 = Center+Middle, 257 = Top-Left. fontStyle int: 0 Normal, 1 Bold. Do not set localRotation.
- Inactive objects (e.g. BatteryWarning) cannot be modified by the tool. SetActive true first, edit, then SetActive false again.
- Always save the scene "Main" at the end.

## Project state
- Unity 6000.6.10f1, URP, scene "Main". Game: "Last Shift on Frequency 9" (single-desk narrative, WebGL).
- Done: desk scene (Environment, Desk, Radio, PaperMap, Lighting, Main Camera) and most of UICanvas.
- UICanvas children, in order: DialoguePanel (CallerText, TranscriptText, ChoicesContainer > ChoiceButton1-3), BatteryWarning (INACTIVE, child WarningText), TitleScreen (TitleText, StartButton > Text (TMP)), all complete.
- In progress: EndingScreen (full-screen panel, last child of UICanvas; children EndingTitleText, EndingBodyText, PlayAgainButton). It must be set INACTIVE only after all children are done.
- Still to build: scripts RadioCallData, RadioGameManager, MapInspector, DeskButton.

## Handoff: EndingScreen UI (parent UICanvas/EndingScreen; font LiberationSans SDF; align 514)
- EndingScreen: panel, stretch (anchors 0,0-1,1, offsets 0), Image 050507 a255, LAST child of UICanvas, set INACTIVE only after children done
- EndingTitleText: mid-center, pos (0,200), 1400x120, "ENDING TITLE", size 64, fontStyle 1, color FFBE6E
- EndingBodyText: mid-center, pos (0,0), 1400x300, "Ending text appears here.", size 32, white, wrap on
- PlayAgainButton: mid-center, pos (0,-250), 400x80, Image 3A3A3A; child Text (TMP) stretch, "Play Again", size 36, white
## Handoff: script specs (blueprint-fixed unless marked proposed)
- Rules: Unity 6.6 APIs, no FindObjectOfType, TextMeshPro, IPointerClickHandler + PhysicsRaycaster on Main Camera (WebGL), modular and commented
- RadioCallData (ScriptableObject, 6 assets): proposed fields callerName, channel (A/B/Both), mapCell, transcript, choices[2-3] (text, isCorrectMapAnswer, sets saveA/saveB)
- Calls: 1 A Miller @B2 intro; 2 B truck @A2 (correct B2); 3 A hikers @C2 (warn C3 flooded); 4 B generator, rising tension; 5 BOTH lights, battery lockout; 6 epilogue
- RadioGameManager states (proposed): Title, Idle, CallWaiting, InCall, BatteryLockout, Ending. Tracks map2Correct, map3Correct, savedChannel
- Call 5: warning "LOW BATTERY: Enough power for ONE final transmission."; answering A locks B forever, answering B locks A; alarm + both lights blink
- Endings: 1 Heroic = map correct on calls 2 and 3 AND saved A; 2 Hidden Truth = saved B; 3 Static and Regret = wrong map earlier. Precedence proposed: any wrong map -> 3, else A -> 1, B -> 2
- MapInspector: click map -> lerp zoom toward camera, click again -> back to desk. Grid A1-C3: A1 North Ridge Pass BLOCKED, B2 Pine Valley Junction SAFE, C3 Old Timber Bridge UNSTABLE/FLOODED, A3 Radio Tower (player)
- DeskButton: ButtonA/ButtonB click -> event to manager; drives LightA (green) / LightB (red) emission blink via Mat_LightA / Mat_LightB; click SFX
- Audio (AudioSource slots in Inspector): rain/thunder loop, radio static burst per call, button click, low-battery beep
## Handoff: decisions after EndingScreen started
- Creating new objects via the free model fails (sub-agent or invented CLI command, then reports success). Hybrid: user creates object by hand in Unity, agent only sets values
- Prompts must NOT say "Follow CLAUDE.md" or "if exists, stop". Never launch sub-agents. Verify by read-back or Hierarchy, never by the summary
- MCP tip: always pass component_name when setting component properties via unity-mcp
- Status: EndingScreen UI complete (inactive, saved in Main). Next: RadioCallData.cs and DeskButton.cs
