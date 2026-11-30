"""
Hunter vs Dino - placeholder chiptune audio generator (sound effects + music loops).

Everything is synthesized from oscillators and noise, so there are no license questions and the
sounds match the pixel-art style. Replace any WAV later with real audio of the same name.

Usage (from the project root):
    python -I Tools/audio/make_audio.py
Writes Assets/_Game/Audio/SFX/*.wav and Assets/_Game/Audio/Music/*.wav (mono, 16-bit).
"""
import os
import wave
import numpy as np

SFX_RATE = 44100
MUSIC_RATE = 22050
ROOT = os.path.join("Assets", "_Game", "Audio")
rng = np.random.default_rng(42)


# ------------------------------------------------------------------ helpers
def t_axis(dur, rate):
    return np.arange(int(dur * rate)) / rate


def osc(kind, freq, dur, rate, duty=0.5):
    """freq can be a number or an array (pitch envelope). Phase-accumulated so sweeps are clean."""
    n = int(dur * rate)
    f = np.full(n, freq, dtype=np.float64) if np.isscalar(freq) else np.asarray(freq, dtype=np.float64)[:n]
    phase = np.cumsum(f / rate) % 1.0
    if kind == "sine":
        return np.sin(2 * np.pi * phase)
    if kind == "square":
        return np.where(phase < duty, 1.0, -1.0)
    if kind == "triangle":
        return 4 * np.abs(phase - 0.5) - 1
    if kind == "saw":
        return 2 * phase - 1
    raise ValueError(kind)


def noise(dur, rate, color="white"):
    n = int(dur * rate)
    w = rng.uniform(-1, 1, n)
    if color == "brown":
        b = np.cumsum(w)
        b -= np.linspace(b[0], b[-1], n)  # remove drift so it loops/ends at zero
        return b / (np.max(np.abs(b)) + 1e-9)
    return w


def lowpass(x, amount):
    """One-pole low-pass; amount 0..1 (higher = darker)."""
    y = np.empty_like(x)
    acc = 0.0
    a = 1 - amount
    for i, v in enumerate(x):
        acc += a * (v - acc)
        y[i] = acc
    return y


def env(n, attack=0.005, decay=None, rate=SFX_RATE, curve=4.0):
    """Exponential decay envelope with a short attack (5 ms fades everywhere = no clicks)."""
    t = np.arange(n) / rate
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    total = n / rate
    d = np.exp(-curve * t / (decay or total))
    tail = np.clip((total - t) / 0.005, 0, 1)
    return a * d * tail


def sweep(f0, f1, dur, rate, exp=True):
    n = int(dur * rate)
    return np.geomspace(f0, f1, n) if exp else np.linspace(f0, f1, n)


def write(path, x, rate, gain=0.9):
    x = np.asarray(x, dtype=np.float64)
    peak = np.max(np.abs(x)) + 1e-9
    x = x / peak * gain
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(data.tobytes())
    print(f"wrote {path} ({len(x) / rate:.2f}s)")


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def at(x, offset, rate):
    return np.concatenate([np.zeros(int(offset * rate)), x])


R = SFX_RATE


def tone(kind, f, dur, decay=None, duty=0.5, curve=4.0, attack=0.005):
    x = osc(kind, f, dur, R, duty)
    return x * env(len(x), attack, decay, R, curve)


# ------------------------------------------------------------------ sound effects
SFX = {}
SFX["shoot_rifle"] = mix(tone("square", sweep(900, 220, 0.09, R), 0.09, duty=0.25),
                         noise(0.06, R) * env(int(0.06 * R), curve=8) * 0.6)
SFX["shoot_shotgun"] = mix(lowpass(noise(0.22, R), 0.6) * env(int(0.22 * R), curve=5),
                           tone("square", sweep(300, 80, 0.15, R), 0.15, duty=0.3) * 0.5)
SFX["shoot_harpoon"] = mix(tone("triangle", sweep(400, 90, 0.18, R), 0.18),
                           lowpass(noise(0.12, R), 0.8) * env(int(0.12 * R)) * 0.5)
SFX["slash"] = lowpass(noise(0.14, R), 0.3) * env(int(0.14 * R), attack=0.02, curve=3) * \
    (0.5 + 0.5 * np.sin(np.linspace(0, np.pi, int(0.14 * R))))
SFX["throw"] = lowpass(noise(0.25, R), 0.7) * np.sin(np.linspace(0, np.pi, int(0.25 * R))) ** 2
SFX["explosion"] = mix(lowpass(noise(0.7, R, "white"), 0.92) * env(int(0.7 * R), curve=4) * 1.4,
                       tone("sine", sweep(120, 35, 0.5, R), 0.5) * 0.9)
SFX["trap_snap"] = mix(tone("square", 1800, 0.03, duty=0.5, curve=10),
                       at(tone("square", 1200, 0.05, duty=0.3, curve=8), 0.02, R),
                       noise(0.04, R) * env(int(0.04 * R), curve=10) * 0.5)
SFX["trap_drop"] = tone("triangle", sweep(500, 300, 0.06, R), 0.06, curve=6)
SFX["hit"] = mix(tone("square", sweep(600, 300, 0.04, R), 0.04, duty=0.5, curve=6) * 0.6,
                 noise(0.03, R) * env(int(0.03 * R), curve=10) * 0.5)
SFX["enemy_death"] = mix(tone("square", sweep(320, 70, 0.16, R), 0.16, duty=0.4),
                         lowpass(noise(0.12, R), 0.7) * env(int(0.12 * R), curve=6) * 0.6)
SFX["player_hurt"] = mix(tone("square", sweep(220, 90, 0.22, R), 0.22, duty=0.5, curve=3),
                         tone("square", sweep(233, 95, 0.22, R), 0.22, duty=0.25, curve=3) * 0.7)
SFX["pickup_xp"] = tone("sine", sweep(880, 1320, 0.09, R), 0.09, curve=5)
SFX["pickup_dna"] = mix(*[at(tone("square", f, 0.09, duty=0.25, curve=5) * 0.7, i * 0.05, R)
                          for i, f in enumerate([1046, 1318, 1568, 2093])])
SFX["pickup_meat"] = mix(lowpass(noise(0.08, R), 0.5) * env(int(0.08 * R), curve=6),
                         at(lowpass(noise(0.08, R), 0.5) * env(int(0.08 * R), curve=6), 0.1, R),
                         at(tone("triangle", 660, 0.15, curve=4) * 0.6, 0.18, R))
SFX["levelup"] = mix(*[at(tone("square", f, 0.16, duty=0.5, curve=3) * 0.6, i * 0.11, R)
                       for i, f in enumerate([523, 659, 784, 1046])])
SFX["evolution"] = mix(*[at(tone("square", f, 0.22, duty=0.25, curve=2.5) * 0.6, i * 0.09, R)
                         for i, f in enumerate([392, 523, 659, 784, 1046, 1318])],
                       at(tone("triangle", 1046, 0.6, curve=2) * 0.5, 0.5, R))
SFX["tame"] = mix(*[at(tone("triangle", f, 0.14, curve=3), i * 0.07, R)
                    for i, f in enumerate([659, 880, 1108, 1318])],
                  at(tone("square", 1760, 0.2, duty=0.125, curve=3) * 0.3, 0.28, R))
SFX["roar"] = (lowpass(noise(1.1, R), 0.85) * 0.8 + osc("saw", sweep(95, 55, 1.1, R), 1.1, R) * 0.6
               * (1 + 0.4 * np.sin(2 * np.pi * 18 * t_axis(1.1, R)))) * env(int(1.1 * R), attack=0.08, curve=2.5)
SFX["boss_spawn"] = mix(tone("saw", 110, 1.0, curve=1.5, attack=0.05) * 0.6,
                        tone("saw", 164.8, 1.0, curve=1.5, attack=0.05) * 0.5,
                        tone("square", 55, 1.0, curve=1.5, attack=0.05, duty=0.5) * 0.4)
SFX["ui_click"] = lowpass(noise(0.02, R), 0.2) * env(int(0.02 * R), attack=0.001, curve=6)
SFX["ui_select"] = tone("square", 1320, 0.05, duty=0.25, curve=6)
SFX["victory"] = mix(*[at(tone("square", f, d, duty=0.5, curve=2) * 0.6, s, R)
                       for f, s, d in [(523, 0, .15), (659, .15, .15), (784, .3, .15), (1046, .45, .5),
                                       (784, .45, .5), (659, .45, .5)]])
SFX["gameover"] = mix(*[at(tone("square", f, 0.3, duty=0.5, curve=2) * 0.6, i * 0.25, R)
                        for i, f in enumerate([392, 370, 349, 262])])

# ------------------------------------------------------------------ music
MR = MUSIC_RATE
NOTE = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(name):
    """'A3' -> Hz."""
    n, octave = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((NOTE[n] + 12 * (octave + 1) - 69) / 12)


def note_wave(kind, f, dur, vol, duty=0.5, decay=4.0):
    x = osc(kind, f, dur, MR, duty)
    return x * env(len(x), 0.004, None, MR, decay) * vol


def drum(kind, dur):
    if kind == "kick":
        x = osc("sine", sweep(150, 40, dur, MR), dur, MR)
        return x * env(len(x), 0.001, None, MR, 6)
    if kind == "snare":
        x = noise(dur, MR) * 0.8 + osc("triangle", 190, dur, MR) * 0.4
        return x * env(len(x), 0.001, None, MR, 9)
    x = noise(dur, MR)  # hat
    return x * env(len(x), 0.001, None, MR, 25) * 0.5


def render_song(bpm, bars, chords, lead, drums, style):
    """chords: list of (root, minor) per bar; lead: list of notes per 8th ('-' = rest); drums: 16-step pattern."""
    beat = 60.0 / bpm
    step = beat / 2  # 8th note
    total = int(bars * 4 * beat * MR)
    out = np.zeros(total + MR)

    def place(x, t):
        i = int(t * MR)
        out[i:i + len(x)] += x[:len(out) - i]

    for bar in range(bars):
        root, minor = chords[bar % len(chords)]
        r = hz(root + "2")
        third = r * (2 ** ((3 if minor else 4) / 12))
        fifth = r * (2 ** (7 / 12))
        t0 = bar * 4 * beat
        # bass: root on 8ths with an octave jump
        for s in range(8):
            f = r if s % 4 != 2 else r * 2
            place(note_wave("triangle", f, step * 0.95, style["bass"]), t0 + s * step)
        # arpeggio: 16ths up the chord
        arp = [r * 2, third * 2, fifth * 2, r * 4]
        for s in range(16):
            place(note_wave("square", arp[s % 4], step * 0.45, style["arp"], duty=0.125, decay=8), t0 + s * step / 2)
        # drums
        for s, hit in enumerate(drums):
            if hit != ".":
                place(drum({"k": "kick", "s": "snare", "h": "hat"}[hit], 0.18) * style["drums"], t0 + s * step / 2)
    # lead melody over the whole song
    for i, n in enumerate(lead):
        if n != "-":
            place(note_wave("square", hz(n), step * 0.9, style["lead"], duty=0.25, decay=2.5), i * step)

    out = out[:total]
    # tiny fades so the loop seam doesn't click
    fade = int(0.004 * MR)
    out[:fade] *= np.linspace(0, 1, fade)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out


def melody(phrases, repeat):
    seq = []
    for _ in range(repeat):
        for p in phrases:
            seq += p.split()
    return seq


songs = {
    # Calm expedition camp: A minor, slow, soft drums.
    "music_menu": render_song(
        92, 8, [("A", True), ("E", True), ("F", False), ("G", False)],
        melody(["A4 - C5 - E5 - D5 -", "C5 - B4 - G4 - - -", "A4 - C5 - F5 - E5 -", "D5 - B4 - G4 - B4 -"], 2),
        "k...h...s...h...", dict(bass=0.35, arp=0.10, lead=0.22, drums=0.25)),
    # The hunt: driving A minor groove.
    "music_game": render_song(
        138, 16, [("A", True), ("F", False), ("C", False), ("G", False)],
        melody(["E5 - E5 D5 C5 - A4 -", "F5 - E5 - C5 - - -", "G5 - E5 - C5 D5 E5 -", "D5 - B4 - G4 - B4 D5"], 4),
        "k.h.s.h.k.k.s.h.", dict(bass=0.42, arp=0.12, lead=0.24, drums=0.5)),
    # T-Rex: fast D minor, heavier drums.
    "music_boss": render_song(
        160, 8, [("D", True), ("A#", False), ("C", False), ("A", False)],
        melody(["D5 D5 F5 D5 A5 - G5 F5", "F5 F5 A#5 F5 D6 - C6 A#5", "G5 G5 C6 G5 E5 - G5 -", "A5 - G5 - E5 - C#5 -"], 2),
        "kkh.s.hkk.h.s.hh", dict(bass=0.5, arp=0.13, lead=0.26, drums=0.65)),
}


def main():
    for name, x in SFX.items():
        write(os.path.join(ROOT, "SFX", name + ".wav"), x, SFX_RATE)
    for name, x in songs.items():
        write(os.path.join(ROOT, "Music", name + ".wav"), x, MUSIC_RATE, gain=0.85)


if __name__ == "__main__":
    main()
