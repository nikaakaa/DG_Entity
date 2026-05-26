using Unity.Entities;

public struct BehaviorRequestId
{
    public BehaviorRuntimeId RuntimeId;
    public uint LocalSequence;

    public ulong Value => (RuntimeId.Value << 32) | LocalSequence;
}

public struct BehaviorRequestTypeId
{
    public ulong Value;
}

public struct BehaviorRequest : IComponentData
{
    public BehaviorRequestId RequestId;
    public Entity Runtime;
    public Entity Owner;
    public Entity Anchor;
    public Entity Actor;
    public Entity Target;
    public BehaviorRequestTypeId RequestTypeId;
    public uint CreatedTick;
    public int Priority;
}

public struct BehaviorRequestDeclaration : IComponentData
{
    public BehaviorRequestTypeId RequestTypeId;
    public uint SourceId;
}

public struct BehaviorRequestReadyTick : IComponentData
{
    public uint ReadyTick;
}

public struct BehaviorRequestWaitingForReadyTick : IComponentData
{
    public uint LastCheckedTick;
}

public static class BehaviorRequestStageFilter
{
    public static bool IsReadyForStage(EntityManager entityManager, Entity requestEntity)
    {
        return !entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(requestEntity);
    }
}
