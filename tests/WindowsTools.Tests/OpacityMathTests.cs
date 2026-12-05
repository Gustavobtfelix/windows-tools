namespace WindowsTools.Tests;

public class OpacityMathTests
{
    [Theory]
    [InlineData(100, -10, 90)]
    [InlineData(90, 10, 100)]
    [InlineData(100, 10, 100)]   // não passa de 100
    [InlineData(10, -10, 10)]    // não passa do mínimo
    [InlineData(73, -10, 60)]    // 63 arredonda para múltiplo de 10
    [InlineData(100, -5, 95)]
    [InlineData(97, -5, 90)]     // 92 arredonda para 90
    public void Step_SomaEArredondaParaOPasso(int current, int delta, int expected) =>
        Assert.Equal(expected, OpacityMath.Step(current, delta));

    [Theory]
    [InlineData(100, 255)]
    [InlineData(50, 128)]
    [InlineData(0, 26)]          // abaixo do mínimo (10%) vira 10%
    public void ToAlpha_ConverteComLimite(int percent, byte alpha) =>
        Assert.Equal(alpha, OpacityMath.ToAlpha(percent));

    [Theory]
    [InlineData(10)]
    [InlineData(55)]
    [InlineData(100)]
    public void FromAlpha_DesfazToAlpha(int percent) =>
        Assert.Equal(percent, OpacityMath.FromAlpha(OpacityMath.ToAlpha(percent)));
}
