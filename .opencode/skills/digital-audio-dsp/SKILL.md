---
name: Digital Audio DSP
description: "DSP theory and filter math applied to the HidaEQ 4-channel 31-band graphic equalizer controller. Activate when computing or plotting frequency responses, designing or explaining biquad/IIR/FIR filters, converting raw values to dB, reasoning about Q, bandwidth, headroom, clipping or crossovers, or evaluating DSP libraries (NWaves, NAudio, MathNet) for this repo."
---

# Digital Audio DSP (HidaEQ)

## When to activate

- Computing or plotting the theoretical frequency response of the 31 EQ bands.
- Converting between device raw values and dB (EQ gains, in/out volumes).
- Questions about band spacing, Q, bandwidth, filter order, phase, headroom, clipping.
- Explaining or modeling the per-channel lowpass/highpass crossover codes.
- Evaluating whether a DSP NuGet library (NWaves, NAudio, MathNet.*) is justified.
- Any mention of FFT, biquad, IIR, FIR, RBJ cookbook, shelf/peak/notch filters.

Do NOT activate for: HID framing/command bytes (see `docs/usb/COMMANDS.md`), chart rendering
(see `audio-visualization` skill), custom painting (see `advanced-graphics` skill).

## Project context

- **The DSP runs inside the hardware.** The PC app (`]-[iDaEQ`, WinForms net472, SDK-style
  `EQControl.csproj`, LangVersion 14) is a remote control over USB HID (VID 0x0483, PID 0x8462).
  **No audio ever streams through the PC.** Never implement PC-side audio processing unless the
  user explicitly asks for it; local DSP math exists ONLY to draw theoretical response curves and
  validate parameters before they are queued to the device.
- 31 fixed ISO bands per channel (`glob_para.fre_str`): 20, 25, 31.5, 40, 50, 63, 80, 100, 125,
  150, 200, 250, 315, 400, 500, 630, 800, 1k, 1.25k, 1.6k, 2k, 2.5k, 3.15k, 4k, 5k, 6.3k, 8k,
  10k, 12.5k, 16k, 20k Hz. 4 channels (`para.Max_GEQCH = 4`, `para.Max_BAND = 31`).
- Gain mapping (confirmed from UI code, `EQBar.timer1_Tick`, `EQForm` volume handlers):
  | Parameter | Raw range | Formula | Default | dB range |
  |---|---|---|---|---|
  | `eq_gain[ch,band]` | 0..120 (byte) | `dB = raw * 0.2 - 12` | 60 | ±12 dB, 0.2 dB steps |
  | `in_vol`, `out_vol[ch]` | 0..80 (int16 LE, UI cap ✅; up to 160 ⚠️ unverified) | `dB = raw * 0.5 - 40` | 80 | −40..0 dB, 0.5 dB steps |
  Note: the UI scrollbars (`In_vol`, `outvol1..4`) currently cap at `Maximum = 80` (0 dB).
- Device internals (filter topology, sample rate, crossover units, delay units) are **unknown**.
  For theoretical curves assume `fs = 48000` Hz and label the plot "theoretical / assumed fs".
- `lowpass[ch]` default 300, `highpass[ch]` default 20 (16-bit codes, likely frequency codes —
  unconfirmed, see `docs/usb/DEVICE.md`). `delay[ch]` is 1 byte, units unknown.
- This is a **GRAPHIC** equalizer: fixed band count, fixed ISO center frequencies, no per-band
  Q or filter-type selection, no per-band enable. Only global bypass (`eq_passflag`) exists.
- No DSP or charting NuGet packages are installed (only `System.Resources.Extensions`).

### Band spacing math (ISO 1/3-octave)

- Ideal ratio: `f[n+1] = f[n] * 2^(1/3) ≈ f[n] * 1.2599`. From 20 Hz:
  `20 * 2^(30/3) = 20 * 1024 = 20480 Hz ≈ 20 kHz` → exactly 31 bands.
- Displayed values are rounded to ISO 266 preferred frequencies (…, 1k, 1.25k, 1.6k, 2k, …).
  Actual ratios in `fre_str` are 1.25–1.27, close to 1.2599.
- Relative bandwidth of a 1/3-octave band: `2^(1/6) - 2^(-1/6) ≈ 0.2316` → ~23.2 % of f0.
- Equivalent Q for plotting a band: `Q = f0 / BW ≈ 1 / 0.2316 ≈ 4.32`. The device's real
  per-band Q is unknown; Q ≈ 4.32 is the standard 1/3-octave approximation for curves.

## Procedures

1. **dB conversions**: always use the formulas above on the RAW value stored in `para`
   (`eq_gain` is raw 0..120, not dB). Round display to 1 decimal (`F1`), like `EQBar`.
2. **Theoretical response of one channel**: for each band with gain ≠ 0 dB, build an RBJ peaking
   biquad at `f0 = fre_str[band]`, `Q = 4.32`, `fs = 48000`; evaluate the complex response
   H(z), z = e^(j2πf/fs) at N log-spaced frequencies (20 Hz..20 kHz, N ≈ plot width in px);
   **multiply** all complex responses (cascade) and plot `20·log10(|H_total|)`.
3. **Crossover curves** (if ever plotted): treat `lowpass`/`highpass` codes as unconfirmed —
   do not invent Hz mappings; plot only after hardware verification.
4. **FFT**: needed only if a real analysis feature is requested (it is not today). If so,
   evaluate NWaves first (pure DSP, netstandard2.0, MIT). Never for device communication.
5. **Library adoption gate**: concrete feature → check target-framework compatibility (net472,
   Prefer32Bit) → check license (prefer MIT) → check maintenance activity → propose to the user
   in chat → install NOTHING until approved.

## Best practices

- **IIR vs FIR**: hardware EQs of this class are virtually always cascaded IIR biquads (cheap,
  minimum-phase, low latency, low gain range). FIR is irrelevant for this product; do not add it.
- **Graphic vs parametric**: a parametric EQ exposes f0/Q/gain/type per band; this device exposes
  only gain per fixed band. UI and docs must never imply tunable Q or movable frequencies.
- **Headroom / clipping**: ±12 dB per band, but boosts in adjacent bands ADD (worst case several
  bands at +12 dB → >+20 dB locally inside the DSP). There is no limiter in the device
  (capability list in `parametric-equalizer` skill). Warn users about stacked boosts and
  recommend **complementary cuts** (cut neighboring bands instead of boosting one) plus keeping
  `in_vol`/`out_vol` trim (each ±40 dB capable, UI capped at 0 dB) as make-up gain.
- **Phase**: cascaded peaking filters rotate phase near each f0 and add group delay; the device
  gives no visibility into this. Keep statements qualitative ("phase shifts near boosted bands").
- **Crossover concept**: per-channel LP + HP strongly suggests sub/main speaker splits
  (e.g., ch with LP≈sub range, ch with HP≈main range). Butterworth/Linkwitz-Riley are the usual
  topologies, but the device's slope and code→Hz mapping are unconfirmed — say so explicitly.
- Keep all DSP math in a separate static class (e.g., `Dsp/Biquad.cs`), pure `double` in/out,
  no WinForms or HID dependencies — testable without hardware.

### Library evaluation

| Library | What it is | net472? | License | Verdict for HidaEQ |
|---|---|---|---|---|
| NAudio | Audio I/O (WASAPI/DirectSound), some DSP | yes | MIT | **NOT needed** — no audio flows through the PC |
| NWaves | Pure DSP: filters, FFT, spectra | netstandard2.0 → yes | MIT | First candidate IF a real DSP/FFT feature is approved |
| MathNet.Numerics | General numerics incl. FFT | net462+ → yes | MIT | Works but heavy for this narrow use |
| MathNet.Filtering | IIR/FIR filter design | netstandard → yes | MIT | **Less maintained** — check GitHub activity before adopting |

Rule: install NOTHING until a concrete feature needs it. `System.Numerics.Complex` is available
in-box but requires `<Reference Include="System.Numerics" />` in the csproj; a tiny local
(re, im) struct avoids even that (see code below).

## Code examples

RBJ Audio EQ Cookbook biquads — coefficients as functions of `f0`, `gainDb`, `Q`, `fs`
(alpha = sin(w0)/(2Q), A = 10^(gainDb/40), w0 = 2π·f0/fs):

```csharp
using System;

/// RBJ Audio EQ Cookbook biquads. Coefficients left un-normalized (divide by A0 at use site).
public sealed class Biquad
{
    public double B0, B1, B2, A0, A1, A2;

    private static double W0(double f0, double fs) => 2 * Math.PI * f0 / fs;
    private static double Alpha(double w0, double q) => Math.Sin(w0) / (2 * q);

    public static Biquad PeakingEQ(double f0, double gainDb, double q, double fs)
    {
        double a = Math.Pow(10, gainDb / 40), w0 = W0(f0, fs);
        double al = Alpha(w0, q), c = Math.Cos(w0);
        return new Biquad { B0 = 1 + al * a, B1 = -2 * c, B2 = 1 - al * a,
                            A0 = 1 + al / a, A1 = -2 * c, A2 = 1 - al / a };
    }

    public static Biquad LowShelf(double f0, double gainDb, double q, double fs)
    {
        double a = Math.Pow(10, gainDb / 40), w0 = W0(f0, fs);
        double al = Alpha(w0, q), c = Math.Cos(w0), s = 2 * Math.Sqrt(a) * al;
        return new Biquad { B0 = a * ((a + 1) - (a - 1) * c + s), B1 = 2 * a * ((a - 1) - (a + 1) * c),
                            B2 = a * ((a + 1) - (a - 1) * c - s),
                            A0 = (a + 1) + (a - 1) * c + s, A1 = -2 * ((a - 1) + (a + 1) * c),
                            A2 = (a + 1) + (a - 1) * c - s };
    }

    public static Biquad HighShelf(double f0, double gainDb, double q, double fs)
    {
        double a = Math.Pow(10, gainDb / 40), w0 = W0(f0, fs);
        double al = Alpha(w0, q), c = Math.Cos(w0), s = 2 * Math.Sqrt(a) * al;
        return new Biquad { B0 = a * ((a + 1) + (a - 1) * c + s), B1 = -2 * a * ((a - 1) + (a + 1) * c),
                            B2 = a * ((a + 1) + (a - 1) * c - s),
                            A0 = (a + 1) - (a - 1) * c + s, A1 = 2 * ((a - 1) - (a + 1) * c),
                            A2 = (a + 1) - (a - 1) * c - s };
    }

    public static Biquad LowPass(double f0, double q, double fs)
    {
        double w0 = W0(f0, fs), al = Alpha(w0, q), c = Math.Cos(w0);
        return new Biquad { B0 = (1 - c) / 2, B1 = 1 - c, B2 = (1 - c) / 2,
                            A0 = 1 + al, A1 = -2 * c, A2 = 1 - al };
    }

    public static Biquad HighPass(double f0, double q, double fs)
    {
        double w0 = W0(f0, fs), al = Alpha(w0, q), c = Math.Cos(w0);
        return new Biquad { B0 = (1 + c) / 2, B1 = -(1 + c), B2 = (1 + c) / 2,
                            A0 = 1 + al, A1 = -2 * c, A2 = 1 - al };
    }

    public static Biquad Notch(double f0, double q, double fs)
    {
        double w0 = W0(f0, fs), al = Alpha(w0, q), c = Math.Cos(w0);
        return new Biquad { B0 = 1, B1 = -2 * c, B2 = 1, A0 = 1 + al, A1 = -2 * c, A2 = 1 - al };
    }

    /// H(e^jw) = (B0 + B1 z^-1 + B2 z^-2) / (A0 + A1 z^-1 + A2 z^-2), z^-1 = e^-jw.
    public (double re, double im) Response(double f, double fs)
    {
        double w = 2 * Math.PI * f / fs, cw = Math.Cos(-w), sw = Math.Sin(-w);
        // z^-1 = (cw, sw); z^-2 = z^-1 squared
        double z1r = cw, z1i = sw, z2r = cw * cw - sw * sw, z2i = 2 * cw * sw;
        double nr = B0 + B1 * z1r + B2 * z2r, ni = B1 * z1i + B2 * z2i;
        double dr = A0 + A1 * z1r + A2 * z2r, di = A1 * z1i + A2 * z2i;
        double d2 = dr * dr + di * di;              // complex divide
        return ((nr * dr + ni * di) / d2, (ni * dr - nr * di) / d2);
    }
}
```

Composite curve for one channel (cascade = complex PRODUCT; dB magnitudes then add exactly):

```csharp
// gainsRaw: ushort[31] from para.eq_gain[ch, *]; freqs: the 31 center frequencies in Hz.
// H_total(f) = Π H_band(f)  →  dB(f) = 20*log10(|H_total(f)|).  NOT naive dB addition of curves.
double[] CompositeDb(ushort[] gainsRaw, double[] freqs, double[] plotFreqs, double fs = 48000)
{
    var result = new double[plotFreqs.Length];
    for (int p = 0; p < plotFreqs.Length; p++)
    {
        double re = 1, im = 0;
        for (int b = 0; b < 31; b++)
        {
            double db = gainsRaw[b] * 0.2 - 12.0;
            if (Math.Abs(db) < 0.05) continue;                     // unity → skip
            var h = Biquad.PeakingEQ(freqs[b], db, 4.32, fs).Response(plotFreqs[p], fs);
            (re, im) = (re * h.re - im * h.im, re * h.im + im * h.re);
        }
        result[p] = 20 * Math.Log10(Math.Sqrt(re * re + im * im) + 1e-12);
    }
    return result;
}
```

Log-spaced plot frequencies: `f[i] = fMin * Math.Pow(10, i * Math.Log10(fMax / fMin) / (n - 1))`
for `i` in `0..n-1` (N ≈ 300–600 points from 20 Hz to 20 kHz).

## Pitfalls

- Mixing up raw and dB: `para.eq_gain` stores RAW 0..120 (`ushort`); every dB use must go through
  `raw * 0.2 - 12`. Same trap for volumes (`raw * 0.5 - 40`).
- `para.parsePara` performs **no range validation** — a corrupt PC preset file can inject gains up
  to 255 (= +39 dB "raw", far beyond ±12 dB). Per repo rule (AGENTS.md §6.5): REJECT out-of-range
  values with a user-visible error — never clamp silently, never do math on them.
- Plotting above fs/2 (or above 20 kHz) produces aliased/meaningless biquad responses — clamp the
  plot grid to 20 Hz..20 kHz and never evaluate beyond `fs/2` for the assumed fs.
- Naive per-frequency dB addition is only valid because cascade magnitudes multiply; if a future
  feature mixes parallel paths (dry/wet), complex addition is mandatory there.
- Assuming the drawn curve equals the real device response: topology, Q and fs are unknown —
  always label curves "theoretical".
- Trying to send filter coefficients to the device: the protocol has NO coefficient commands;
  only raw gains/volumes/flags (see `docs/usb/COMMANDS.md`, and never modify `docs/usb/*.md`).
- Negative int → byte cast wraps silently (`(byte)(-1) == 255`); validate before casting.

## Official references

- RBJ Audio EQ Cookbook: https://webaudio.github.io/Audio-EQ-Cookbook/audio-eq-cookbook.html
- musicdsp archive (cookbook mirror/threads): https://musicdsp.org/
- NWaves: https://github.com/ar1st0crat/NWaves — NuGet: https://www.nuget.org/packages/NWaves
- NAudio: https://github.com/naudio/NAudio
- MathNet.Numerics: https://numerics.mathdotnet.com/ — MathNet.Filtering: https://github.com/mathnet/mathnet-filtering
- Octave bands / ISO preferred frequencies: https://en.wikipedia.org/wiki/Octave_band
- Equalization background: https://en.wikipedia.org/wiki/Equalization_(audio)
- Audio crossovers: https://en.wikipedia.org/wiki/Audio_crossover
- Clipping & headroom: https://en.wikipedia.org/wiki/Clipping_(audio) , https://en.wikipedia.org/wiki/Headroom_(audio)
- Decibel: https://en.wikipedia.org/wiki/Decibel
- FFT: https://en.wikipedia.org/wiki/Fast_Fourier_transform

## Verification checklist

- [ ] Conversions used: EQ `dB = raw*0.2 - 12`; volume `dB = raw*0.5 - 40`; defaults 60 / 80.
- [ ] Band math matches `glob_para.fre_str`: 31 entries, 20 Hz..20 kHz, ratio ≈ 2^(1/3), Q ≈ 4.32.
- [ ] Composite curve computed as complex PRODUCT of band responses, plotted as 20·log10|H|.
- [ ] Frequencies evaluated on a log-spaced grid limited to 20 Hz..20 kHz (and < fs/2).
- [ ] All inputs validated (gain 0..120, vol 0..80) before math or queueing; out-of-range REJECTED
      with a user-visible error, not silently clamped.
- [ ] No NuGet package installed without an approved concrete feature; DSP code has no
      WinForms/HID dependencies.
- [ ] No PC-side audio processing introduced; curves labeled theoretical (fs assumed 48 kHz).
- [ ] `docs/usb/*.md` untouched; no invented device commands.
