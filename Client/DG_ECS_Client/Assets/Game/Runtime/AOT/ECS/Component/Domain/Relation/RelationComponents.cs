using Unity.Entities;

public struct RelationEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct RelationIncidentEdge : IBufferElementData
{
    public Entity Edge;
}

public struct RelationGroup : IComponentData
{
}

public struct RigidRelationGroupTag : IComponentData
{
}

public struct RelationGroupMember : IBufferElementData
{
    public Entity Member;
}

public struct RigidRelationGroupDirtyTag : IComponentData
{
}

public struct StructureRelationTag : IComponentData
{
}

public struct HardRelationTag : IComponentData
{
}

public struct RopeRelationTag : IComponentData
{
}

public struct CircuitRelationTag : IComponentData
{
}

public struct ContactRelationTag : IComponentData
{
}

public struct DeleteBoundaryRelationTag : IComponentData
{
}
