using Unity.Entities;
using Unity.Mathematics;

public enum BehaviorRopeConstraintTerminalDetail : byte
{
    None = 0,
    EndpointUnavailable = 1,
    EndpointNotRopeable = 2,
    EndpointCannotTranslate = 3,
    IncompatibleActiveMovement = 4,
    ConflictingCorrection = 5,
    UnstableWithinBudget = 6,
    InvalidCorrection = 7
}

public struct BehaviorRopeConstraintGenerated : IComponentData
{
    public uint Tick;
}

public struct BehaviorRopeConstraintContributionInput
{
    public Entity SubjectBody;
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public int2 Direction;
    public int Strength;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorRopeConstraintEndpointSnapshot
{
    public Entity Endpoint;
    public Entity Body;
    public int2 Cell;
    public byte IsAvailable;
    public byte HasGridPosition;
    public byte IsRopeable;
    public byte CanTranslate;
}

public struct BehaviorRopeConstraintEdgeSnapshot
{
    public Entity Edge;
    public Entity A;
    public Entity B;
}

public struct BehaviorRopeConstraintCorrectionOutput
{
    public Entity SubjectBody;
    public BehaviorRequestId RequestId;
    public Entity RequestEntity;
    public int2 Direction;
    public uint Tick;
    public int Priority;
    public ulong StableSortKey;
}

public struct BehaviorRopeConstraintTerminalOutput
{
    public Entity RequestEntity;
    public Entity RelatedEntity;
    public int2 Direction;
    public BehaviorRopeConstraintTerminalDetail Detail;
}
