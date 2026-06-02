using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorForcedAdjacencyConstraintTerminalDetail : byte
{
    None = 0,
    EndpointUnavailable = 1,
    EndpointCannotTranslate = 2,
    ConflictingCorrection = 3,
    UnstableWithinBudget = 4,
    InvalidCorrection = 5
}

public struct BehaviorForcedAdjacencyConstraintGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorForcedAdjacencyConstraintContributionInput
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

public struct BehaviorForcedAdjacencyConstraintEndpointSnapshot
{
    public Entity Endpoint;
    public Entity Body;
    public int2 Cell;
    public byte IsAvailable;
    public byte HasGridPosition;
    public byte CanTranslate;
}

public struct BehaviorForcedAdjacencyConstraintBodyMemberSnapshot
{
    public Entity Body;
    public Entity Member;
}

public struct BehaviorForcedAdjacencyConstraintEdgeSnapshot
{
    public Entity Edge;
    public Entity EndpointA;
    public Entity EndpointB;
}

public struct BehaviorForcedAdjacencyConstraintCorrectionOutput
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

public struct BehaviorForcedAdjacencyConstraintTerminalOutput
{
    public Entity RequestEntity;
    public Entity RelatedEntity;
    public int2 Direction;
    public BehaviorForcedAdjacencyConstraintTerminalDetail Detail;
}
