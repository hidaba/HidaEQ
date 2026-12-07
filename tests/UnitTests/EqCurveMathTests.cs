using EQControl;
using Xunit;

namespace HidaEQ.UnitTests;

/// <summary>
/// Interpolazione lineare e clamping usati dal disegno a mano libera.
/// Nessun hardware, nessun protocollo, nessuna UI.
/// </summary>
public class EqCurveMathTests
{
    [Theory]
    [InlineData(-10, 0)]
    [InlineData(0, 0)]
    [InlineData(60, 60)]
    [InlineData(120, 120)]
    [InlineData(200, 120)]
    public void ClampGain_KeepsRawWithinRange(int input, int expected)
    {
        Assert.Equal(expected, EqCurveMath.ClampGain(input));
    }

    [Fact]
    public void Interpolate_EndpointsMatch()
    {
        Assert.Equal(40, EqCurveMath.Interpolate(40, 100, 0, 6));
        Assert.Equal(100, EqCurveMath.Interpolate(40, 100, 6, 6));
    }

    [Fact]
    public void Interpolate_FillsSkippedBandsLinearly()
    {
        int[] values = new int[7];
        for (int step = 0; step <= 6; step++)
        {
            values[step] = EqCurveMath.Interpolate(40, 100, step, 6);
        }

        Assert.Equal(new[] { 40, 50, 60, 70, 80, 90, 100 }, values);
    }

    [Theory]
    [InlineData(0, 120, 3, 3, 120)]
    [InlineData(120, 0, 2, 3, 40)]
    [InlineData(120, 140, 1, 1, 120)]
    [InlineData(-20, -40, 1, 1, 0)]
    public void Interpolate_ClampsOutOfRangeTargets(int from, int to, int step, int span, int expected)
    {
        Assert.Equal(expected, EqCurveMath.Interpolate(from, to, step, span));
    }

    [Fact]
    public void Interpolate_ZeroSpanReturnsClampedTarget()
    {
        Assert.Equal(120, EqCurveMath.Interpolate(10, 200, 1, 0));
    }

    [Theory]
    [InlineData(60, 100, 60)]
    [InlineData(90, 100, 90)]
    [InlineData(90, 0, 60)]
    [InlineData(90, 50, 75)]
    [InlineData(90, -100, 30)]
    [InlineData(30, -100, 90)]
    [InlineData(120, 200, 120)]
    [InlineData(0, 200, 0)]
    public void ScaleAmount_ScalesDbOffsetAndClamps(int baseRaw, int amount, int expected)
    {
        Assert.Equal(expected, EqCurveMath.ScaleAmount(baseRaw, amount));
    }

    [Theory]
    [InlineData(75, 50, 90)]
    [InlineData(30, -100, 90)]
    [InlineData(60, 0, 60)]
    [InlineData(120, 200, 90)]
    public void InverseScale_UndoesScaleAmount(int effective, int amount, int expectedBase)
    {
        Assert.Equal(expectedBase, EqCurveMath.InverseScale(effective, amount));
    }

    [Theory]
    [InlineData(0, 3, 1.0)]
    [InlineData(4, 3, 0.0)]
    [InlineData(-2, 3, 0.5)]
    public void BellWeight_FollowsCosineBell(int distance, int radius, double expected)
    {
        Assert.Equal(expected, EqCurveMath.BellWeight(distance, radius), 3);
    }

    [Fact]
    public void BellWeight_IsSymmetricAndMonotonicInsideRadius()
    {
        Assert.Equal(EqCurveMath.BellWeight(2, 5), EqCurveMath.BellWeight(-2, 5), 6);
        Assert.True(EqCurveMath.BellWeight(1, 5) < EqCurveMath.BellWeight(0, 5));
        Assert.True(EqCurveMath.BellWeight(3, 5) < EqCurveMath.BellWeight(1, 5));
        Assert.Equal(0.0, EqCurveMath.BellWeight(6, 5));
    }

    [Fact]
    public void CatmullRom_PassesThroughInteriorPoints()
    {
        // t=0 -> p1, t=1 -> p2 (la spline passa per i punti di controllo).
        Assert.Equal(10.0, EqCurveMath.CatmullRom(0, 10, 20, 30, 0.0), 6);
        Assert.Equal(20.0, EqCurveMath.CatmullRom(0, 10, 20, 30, 1.0), 6);
    }

    [Fact]
    public void CatmullRom_IsSmoothBetweenEqualPoints()
    {
        // Se tutti i punti sono uguali la curva resta piatta.
        Assert.Equal(50.0, EqCurveMath.CatmullRom(50, 50, 50, 50, 0.5), 6);
    }

    [Fact]
    public void InterpolateCurve_ReturnsSampleValuesAtNodes()
    {
        double[] xs = { 0, 10, 20, 30 };
        double[] ys = { 100, 60, 60, 20 };
        Assert.Equal(100.0, EqCurveMath.InterpolateCurve(xs, ys, 0), 6);
        Assert.Equal(60.0, EqCurveMath.InterpolateCurve(xs, ys, 10), 6);
        Assert.Equal(20.0, EqCurveMath.InterpolateCurve(xs, ys, 30), 6);
    }

    [Fact]
    public void InterpolateCurve_IsFlatOutsideTheBandRange()
    {
        double[] xs = { 10, 20, 30 };
        double[] ys = { 60, 80, 60 };
        Assert.Equal(60.0, EqCurveMath.InterpolateCurve(xs, ys, -100), 6);
        Assert.Equal(60.0, EqCurveMath.InterpolateCurve(xs, ys, 500), 6);
    }

    [Fact]
    public void InterpolateCurve_FlatInputStaysFlat()
    {
        double[] xs = { 0, 40, 80, 120 };
        double[] ys = { 60, 60, 60, 60 };
        for (double x = 0; x <= 120; x += 4)
        {
            Assert.Equal(60.0, EqCurveMath.InterpolateCurve(xs, ys, x), 6);
        }
    }

    [Fact]
    public void InterpolateCurve_ProducesFiniteValuesAcrossTheRange()
    {
        double[] xs = { 0, 40, 80, 120 };
        double[] ys = { 40, 90, 40, 40 };
        for (double x = 0; x <= 120; x += 4)
        {
            double y = EqCurveMath.InterpolateCurve(xs, ys, x);
            Assert.False(double.IsNaN(y));
            Assert.False(double.IsInfinity(y));
        }
    }
}
