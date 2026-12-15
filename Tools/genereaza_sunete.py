"""
Generează clipurile audio ale proiectului Unsteady, procedural (fără fișiere descărcate).

Rulare:  python Tools/genereaza_sunete.py
Scrie fișierele .wav (mono, 44.1 kHz, 16 biți) în Assets/Resources/Sunete/Clipuri/.

Fiecare sunet e construit din zgomot filtrat și sinusoide, ca să fie scurt, ușor pe Quest
și liber de drepturi (e generat de noi). Buclele (apă, marker, bzzz) se repetă fără pocnitură:
capetele se suprapun cu un crossfade, iar bzzz-ul are un număr întreg de perioade.
"""
import os
import wave

import numpy as np
from scipy import signal

SR = 44100
RNG = np.random.default_rng(20261215)
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Sunete", "Clipuri")


def t(sec):
    return np.arange(int(SR * sec)) / SR


def zgomot(sec):
    return RNG.standard_normal(int(SR * sec))


def bandpass(x, lo, hi, ordin=2):
    sos = signal.butter(ordin, [lo, hi], btype="bandpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def lowpass(x, f, ordin=2):
    sos = signal.butter(ordin, f, btype="lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def highpass(x, f, ordin=2):
    sos = signal.butter(ordin, f, btype="highpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def normalizeaza(x, varf=0.85):
    m = np.max(np.abs(x))
    return x if m == 0 else x * (varf / m)


def fade(x, inceput=0.003, sfarsit=0.01):
    a, b = int(SR * inceput), int(SR * sfarsit)
    x = x.copy()
    if a:
        x[:a] *= np.linspace(0, 1, a)
    if b:
        x[-b:] *= np.linspace(1, 0, b)
    return x


def bucla(x, suprapunere=0.25):
    """Face din x o buclă fără pocnitură: ultima parte se topește peste început."""
    n = int(SR * suprapunere)
    corp, coada = x[:-n].copy(), x[-n:]
    rampa = np.linspace(0, 1, n)
    corp[:n] = corp[:n] * rampa + coada * (1 - rampa)
    return corp


def salveaza(nume, x):
    os.makedirs(OUT, exist_ok=True)
    date = np.clip(x, -1, 1)
    date = (date * 32767).astype("<i2")
    cale = os.path.join(OUT, nume + ".wav")
    with wave.open(cale, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(date.tobytes())
    print(f"{nume}.wav  {len(x) / SR:.2f} s")


# ---------------- apă ----------------

def apa_bucla():
    sec = 2.25
    x = zgomot(sec)
    corp = bandpass(x, 300, 3200)
    # „clipocit”: bule scurte la frecvențe întâmplătoare
    bule = np.zeros_like(corp)
    for _ in range(70):
        start = RNG.integers(0, len(corp) - 3000)
        f = RNG.uniform(500, 1400)
        tt = t(0.05)
        b = np.sin(2 * np.pi * f * (1 + 6 * tt) * tt) * np.exp(-tt * 70)
        bule[start:start + len(b)] += b * RNG.uniform(0.2, 0.6)
    # curgere neregulată (debitul pulsează puțin)
    tt = t(sec)
    mod = 1 + 0.25 * np.sin(2 * np.pi * 3.1 * tt) + 0.15 * np.sin(2 * np.pi * 7.3 * tt + 1)
    x = normalizeaza(corp * mod + bule * 0.5, 0.7)
    return bucla(x)


def stropi(i):
    sec = 0.18
    x = zgomot(sec)
    lo, hi = [(800, 5000), (1200, 7000), (600, 4000)][i]
    x = bandpass(x, lo, hi)
    tt = t(sec)
    env = np.exp(-tt * RNG.uniform(28, 40))
    # două-trei impacturi mici, ca la o picătură care se sparge
    for d in RNG.uniform(0.02, 0.08, 2):
        k = int(d * SR)
        env[k:] += 0.4 * np.exp(-(tt[: len(env) - k]) * 45)
    return fade(normalizeaza(x * env, 0.8), 0.001, 0.02)


# ---------------- tastatură și butoane ----------------

def click(f_corp, f_zgomot, sec, cadere, varf=0.85):
    tt = t(sec)
    ton = np.sin(2 * np.pi * f_corp * tt) * np.exp(-tt * cadere)
    pac = highpass(zgomot(sec), f_zgomot) * np.exp(-tt * cadere * 3)
    return fade(normalizeaza(ton * 0.6 + pac * 0.5, varf), 0.0005, 0.01)


def tasta():
    # click scurt de plastic, ca o tastă mecanică ușoară
    a = click(1900, 2500, 0.07, 90)
    b = click(900, 1500, 0.05, 120) * 0.5       # revenirea tastei
    x = np.zeros(int(SR * 0.09))
    x[: len(a)] += a
    k = int(0.022 * SR)
    x[k:k + len(b)] += b
    return fade(normalizeaza(x, 0.75), 0.0005, 0.01)


def tasta_gresita():
    # mai jos și mai „surd”, cu un mic buzz: se aude imediat că e altceva
    tt = t(0.16)
    ton = signal.square(2 * np.pi * 180 * tt) * np.exp(-tt * 22)
    ton = lowpass(ton, 1200)
    pac = click(600, 900, 0.16, 60)
    return fade(normalizeaza(ton * 0.5 + pac * 0.6, 0.7), 0.0005, 0.02)


def buton():
    # „pop” moale, pentru butoanele din panouri
    tt = t(0.09)
    f = 900 * np.exp(-tt * 18) + 500
    ton = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt * 45)
    return fade(normalizeaza(ton + 0.15 * highpass(zgomot(0.09), 3000) * np.exp(-tt * 200), 0.7), 0.0005, 0.01)


# ---------------- tablă ----------------

def marker_bucla():
    sec = 1.6
    x = bandpass(zgomot(sec), 1800, 6500, 3)
    tt = t(sec)
    # scârțâit sacadat: fibra vârfului „sare” pe suprafață
    sac = 0.55 + 0.45 * np.abs(np.sin(2 * np.pi * 11 * tt + 2 * np.sin(2 * np.pi * 1.3 * tt)))
    scart = np.sin(2 * np.pi * (2600 + 300 * np.sin(2 * np.pi * 0.7 * tt)) * tt) * 0.08
    x = normalizeaza(x * sac + scart, 0.5)
    return bucla(x, 0.2)


# ---------------- flux ----------------

def ding():
    # clopoțel scurt: armonici neîntregi care se sting
    sec = 1.1
    tt = t(sec)
    f0 = 1320
    x = np.zeros_like(tt)
    for mult, amp, cadere in [(1, 1.0, 4.5), (2.76, 0.45, 7), (5.4, 0.25, 11), (8.93, 0.12, 16)]:
        x += amp * np.sin(2 * np.pi * f0 * mult * tt) * np.exp(-tt * cadere)
    x[: int(0.002 * SR)] *= np.linspace(0, 1, int(0.002 * SR))
    return fade(normalizeaza(x, 0.7), 0.0, 0.05)


# ---------------- testează-ți mâna ----------------

def bzzz_bucla():
    f = 110.0
    perioade = 66                      # 0,6 s, număr întreg de perioade = buclă perfectă
    n = int(round(SR * perioade / f))
    tt = np.arange(n) / SR
    f_real = perioade / (n / SR)
    x = signal.sawtooth(2 * np.pi * f_real * tt) + 0.5 * signal.square(2 * np.pi * f_real * 2 * tt)
    x = lowpass(np.tile(x, 3), 2500)[n:2 * n]   # filtrăm pe 3 copii și păstrăm mijlocul: fără pocnitură la cusătură
    return normalizeaza(x, 0.45)


if __name__ == "__main__":
    salveaza("apa_bucla", apa_bucla())
    for i in range(3):
        salveaza(f"stropi_{i + 1}", stropi(i))
    salveaza("tasta", tasta())
    salveaza("tasta_gresita", tasta_gresita())
    salveaza("buton", buton())
    salveaza("marker_bucla", marker_bucla())
    salveaza("ding", ding())
    salveaza("bzzz_bucla", bzzz_bucla())
