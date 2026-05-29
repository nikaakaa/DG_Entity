using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceCommandSystem))]
[UpdateAfter(typeof(HealthBodySourceCommandSystem))]
public partial class GraphLifecycleSystem : SystemBase
{
    private static readonly FixedString64Bytes GraphEdgeDestroyReason = new FixedString64Bytes("GraphEdge");

    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        ProcessCreateRequests();
        ProcessRetagRequests();
        ProcessDestroyRequests();
    }

    private void ProcessCreateRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphCreateRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<GraphCreateRequest>(requestEntity);

            if (IsValidCreateRequest(request))
            {
                var edge = CreateGraphEdge(request);
                CopyEdgeTags(requestEntity, edge);
                GraphIncidentIndexDirty.Mark(EntityManager);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessRetagRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphRetagRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<GraphRetagRequest>(requestEntity);

            if (IsValidRetagRequest(request.Edge))
            {
                RetagGraphEdge(requestEntity, request.Edge);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessDestroyRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GraphDestroyRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<GraphDestroyRequest>(requestEntity);

            if (IsValidDestroyRequest(request.Edge))
            {
                if (CreateDestroyRequest(request.Edge))
                {
                    GraphIncidentIndexDirty.Mark(EntityManager);
                }
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private bool IsValidCreateRequest(GraphCreateRequest request)
    {
        return request.A != request.B
            && EntityLifecycle.CanUse(EntityManager, request.A)
            && EntityLifecycle.CanUse(EntityManager, request.B);
    }

    private bool IsValidDestroyRequest(Entity edge)
    {
        return EntityLifecycle.CanUse(EntityManager, edge)
            && EntityManager.HasComponent<GraphEdge>(edge);
    }

    private bool IsValidRetagRequest(Entity edge)
    {
        return EntityLifecycle.CanUse(EntityManager, edge)
            && EntityManager.HasComponent<GraphEdge>(edge);
    }

    private Entity CreateGraphEdge(GraphCreateRequest request)
    {
        var edge = EntityManager.CreateEntity();
        EntityManager.AddComponentData(edge, new GraphEdge
        {
            A = request.A,
            B = request.B
        });
        return edge;
    }

    private void CopyEdgeTags(Entity source, Entity target)
    {
        SetTag<StructureEdgeTag>(target, EntityManager.HasComponent<StructureEdgeTag>(source));
        SetTag<HardEdgeTag>(target, EntityManager.HasComponent<HardEdgeTag>(source));
        SetTag<HealthEdgeTag>(target, EntityManager.HasComponent<HealthEdgeTag>(source));
        SetTag<RopeEdgeTag>(target, EntityManager.HasComponent<RopeEdgeTag>(source));
        SetTag<CircuitEdgeTag>(target, EntityManager.HasComponent<CircuitEdgeTag>(source));
        SetTag<ContactEdgeTag>(target, EntityManager.HasComponent<ContactEdgeTag>(source));
        SetTag<DeleteBoundaryEdgeTag>(target, EntityManager.HasComponent<DeleteBoundaryEdgeTag>(source));
    }

    private void RetagGraphEdge(Entity requestEntity, Entity edge)
    {
        CopyEdgeTags(requestEntity, edge);
    }

    private void SetTag<T>(Entity target, bool shouldHave) where T : unmanaged, IComponentData
    {
        var has = EntityManager.HasComponent<T>(target);

        if (shouldHave && !has)
        {
            EntityManager.AddComponentData(target, default(T));
        }
        else if (!shouldHave && has)
        {
            EntityManager.RemoveComponent<T>(target);
        }
    }

    private bool CreateDestroyRequest(Entity edge)
    {
        return EntityLifecycle.TryRequestDestroy(EntityManager, edge, GraphEdgeDestroyReason, out _);
    }
}
