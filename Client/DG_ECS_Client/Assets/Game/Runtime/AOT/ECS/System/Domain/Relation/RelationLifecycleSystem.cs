using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickDomainSystemGroup))]
public partial class RelationLifecycleSystem : SystemBase
{
    private static readonly FixedString64Bytes RelationEdgeDestroyReason = new FixedString64Bytes("RelationEdge");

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
        var query = EntityManager.CreateEntityQuery(typeof(RelationCreateRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<RelationCreateRequest>(requestEntity);

            if (IsValidCreateRequest(request))
            {
                var edge = CreateRelationEdge(request);
                CopyRelationTags(requestEntity, edge);

                if (EntityManager.HasComponent<HardRelationTag>(edge))
                {
                    MarkRigidRelationGroupDirty();
                    MarkBodyDirty();
                }
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessRetagRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RelationRetagRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<RelationRetagRequest>(requestEntity);

            if (IsValidRetagRequest(request.Edge))
            {
                RetagRelationEdge(requestEntity, request.Edge);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessDestroyRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RelationDestroyRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<RelationDestroyRequest>(requestEntity);

            if (IsValidDestroyRequest(request.Edge))
            {
                CreateDestroyRequest(request.Edge);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private bool IsValidCreateRequest(RelationCreateRequest request)
    {
        return request.A != request.B
            && EntityLifecycle.CanUse(EntityManager, request.A)
            && EntityLifecycle.CanUse(EntityManager, request.B);
    }

    private bool IsValidDestroyRequest(Entity edge)
    {
        return EntityLifecycle.CanUse(EntityManager, edge)
            && EntityManager.HasComponent<RelationEdge>(edge);
    }

    private bool IsValidRetagRequest(Entity edge)
    {
        return EntityLifecycle.CanUse(EntityManager, edge)
            && EntityManager.HasComponent<RelationEdge>(edge);
    }

    private Entity CreateRelationEdge(RelationCreateRequest request)
    {
        var edge = EntityManager.CreateEntity();
        EntityManager.AddComponentData(edge, new RelationEdge
        {
            A = request.A,
            B = request.B
        });
        return edge;
    }

    private void CopyRelationTags(Entity source, Entity target)
    {
        SetTag<StructureRelationTag>(target, EntityManager.HasComponent<StructureRelationTag>(source));
        SetTag<HardRelationTag>(target, EntityManager.HasComponent<HardRelationTag>(source));
        SetTag<RopeRelationTag>(target, EntityManager.HasComponent<RopeRelationTag>(source));
        SetTag<CircuitRelationTag>(target, EntityManager.HasComponent<CircuitRelationTag>(source));
        SetTag<ContactRelationTag>(target, EntityManager.HasComponent<ContactRelationTag>(source));
        SetTag<DeleteBoundaryRelationTag>(target, EntityManager.HasComponent<DeleteBoundaryRelationTag>(source));
    }

    private void RetagRelationEdge(Entity requestEntity, Entity edge)
    {
        var hadHard = EntityManager.HasComponent<HardRelationTag>(edge);
        CopyRelationTags(requestEntity, edge);

        if (hadHard != EntityManager.HasComponent<HardRelationTag>(edge))
        {
            MarkRigidRelationGroupDirty();
            MarkBodyDirty();
        }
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

    private void CreateDestroyRequest(Entity edge)
    {
        EntityLifecycle.TryRequestDestroy(EntityManager, edge, RelationEdgeDestroyReason, out _);
    }

    private void MarkRigidRelationGroupDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(RigidRelationGroupDirtyTag));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new RigidRelationGroupDirtyTag());
        }

        query.Dispose();
    }

    private void MarkBodyDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag());
        }

        query.Dispose();
    }
}
