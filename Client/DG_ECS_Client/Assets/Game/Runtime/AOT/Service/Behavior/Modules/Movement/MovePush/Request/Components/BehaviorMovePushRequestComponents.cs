using Unity.Entities;
using Unity.Mathematics;

public enum GridDirection
{
    Up,
    Down,
    Left,
    Right,
    UpLeft,
    UpRight,
    DownLeft,
    DownRight
}

public struct MoveDirection : IComponentData
{
    public GridDirection Value;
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

public static class BehaviorMovePushStaticIds
{
    public static BehaviorModuleId Module => new BehaviorModuleId { Value = 100 };
    public static BehaviorInputSlotId GridDisplacementInput => new BehaviorInputSlotId { Value = 1 };
    public static BehaviorResolverContractId TargetScopedRigidBodyResolver => new BehaviorResolverContractId { Value = 1 };
    public static BehaviorTraceStageId TraceStage => new BehaviorTraceStageId { Value = 100 };
    public static BehaviorTraceKindId DeclaredTraceKind => new BehaviorTraceKindId { Value = 1001 };
    public static BehaviorTraceKindId PushRequestCreatedTraceKind => new BehaviorTraceKindId { Value = 1002 };
}

public static class BehaviorMovePushResultReasons
{
    public static BehaviorResultReasonId PushRequestCreated => new BehaviorResultReasonId { Value = 9 };
}

public enum BehaviorMovePushSourceKind : byte
{
    None = 0,
    Move = 1,
    Push = 2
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
