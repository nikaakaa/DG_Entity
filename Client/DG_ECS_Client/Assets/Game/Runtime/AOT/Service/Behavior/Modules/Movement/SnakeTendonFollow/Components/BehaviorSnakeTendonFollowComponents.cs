using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorSnakeTendonFollowTerminalDetail : byte
{
    None = 0,
    EndpointUnavailable = 1,
    EndpointCannotTranslate = 2,
    ConflictingCorrection = 3,
    UnstableWithinBudget = 4,
    InvalidCorrection = 5
}

public struct BehaviorSnakeTendonFollowGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorSnakeTendonFollowContributionInput
{
    public Entity SubjectBody;
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public BehaviorMovementContributionLinkMode LinkMode;
    public int2 Direction;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorSnakeTendonFollowEndpointSnapshot
{
    public Entity Endpoint;
    public Entity Body;
    public int2 Cell;
    public byte IsAvailable;
    public byte HasGridPosition;
    public byte CanTranslate;
}

public struct BehaviorSnakeTendonFollowBodyMemberSnapshot
{
    public Entity Body;
    public Entity Member;
}

public struct BehaviorSnakeTendonFollowEdgeSnapshot
{
    public Entity Edge;
    public Entity EndpointA;
    public Entity EndpointB;
}

public struct BehaviorSnakeTendonFollowCorrectionOutput
{
    public Entity SubjectBody;
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public BehaviorMovementContributionLinkMode LinkMode;
    public int2 Direction;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorSnakeTendonFollowTerminalOutput
{
    public Entity RequestEntity;
    public Entity RelatedEntity;
    public int2 Direction;
    public BehaviorSnakeTendonFollowTerminalDetail Detail;
}
