using Unity.Entities;
using Unity.Mathematics;

public struct BehaviorPresentationNodeView : IComponentData
{
    public Entity Source;
    public Entity Body;
    public Entity TreeRoot;
    public int2 GridPosition;
    public ulong StableId;
    public uint Tick;
}

public struct BehaviorPresentationRelationView : IComponentData
{
    public Entity SourceEdge;
    public Entity A;
    public Entity B;
    public uint Tick;
}

public struct BehaviorPresentationRopeRelationView : IComponentData
{
    public Entity SourceEdge;
    public Entity A;
    public Entity B;
    public RopeDefinitionId DefinitionId;
    public int RestLengthCells;
    public int MaxLengthCells;
    public int CurrentLengthCells;
    public RopeVisualStyleId VisualStyleId;
    public uint Tick;
}

public struct BehaviorPresentationBodyView<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity SourceBody;
    public int MemberCount;
    public uint Tick;
}
