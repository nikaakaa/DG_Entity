using Unity.Entities;
using Unity.Mathematics;

public struct BehaviorRopeDefinition
{
    public RopeDefinitionId Id;
    public int RestLengthCells;
    public int MaxLengthCells;
    public int SolverBudget;
    public byte Breakable;
    public RopeVisualStyleId VisualStyleId;
    public GameplayTagId RequiredEndpointTag;
}

public static class BehaviorRopeDefinitionRegistry
{
    public static readonly RopeDefinitionId DefaultId = new RopeDefinitionId { Value = 440001 };
    public static readonly RopeDefinitionId LengthTwoId = new RopeDefinitionId { Value = 440002 };
    public static readonly RopeVisualStyleId DefaultVisualStyleId = new RopeVisualStyleId { Value = 441001 };
    private static readonly System.Collections.Generic.Dictionary<ulong, BehaviorRopeDefinition> CustomDefinitions =
        new System.Collections.Generic.Dictionary<ulong, BehaviorRopeDefinition>();

    public static BehaviorRopeDefinition DefaultDefinition => new BehaviorRopeDefinition
    {
        Id = DefaultId,
        RestLengthCells = 1,
        MaxLengthCells = 1,
        SolverBudget = 16,
        Breakable = 0,
        VisualStyleId = DefaultVisualStyleId,
        RequiredEndpointTag = RopeConstraintGameplayTags.Ropeable
    };

    public static BehaviorRopeDefinition LengthTwoDefinition => new BehaviorRopeDefinition
    {
        Id = LengthTwoId,
        RestLengthCells = 1,
        MaxLengthCells = 2,
        SolverBudget = 16,
        Breakable = 0,
        VisualStyleId = DefaultVisualStyleId,
        RequiredEndpointTag = RopeConstraintGameplayTags.Ropeable
    };

    public static void Register(BehaviorRopeDefinition definition)
    {
        if (!IsValid(definition))
        {
            throw new System.ArgumentException("Invalid RopeDefinition.");
        }

        CustomDefinitions[definition.Id.Value] = definition;
    }

    public static void ClearCustomDefinitions()
    {
        CustomDefinitions.Clear();
    }

    public static bool TryGet(RopeDefinitionId id, out BehaviorRopeDefinition definition)
    {
        if (id.Value == 0 || id.Value == DefaultId.Value)
        {
            definition = DefaultDefinition;
            return true;
        }

        if (id.Value == LengthTwoId.Value)
        {
            definition = LengthTwoDefinition;
            return true;
        }

        return CustomDefinitions.TryGetValue(id.Value, out definition);
    }

    public static BehaviorRopeDefinition Resolve(RopeDefinitionId id)
    {
        return TryGet(id, out var definition) ? definition : DefaultDefinition;
    }

    public static bool IsValid(BehaviorRopeDefinition definition)
    {
        return definition.RestLengthCells >= 0
            && definition.MaxLengthCells >= definition.RestLengthCells
            && definition.MaxLengthCells > 0
            && definition.SolverBudget > 0
            && definition.RequiredEndpointTag.Value != 0;
    }
}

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
    public int MaxLengthCells;
    public int SolverBudget;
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
