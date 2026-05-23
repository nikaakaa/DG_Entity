using Unity.Entities;

public struct GraphEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct GraphIncidentEdge : IBufferElementData
{
    public Entity Edge;
}

public struct StructureEdgeTag : IComponentData
{
}

public struct HardEdgeTag : IComponentData
{
}

public struct HealthEdgeTag : IComponentData
{
}

public struct RopeEdgeTag : IComponentData
{
}

public struct CircuitEdgeTag : IComponentData
{
}

public struct ContactEdgeTag : IComponentData
{
}

public struct DeleteBoundaryEdgeTag : IComponentData
{
}
