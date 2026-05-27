using System.Runtime.CompilerServices;
using Unity.Mathematics;

public enum RuntimeEasingKind : byte
{
    Linear,
    Quad,
    Cubic,
    Quart,
    Quint,
    Sine,
    Expo,
    Circ,
    Back
}

public enum RuntimeEasingMode : byte
{
    In,
    Out,
    InOut
}

public static class RuntimeEasing
{
    private const float Half = 0.5f;
    private const float BackOvershoot = 1.70158f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp01(float value)
    {
        return math.clamp(value, 0f, 1f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Evaluate(RuntimeEasingKind kind, RuntimeEasingMode mode, float t)
    {
        var value = Clamp01(t);

        if (kind == RuntimeEasingKind.Linear)
        {
            return value;
        }

        return mode switch
        {
            RuntimeEasingMode.Out => EaseOut(kind, value),
            RuntimeEasingMode.InOut => EaseInOut(kind, value),
            _ => EaseIn(kind, value)
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Linear(float t)
    {
        return Clamp01(t);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float EaseIn(RuntimeEasingKind kind, float t)
    {
        var value = Clamp01(t);

        return kind switch
        {
            RuntimeEasingKind.Quad => value * value,
            RuntimeEasingKind.Cubic => value * value * value,
            RuntimeEasingKind.Quart => Pow4(value),
            RuntimeEasingKind.Quint => Pow5(value),
            RuntimeEasingKind.Sine => 1f - math.cos(value * math.PI * Half),
            RuntimeEasingKind.Expo => value <= 0f ? 0f : math.pow(2f, 10f * value - 10f),
            RuntimeEasingKind.Circ => 1f - math.sqrt(1f - value * value),
            RuntimeEasingKind.Back => value * value * ((BackOvershoot + 1f) * value - BackOvershoot),
            _ => value
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float EaseOut(RuntimeEasingKind kind, float t)
    {
        var value = Clamp01(t);

        return kind switch
        {
            RuntimeEasingKind.Quad => 1f - (1f - value) * (1f - value),
            RuntimeEasingKind.Cubic => 1f - Pow3(1f - value),
            RuntimeEasingKind.Quart => 1f - Pow4(1f - value),
            RuntimeEasingKind.Quint => 1f - Pow5(1f - value),
            RuntimeEasingKind.Sine => math.sin(value * math.PI * Half),
            RuntimeEasingKind.Expo => value >= 1f ? 1f : 1f - math.pow(2f, -10f * value),
            RuntimeEasingKind.Circ => math.sqrt(1f - (value - 1f) * (value - 1f)),
            RuntimeEasingKind.Back => 1f + (BackOvershoot + 1f) * Pow3(value - 1f) + BackOvershoot * Pow2(value - 1f),
            _ => value
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float EaseInOut(RuntimeEasingKind kind, float t)
    {
        var value = Clamp01(t);

        if (kind == RuntimeEasingKind.Linear)
        {
            return value;
        }

        if (value < Half)
        {
            return EaseIn(kind, value * 2f) * Half;
        }

        return Half + EaseOut(kind, value * 2f - 1f) * Half;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Pow2(float value)
    {
        return value * value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Pow3(float value)
    {
        return value * value * value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Pow4(float value)
    {
        var square = value * value;
        return square * square;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Pow5(float value)
    {
        var square = value * value;
        return square * square * value;
    }
}
