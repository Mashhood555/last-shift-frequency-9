#!/usr/bin/env python3
"""Synthesises every sound in Assets/Audio (stereo 16-bit, 44.1 kHz, no dependencies).

Run from anywhere:  python3 Tools/generate_audio.py
The output is deterministic, so re-running does not churn the files.
"""
import array
import math
import os
import random
import sys
import wave

RATE = 44100
# Seconds into rain_thunder_loop.wav at which each strike cracks, and its strength.
# StormLightning.cs on the watchtower window uses the same numbers.
THUNDER = ((4.0, 1.0), (15.0, 0.6), (24.5, 0.85))
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio")
rng = random.Random(9)


def samples(seconds):
    return int(seconds * RATE)


def noise(n):
    return [rng.uniform(-1.0, 1.0) for _ in range(n)]


def lowpass(x, hz):
    a = 1.0 - math.exp(-2.0 * math.pi * hz / RATE)
    y, s = [], 0.0
    for v in x:
        s += a * (v - s)
        y.append(s)
    return y


def highpass(x, hz):
    return [v - l for v, l in zip(x, lowpass(x, hz))]


def tone(n, hz):
    return [math.sin(2.0 * math.pi * hz * i / RATE) for i in range(n)]


def mix(target, src, start=0, gain=1.0):
    for i, v in enumerate(src):
        if start + i < len(target):
            target[start + i] += v * gain


def fade(x, attack=0.005, release=0.02):
    n, a, r = len(x), max(1, samples(attack)), max(1, samples(release))
    return [v * min(1.0, i / a, (n - 1 - i) / r) for i, v in enumerate(x)]


def decay(x, rate):
    return [v * math.exp(-rate * i / RATE) for i, v in enumerate(x)]


def seamless(x, overlap=0.5):
    """Folds the tail into the head so the clip loops without a seam."""
    o = samples(overlap)
    body = x[:-o]
    for i in range(o):
        t = i / o
        body[i] = body[i] * math.sqrt(t) + x[len(x) - o + i] * math.sqrt(1.0 - t)
    return body


def widen(x, delay=0.009):
    """Turns a mono signal into a stereo pair with a short cross-fed reflection."""
    d = samples(delay)
    n = len(x)
    left = [v + 0.22 * x[(i - d) % n] for i, v in enumerate(x)]
    right = [v + 0.22 * x[(i - d * 2) % n] for i, v in enumerate(x)]
    return left, right


def save(name, x, peak, right=None):
    left, right = (x, right) if right is not None else widen(x)
    top = max(max(abs(v) for v in left), max(abs(v) for v in right)) or 1.0
    scale = peak * 32767 / top
    data = array.array("h", [0]) * (len(left) * 2)
    data[0::2] = array.array("h", [int(v * scale) for v in left])
    data[1::2] = array.array("h", [int(v * scale) for v in right])
    if sys.byteorder == "big":
        data.byteswap()
    with wave.open(os.path.join(OUT, name), "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(data.tobytes())
    print("%-22s %5.2fs" % (name, len(left) / RATE))


def bandpass(x, hz, q):
    """Resonant band-pass. hz is a number or a per-sample list, for sweeps."""
    low = band = 0.0
    damp = 1.0 / q
    sweep = isinstance(hz, list)
    f = 0.0 if sweep else 2.0 * math.sin(math.pi * hz / RATE)
    y = []
    for i, v in enumerate(x):
        if sweep:
            f = 2.0 * math.sin(math.pi * hz[i] / RATE)
        low += f * band
        band += f * (v - low - damp * band)
        y.append(band)
    return y


def rms(x):
    return math.sqrt(sum(v * v for v in x) / len(x)) or 1.0


def level(x, target):
    g = target / rms(x)
    return [v * g for v in x]


def rain_bed(n):
    """One channel of heavy rain: roof roar, mid wash and high hiss, in gusts."""
    roar = level(lowpass(lowpass(noise(n), 260), 260), 0.075)
    wash = level(lowpass(highpass(noise(n), 350), 2200), 0.085)
    hiss = level(lowpass(highpass(noise(n), 3000), 9000), 0.040)
    a, b = rng.uniform(0, 6.28), rng.uniform(0, 6.28)
    x = []
    for i in range(n):
        t = i / RATE
        gust = 1.0 + 0.14 * math.sin(2 * math.pi * t / 7.3 + a) + 0.09 * math.sin(2 * math.pi * t / 2.9 + b)
        x.append(roar[i] + (wash[i] + hiss[i]) * gust)
    return x


def wind_howl(n, base, phase):
    """Air forced through a window gap: two narrow resonances that slide in pitch."""
    pitch, swell = [], []
    for i in range(n):
        t = i / RATE
        bend = math.sin(2 * math.pi * t / 11.0 + phase) + 0.5 * math.sin(2 * math.pi * t / 4.3 + 2 * phase)
        pitch.append(base * (1.0 + 0.24 * bend))
        swell.append(max(0.0, 0.3 + 0.45 * bend) ** 1.5)
    src = noise(n)
    a = bandpass(src, pitch, 22.0)
    b = bandpass(src, [p * 1.52 for p in pitch], 30.0)
    return level([(u + 0.45 * v) * s for u, v, s in zip(a, b, swell)], 0.030)


def thunder():
    """A splintering crack, then a long low roll. Returns a stereo pair."""
    n = samples(7.0)
    out = []
    # Both ears share the strike's timing but not its noise.
    cracks = [(0.0, 1.0)] + [(rng.uniform(0.02, 0.45), rng.uniform(0.25, 0.8)) for _ in range(9)]
    bumps = [(0.15, 1.0, 0.25)] + [(rng.uniform(0.6, 4.2), rng.uniform(0.35, 0.8), rng.uniform(0.2, 0.55)) for _ in range(6)]
    for side in range(2):
        x = [0.0] * n
        for at, gain in cracks:
            burst = decay(highpass(noise(samples(0.22)), 700), 28)
            mix(x, burst, samples(at + 0.004 * side), 0.55 * gain)
        roll = level(lowpass(lowpass(noise(n), 140), 140), 1.0)
        growl = level(lowpass(highpass(noise(n), 90), 420), 1.0)
        env = [0.0] * n
        for at, gain, width in bumps:
            first = samples(at)
            for i in range(max(0, first - samples(width)), n):
                t = (i - first) / RATE
                env[i] += gain * (math.exp(-(t / width) ** 2) if t < 0 else math.exp(-t / (width * 2.2)))
        phase = 0.0
        for i in range(n):
            t = i / RATE
            phase += 2.0 * math.pi * (34.0 + 18.0 * math.exp(-t)) / RATE
            x[i] += (roll[i] * 0.30 + growl[i] * 0.09 + math.sin(phase) * 0.14) * env[i] * math.exp(-0.22 * t)
        out.append(fade(x, 0.002, 1.2))
    return out


def rain_thunder():
    n = samples(33.0)
    left, right = rain_bed(n), rain_bed(n)
    for _ in range(2600):  # individual drops striking the glass
        hz = rng.uniform(1800, 5200)
        length = samples(0.014)
        drop = decay([a * 0.6 + b * 0.5 for a, b in zip(tone(length, hz), highpass(noise(length), 2500))], 380)
        at, pan, gain = rng.randrange(n), rng.random(), rng.uniform(0.03, 0.2) * rng.random()
        mix(left, drop, at, gain * (1.0 - pan))
        mix(right, drop, at, gain * pan)
    mix(left, wind_howl(n, 430.0, 0.0))
    mix(right, wind_howl(n, 465.0, 1.7))
    for start, gain in THUNDER:
        boom_l, boom_r = thunder()
        mix(left, boom_l, samples(start), gain)
        mix(right, boom_r, samples(start), gain)
    # Soft limit so the cracks stay loud without pushing the rain down.
    left = [math.tanh(v * 1.3) for v in seamless(left, 1.0)]
    right = [math.tanh(v * 1.3) for v in seamless(right, 1.0)]
    save("rain_thunder_loop.wav", left, 0.92, right)


def phone_ring():
    x = [0.0] * samples(3.0)
    n = samples(0.45)
    for start in (0.0, 0.65):
        bell = [a + b + 0.5 * c for a, b, c in zip(tone(n, 880), tone(n, 1109), tone(n, 2217))]
        # The clapper hits the bell about 22 times a second.
        bell = [v * (0.35 + 0.65 * math.exp(-60.0 * ((i / RATE) % 0.045))) for i, v in enumerate(bell)]
        mix(x, fade(bell, 0.003, 0.08), samples(start))
    save("phone_ring.wav", x, 0.55)


def handset_pickup():
    x = [0.0] * samples(0.6)
    for start, gain, hz in ((0.0, 1.0, 1400), (0.09, 0.6, 900), (0.16, 0.35, 2200)):
        n = samples(0.07)
        clack = [a * 0.7 + b * 0.5 for a, b in zip(lowpass(noise(n), 3500), tone(n, hz))]
        mix(x, decay(clack, 70), samples(start), gain)
    n = samples(0.38)
    mix(x, fade(tone(n, 425), 0.02, 0.1), samples(0.2), 0.12)  # line opening
    mix(x, fade(noise(n), 0.02, 0.1), samples(0.2), 0.04)
    save("handset_pickup.wav", x, 0.7)


def relay(gain=1.0):
    """A relay snapping over: sharp contact tick, tiny metal ring, armature thud."""
    n = samples(0.05)
    tick = decay(highpass(noise(n), 3000), 900)
    ring = decay(tone(n, 4300), 260)
    ring2 = decay(tone(n, 2650), 190)
    thud = decay(tone(n, 190), 120)
    return [gain * (a + 0.35 * b + 0.3 * c + 0.6 * d) for a, b, c, d in zip(tick, ring, ring2, thud)]


def radio_static():
    """Squelch opens with a relay snap, crackles around a whistle, then slams shut."""
    n = samples(1.0)
    x = level(lowpass(highpass(noise(n), 500), 3600), 0.3)
    gain = 1.0
    for i in range(n):
        if i % samples(0.028) == 0:
            gain = rng.uniform(0.3, 1.0)
        t = i / RATE
        burst = 1.6 if t < 0.07 or 0.8 < t < 0.9 else 1.0
        x[i] = math.tanh(x[i] * gain * burst * 2.0)
    phase = 0.0
    for i in range(samples(0.8)):
        phase += 2.0 * math.pi * (2100 - 1500 * i / samples(0.8)) / RATE
        x[i] += math.sin(phase) * 0.09
    x = fade(x[:samples(0.9)], 0.004, 0.012) + [0.0] * samples(0.12)
    mix(x, relay(), 0, 0.9)
    mix(x, relay(), samples(0.91), 0.7)
    save("radio_static.wav", x, 0.6)


def button_click():
    x = [0.0] * samples(0.16)
    mix(x, relay(1.0))
    mix(x, relay(0.55), samples(0.062))
    save("button_click.wav", x, 0.75)


def battery_beep():
    x = [0.0] * samples(1.4)
    n = samples(0.14)
    for start in (0.0, 0.22):
        mix(x, fade(tone(n, 1568), 0.005, 0.02), samples(start))
    save("battery_beep.wav", x, 0.35)


def flood_rush():
    n = samples(8.5)
    roar = lowpass(noise(n), 320)
    foam = lowpass(highpass(noise(n), 400), 1800)
    x = []
    for i in range(n):
        t = i / RATE
        swell = 0.8 + 0.2 * math.sin(2 * math.pi * t / 2.7) * math.sin(2 * math.pi * t / 1.3)
        x.append((roar[i] * 3.0 + foam[i] * 0.6) * swell)
    for _ in range(14):  # debris knocking in the current
        length = samples(0.25)
        thud = decay(tone(length, rng.uniform(60, 130)), 18)
        mix(x, fade(thud), rng.randrange(n - length), rng.uniform(0.4, 0.9))
    save("flood_rush.wav", seamless(x), 0.7)


def generator_hum():
    n = samples(6.5)
    rumble = lowpass(noise(n), 200)
    x = []
    for i in range(n):
        t = i / RATE
        cough = 1.0
        for at in (1.9, 2.15, 4.6):  # the engine misses a beat
            cough -= 0.75 * math.exp(-((t - at) / 0.06) ** 2)
        firing = 0.6 + 0.4 * math.exp(-8.0 * ((t * 24.0) % 1.0))
        hum = sum(math.sin(2 * math.pi * hz * t) * g for hz, g in ((60, 1.0), (120, 0.5), (180, 0.25), (240, 0.12)))
        x.append((hum * firing + rumble[i] * 1.5) * cough)
    save("generator_hum.wav", seamless(x), 0.55)


def dawn_wind():
    n = samples(11.0)
    air = lowpass(highpass(noise(n), 150), 700)
    x = []
    for i in range(n):
        t = i / RATE
        x.append(air[i] * (0.55 + 0.45 * math.sin(2 * math.pi * t / 5.0)))
    for start, hz in ((1.2, 3100), (1.42, 3500), (4.8, 2800), (7.6, 3300), (7.82, 3300), (8.05, 3700)):
        length = samples(0.13)
        chirp, phase = [], 0.0
        for i in range(length):
            phase += 2.0 * math.pi * (hz + 600.0 * math.sin(math.pi * i / length)) / RATE
            chirp.append(math.sin(phase))
        mix(x, fade(chirp, 0.02, 0.05), samples(start), 0.07)
    save("dawn_wind.wav", seamless(x, 1.0), 0.45)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for build in (rain_thunder, phone_ring, handset_pickup, radio_static, button_click,
                  battery_beep, flood_rush, generator_hum, dawn_wind):
        build()
