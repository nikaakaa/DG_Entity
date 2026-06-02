using Unity.Entities;

public struct GraphEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct RopeDefinitionId
{
    public ulong Value;
}

public struct RopeVisualStyleId
{
    public ulong Value;
}

public struct RopeEdgeDefinitionRef : IComponentData
{
    public RopeDefinitionId DefinitionId;
}

public struct GraphIncidentEdge : IBufferElementData
{
    public Entity Edge;
}

public struct GraphIncidentIndexDirtyTag : IComponentData
{
}

public static class GraphIncidentIndexDirty
{
    public static void Mark(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GraphIncidentIndexDirtyTag));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GraphIncidentIndexDirtyTag());
    }

    public static void Clear(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GraphIncidentIndexDirtyTag));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }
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

public struct ForcedAdjacencyConstraintEdgeTag : IComponentData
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
