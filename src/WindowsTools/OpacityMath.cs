namespace WindowsTools;

/// <summary>Contas de opacidade, separadas da UI para poderem ser testadas.</summary>
internal static class OpacityMath
{
    /// <summary>
    /// Soma <paramref name="delta"/> pontos percentuais e arredonda para múltiplos do passo
    /// (|delta|), para não ficar em valores "quebrados". Resultado entre o mínimo e 100.
    /// </summary>
    public static int Step(int current, int delta)
    {
        if (delta == 0) return Clamp(current);
        int step = Math.Abs(delta);
        int target = (int)(Math.Round((current + delta) / (double)step, MidpointRounding.AwayFromZero) * step);
        return Clamp(target);
    }

    public static int Clamp(int percent) => Math.Clamp(percent, WindowManager.MinOpacity, 100);

    public static byte ToAlpha(int percent) => (byte)Math.Round(Clamp(percent) * 255 / 100.0);

    public static int FromAlpha(byte alpha) => (int)Math.Round(alpha * 100 / 255.0);
}
