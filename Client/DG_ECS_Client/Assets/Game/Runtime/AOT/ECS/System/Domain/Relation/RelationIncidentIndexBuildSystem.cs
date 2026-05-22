using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
public partial class RelationIncidentIndexBuildSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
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
    }

    private void ClearIncidentBuffers()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RelationIncidentEdge));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            EntityManager.GetBuffer<RelationIncidentEdge>(entities[i]).Clear();
        }

        entities.Dispose();
    }

    private void RebuildIncidentBuffers()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RelationEdge));
        var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edge))
            {
                continue;
            }

            var relation = EntityManager.GetComponentData<RelationEdge>(edge);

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
        var buffer = EntityManager.HasBuffer<RelationIncidentEdge>(endpoint)
            ? EntityManager.GetBuffer<RelationIncidentEdge>(endpoint)
            : EntityManager.AddBuffer<RelationIncidentEdge>(endpoint);

        buffer.Add(new RelationIncidentEdge
        {
            Edge = edge
        });
    }
}
