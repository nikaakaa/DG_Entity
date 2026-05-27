using Unity.Entities;
using Unity.Mathematics;

public enum PresentationBodyMotionKind : byte
{
    Translate = 1,
    Rebound = 2
}

public struct PresentationBodyMotionCue : IComponentData
{
    public Entity SourceBody;
    public Entity SourceRequest;
    public BehaviorRequestId SourceRequestId;
    public BehaviorConsequencePlanId PlanId;
    public PresentationBodyMotionKind MotionKind;
    public int2 Direction;
    public int2 FromOrigin;
    public int2 ToOrigin;
    public uint StartTick;
    public uint EndTick;
}

public struct PresentationBodyMotionMember : IBufferElementData
{
    public Entity SourceEntity;
    public Entity PresentationEntity;
    public int2 FromCell;
    public int2 ToCell;
}

public struct PresentationBodyMotionCueConsumed : IComponentData
{
    public Entity AnimationRoot;
    public uint Tick;
}

public struct PresentationBodyAnimationTimingConfig : IComponentData
{
    public float SecondsPerTick;
    public uint TranslateDurationTicks;
    public uint ReboundDurationTicks;
    public float ReboundDistanceCells;
}

public struct PresentationBodyAnimationRoot : IComponentData
{
    public Entity Cue;
    public Entity SourceBody;
    public Entity SourceRequest;
    public BehaviorRequestId SourceRequestId;
    public BehaviorConsequencePlanId PlanId;
    public PresentationBodyMotionKind MotionKind;
    public int2 Direction;
    public float3 FromOrigin;
    public float3 ToOrigin;
    public float DurationSeconds;
    public float ElapsedSeconds;
    public uint StartTick;
    public uint EndTick;
    public RuntimeEasingKind EasingKind;
    public RuntimeEasingMode EasingMode;
}

public struct PresentationBodyAnimationMember : IBufferElementData
{
    public Entity SourceEntity;
    public Entity PresentationEntity;
    public int2 FromCell;
    public int2 ToCell;
    public float3 LocalOffset;
    public float3 OriginalPosition;
    public float3 FinalPosition;
}

public struct PresentationBodyAnimationOwnership : IComponentData
{
    public Entity Root;
    public float3 LocalOffset;
    public float3 OriginalPosition;
    public float3 FinalPosition;
    public Entity PreviousParent;
    public byte HadParent;
}

public struct PresentationBodyAnimationCompleted : IComponentData
{
    public uint Tick;
}
