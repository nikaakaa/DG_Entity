using Unity.Entities;

public struct BehaviorWaitRequest : IComponentData
{
    public BehaviorRequestId RequestId;
    public uint ResultContinuationDelayTicks;
    public uint RequestCreatedTick;
}

public struct BehaviorWaitTick : IComponentData
{
    public uint ResumeTick;
}
