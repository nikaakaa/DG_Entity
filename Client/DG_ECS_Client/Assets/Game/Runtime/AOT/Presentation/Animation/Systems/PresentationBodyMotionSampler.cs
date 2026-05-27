using Unity.Mathematics;

public struct PresentationBodyMotionPose
{
    public float3 Position;
    public quaternion Rotation;
}

public static class PresentationBodyMotionSampler
{
    public static float CalculateDurationSeconds(uint startTick, uint endTick, float secondsPerTick)
    {
        var tickWindow = math.max(1u, endTick > startTick ? endTick - startTick : 1u);
        return tickWindow * math.max(0.0001f, secondsPerTick);
    }

    public static float CalculateReboundDurationSeconds(PresentationBodyAnimationTimingConfig config)
    {
        return math.max(1u, config.ReboundDurationTicks) * math.max(0.0001f, config.SecondsPerTick);
    }

    public static PresentationBodyMotionPose Sample(
        PresentationBodyMotionKind motionKind,
        float3 fromOrigin,
        float3 toOrigin,
        float2 direction,
        float progress,
        RuntimeEasingKind easingKind,
        RuntimeEasingMode easingMode,
        float reboundDistanceCells)
    {
        var easedProgress = RuntimeEasing.Evaluate(easingKind, easingMode, progress);

        return new PresentationBodyMotionPose
        {
            Position = motionKind == PresentationBodyMotionKind.Rebound
                ? fromOrigin + SampleRebound(direction, easedProgress, reboundDistanceCells)
                : math.lerp(fromOrigin, toOrigin, easedProgress),
            Rotation = quaternion.identity
        };
    }

    private static float3 SampleRebound(float2 direction, float easedProgress, float reboundDistanceCells)
    {
        var normalized = math.lengthsq(direction) > 0f
            ? math.normalize(direction)
            : float2.zero;
        var distance = math.max(0f, reboundDistanceCells) * math.sin(RuntimeEasing.Clamp01(easedProgress) * math.PI);
        return new float3(normalized.x * distance, 0f, normalized.y * distance);
    }
}
