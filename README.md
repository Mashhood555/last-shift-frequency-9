# Last Shift on Frequency 9

A narrative radio-operator thriller built in **Unity 6.6** where you manage storm-night emergency calls from watchtower `A3`, inspect a tactical sector map (`A1–C3`), and make a final battery-lockout choice between saving a stranded convoy or exposing who flooded the valley.

## Key Features
- **Diegetic Desk Interface:** Clickable retro desk telephone (`PhoneHandset`), dual radio channels (`ButtonA` / `ButtonB` with emissive signal lights), and an interactive zoomable sector map (`MapInspector`).
- **Branching 6-Call Arc & 3 Endings:** ScriptableObject-driven calls (`RadioCallData`) feeding a state machine (`RadioGameManager`) with `Heroic`, `Hidden Truth`, and `Static and Regret` endings.
- **Procedural Audio & Watchtower Atmosphere:** Deterministic `.wav` foley and storm layers generated via `Tools/generate_audio.py`, custom `StormWindow.shader` jungle/rain backdrop, animated operator framing, and `TitleCamera` transition.

## Running the Project
1. Open in **Unity 6.6 (6000.6.10f1)**.
2. Load `Assets/Main.unity` and press **Play**.
