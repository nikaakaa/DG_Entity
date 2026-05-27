using Unity.Entities;
using UnityEngine;

public sealed class PresentationBodyAnimationTimingAuthoring : MonoBehaviour
{
    public float SecondsPerTick = 0.02f;
    public uint TranslateDurationTicks = 6;
    public uint ReboundDurationTicks = 5;
    public float ReboundDistanceCells = 0.25f;
}

public sealed class PresentationBodyAnimationTimingBaker : Baker<PresentationBodyAnimationTimingAuthoring>
{
    public override void Bake(PresentationBodyAnimationTimingAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new PresentationBodyAnimationTimingConfig
        {
            SecondsPerTick = authoring.SecondsPerTick,
            TranslateDurationTicks = authoring.TranslateDurationTicks,
            ReboundDurationTicks = authoring.ReboundDurationTicks,
            ReboundDistanceCells = authoring.ReboundDistanceCells
        });
    }
}
