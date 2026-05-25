using Unity.Entities;
using Unity.Mathematics;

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
    public int Payload;
}

public struct BehaviorRequestDeclaration : IComponentData
{
    public BehaviorRequestTypeId RequestTypeId;
    public uint SourceId;
    public int Param0;
}

public static class BehaviorMovePushRequestTypes
{
    public const ulong Move = 1001;
    public const ulong Push = 1002;

    public static BehaviorRequestTypeId MoveRequest => new BehaviorRequestTypeId { Value = Move };
    public static BehaviorRequestTypeId PushRequest => new BehaviorRequestTypeId { Value = Push };

    public static bool IsMove(BehaviorRequestTypeId requestTypeId)
    {
        return requestTypeId.Value == Move;
    }

    public static bool IsPush(BehaviorRequestTypeId requestTypeId)
    {
        return requestTypeId.Value == Push;
    }

    public static bool IsMoveOrPush(BehaviorRequestTypeId requestTypeId)
    {
        return IsMove(requestTypeId) || IsPush(requestTypeId);
    }
}

public enum BehaviorMovePushSourceKind : byte
{
    None = 0,
    Move = 1,
    Push = 2
}

public struct BehaviorRequestReadyTick : IComponentData
{
    public uint ReadyTick;
}

public struct BehaviorRequestWaitingForReadyTick : IComponentData
{
    public uint LastCheckedTick;
}

public struct BehaviorPushRequestInput : IComponentData
{
    public int2 Direction;
    public BehaviorRequestId SourceRequestId;
    public Entity SourceEntity;
    public uint CausalityTick;
    public ulong CausalityId;
}

public struct BehaviorPushRequestDedupeKey : IComponentData
{
    public uint ReadyTick;
    public BehaviorRequestTypeId RequestTypeId;
    public Entity PushSubject;
    public int2 Direction;
    public BehaviorMovePushSourceKind SourceKind;
    public ulong StableSortKey;
    public uint CreationOrdinal;
}

public struct BehaviorPushCausalitySample : IBufferElementData
{
    public BehaviorRequestId SourceRequestId;
    public Entity SourceEntity;
    public BehaviorMovePushSourceKind SourceKind;
    public uint CreatedTick;
}

public static class BehaviorRequestStageFilter
{
    public static bool IsReadyForStage(EntityManager entityManager, Entity requestEntity)
    {
        return !entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(requestEntity);
    }
}
