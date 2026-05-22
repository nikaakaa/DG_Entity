using Unity.Entities;
using Unity.Mathematics;

public struct PresentationPrefabCatalog : IComponentData
{
    public Entity NodePrefab;
    public Entity RelationPrefab;
}

public struct PresentationSource : IComponentData
{
    public Entity Source;
}

public struct PresentationNodeState : IComponentData
{
    public Entity Source;
    public int2 GridPosition;
    public ulong StableId;
    public uint Tick;
}

public struct PresentationRelationState : IComponentData
{
    public Entity SourceEdge;
    public Entity A;
    public Entity B;
    public uint Tick;
}

public struct PresentationCueTag : IComponentData
{
}

public struct PresentationDisplacementCue : IComponentData
{
    public Entity Subject;
    public bool Succeeded;
    public SubjectDisplacementFailureKind FailureKind;
}

public struct PresentationDestroyingCue : IComponentData
{
    public Entity Source;
    public uint Tick;
}

public struct PresentationDestroyedCue : IComponentData
{
    public Entity Source;
    public uint Tick;
}
