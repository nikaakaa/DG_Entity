using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
public partial class GraphIncidentIndexBuildSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
        RequireForUpdate<GraphIncidentIndexDirtyTag>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        ClearIncidentBuffers();
        RebuildIncidentBuffers();
        GraphIncidentIndexDirty.Clear(EntityManager);
    }

    private void ClearIncidentBuffers()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphIncidentEdge));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            EntityManager.GetBuffer<GraphIncidentEdge>(entities[i]).Clear();
        }

        entities.Dispose();
    }

    private void RebuildIncidentBuffers()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphEdge));
        var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edge))
            {
                continue;
            }

            var relation = EntityManager.GetComponentData<GraphEdge>(edge);

            if (!IsAvailableEndpoint(relation.A) || !IsAvailableEndpoint(relation.B))
            {
                continue;
            }

            AddIncidentEdge(relation.A, edge);
            AddIncidentEdge(relation.B, edge);
        }

        edges.Dispose();
    }

    private bool IsAvailableEndpoint(Entity endpoint)
    {
        return EntityLifecycle.CanUse(EntityManager, endpoint);
    }

    private void AddIncidentEdge(Entity endpoint, Entity edge)
    {
        var buffer = EntityManager.HasBuffer<GraphIncidentEdge>(endpoint)
            ? EntityManager.GetBuffer<GraphIncidentEdge>(endpoint)
            : EntityManager.AddBuffer<GraphIncidentEdge>(endpoint);

        buffer.Add(new GraphIncidentEdge
        {
            Edge = edge
        });
    }
}
