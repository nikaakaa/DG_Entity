using Unity.Entities;

public enum BehaviorStepAdvanceMode : byte
{
    SameTick = 0,
    NextTick = 1,
    WaitTicks = 2,
    WaitRequest = 3,
    Finish = 4,
    Fail = 5,
    BranchOnLastResult = 6,
    Jump = 7
}

public enum BehaviorBranchFallbackMode : byte
{
    Fail = 0,
    JumpToTarget = 1
}

public enum BehaviorResultReasonMatchMode : byte
{
    Exact = 0,
    Any = 1
}

public struct BehaviorDefinitionRef : IComponentData
{
    public Entity Definition;
}

public struct BehaviorDefinitionId : IComponentData
{
    public ulong Value;
}

public struct BehaviorRequestSequence : IComponentData
{
    public uint Next;
}

public struct BehaviorStackFrame : IBufferElementData
{
    public Entity Program;
    public int StepIndex;
    public int ReturnStepIndex;
    public uint LocalBase;
}

public struct BehaviorDefinition : IComponentData
{
    public int RuntimeMaxStepsPerTick;
}

public struct BehaviorStep : IBufferElementData
{
    public BehaviorStepAdvanceMode AdvanceMode;
    public uint ResultContinuationDelayTicks;
    public uint WaitTicks;
    public BehaviorRequestTypeId RequestTypeId;
    public int Priority;
    public int TargetStepIndex;
    public BehaviorBranchFallbackMode BranchFallbackMode;
}

public struct BehaviorResultTransition : IBufferElementData
{
    public int FromStepIndex;
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonMatchMode ReasonMatchMode;
    public BehaviorResultReasonId ReasonId;
    public int NextStepIndex;
}

public struct BehaviorLastResult : IComponentData
{
    public BehaviorRequestId RequestId;
    public BehaviorResultClassId ClassId;
    public BehaviorResultReasonId ReasonId;
    public uint Tick;
}

public struct BehaviorProgramRuntimeSettings : IComponentData
{
    public int WorldMaxBehaviorStepsPerTick;
    public int DefaultRuntimeMaxStepsPerTick;
}
