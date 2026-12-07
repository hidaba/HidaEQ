using System;

namespace EQControl;

/// <summary>
/// Piccole funzioni pure per la curva EQ: clamping del guadagno raw e
/// interpolazione lineare usata dal disegno a mano libera. Tenute separate
/// dal controllo per poter essere verificate senza UI né hardware.
/// </summary>
public static class EqCurveMath
{
    public const int MinRaw = 0;

    public const int MaxRaw = 120;

    /// <summary>Limita un guadagno raw al range valido 0–120 (60 = 0 dB).</summary>
    public static int ClampGain(int raw)
    {
        return Math.Max(MinRaw, Math.Min(MaxRaw, raw));
    }

    /// <summary>
    /// Valore interpolato linearmente tra <paramref name="fromValue"/> e
    /// <paramref name="toValue"/> al passo <paramref name="step"/> di
    /// <paramref name="span"/> (0 = partenza, span = arrivo). Il risultato è
    /// sempre dentro il range valido.
    /// </summary>
    public static int Interpolate(int fromValue, int toValue, int step, int span)
    {
        if (span <= 0)
        {
            return ClampGain(toValue);
        }
        int clampedStep = Math.Max(0, Math.Min(span, step));
        int value = fromValue + (int)Math.Round((toValue - fromValue) * (double)clampedStep / span);
        return ClampGain(value);
    }

    /// <summary>Raw che rappresenta 0 dB (detent centrale dei fader).</summary>
    public const int UnityRaw = 60;

    /// <summary>Percentuale minima dello slider Amount (curva invertita).</summary>
    public const int AmountMinPercent = -100;

    /// <summary>Percentuale massima dello slider Amount.</summary>
    public const int AmountMaxPercent = 200;

    /// <summary>Percentuale predefinita (nessuno scaling).</summary>
    public const int AmountDefaultPercent = 100;

    /// <summary>
    /// Valore effettivo inviato al DSP per una data curva base e una data
    /// percentuale Amount. Lo scaling avviene in dB (cioe' sul delta da 0 dB):
    /// 0 % produce una curva piatta, -100 % la curva invertita, 100 % la curva
    /// invariata. Il risultato e' sempre nel range valido 0-120.
    /// </summary>
    public static int ScaleAmount(int baseRaw, int amountPercent)
    {
        int clampedBase = ClampGain(baseRaw);
        double scaled = UnityRaw + (clampedBase - UnityRaw) * (amountPercent / 100.0);
        return ClampGain((int)Math.Round(scaled, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Trasformazione inversa di <see cref="ScaleAmount"/>: la curva base che,
    /// con la data percentuale, produce <paramref name="effectiveRaw"/>.
    /// Con Amount a 0 % (curva forzata piatta) la trasformazione non e'
    /// invertibile: restituisce il valore effettivo mostrato.
    /// </summary>
    public static int InverseScale(int effectiveRaw, int amountPercent)
    {
        if (amountPercent == 0)
        {
            return ClampGain(effectiveRaw);
        }
        double baseValue = UnityRaw + (ClampGain(effectiveRaw) - UnityRaw) * (100.0 / amountPercent);
        return ClampGain((int)Math.Round(baseValue, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Interpolazione di Catmull-Rom su quattro punti di controllo (Fase 2,
    /// feature 4): passa per p1 e p2 con tangenti centrali, usata per tracciare
    /// la curva continua tra le bande. t in [0,1].
    /// </summary>
    public static double CatmullRom(double p0, double p1, double p2, double p3, double t)
    {
        return 0.5 * ((2.0 * p1)
            + (-p0 + p2) * t
            + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t * t
            + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t * t * t);
    }

    /// <summary>
    /// Valore y della curva continua in una data coordinata x, campionando la
    /// spline di Catmull-Rom sui punti (xs[i], ys[i]). Oltre i bordi estremi la
    /// curva resta piatta sul primo/ultimo valore. Tenuta pura per test senza UI.
    /// </summary>
    public static double InterpolateCurve(double[] xs, double[] ys, double x)
    {
        if (xs == null || ys == null || xs.Length < 2 || ys.Length != xs.Length)
        {
            return (ys != null && ys.Length > 0) ? ys[0] : 0.0;
        }
        int last = xs.Length - 1;
        if (x <= xs[0])
        {
            return ys[0];
        }
        if (x >= xs[last])
        {
            return ys[last];
        }
        int k = 0;
        while (k < last - 1 && x >= xs[k + 1])
        {
            k++;
        }
        double span = xs[k + 1] - xs[k];
        double t = (span <= 0.0) ? 0.0 : (x - xs[k]) / span;
        double p0 = ys[Math.Max(0, k - 1)];
        double p1 = ys[k];
        double p2 = ys[k + 1];
        double p3 = ys[Math.Min(last, k + 2)];
        return CatmullRom(p0, p1, p2, p3, t);
    }

    /// <summary>
    /// Peso a campana (coseno) usato dallo spostamento accoppiato:
    /// 1 al centro, calante fino a ~0 a <paramref name="radius"/> bande di
    /// distanza, 0 oltre. Formula della specifica (Fase 2, feature 3).
    /// </summary>
    public static double BellWeight(int distance, int radius)
    {
        int d = Math.Abs(distance);
        if (radius <= 0)
        {
            return (d == 0) ? 1.0 : 0.0;
        }
        if (d > radius)
        {
            return 0.0;
        }
        return (1.0 + Math.Cos(Math.PI * d / (radius + 1.0))) / 2.0;
    }
}
