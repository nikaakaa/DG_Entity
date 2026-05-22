using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(RelationBodyLifecycleSystem))]
public partial class RelationBodyDirtyFromDestroySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
        RequireForUpdate<EntityDestroyingEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Cleanup) == 0)
        {
            return;
        }

        var query = EntityManager.CreateEntityQuery(typeof(EntityDestroyingEvent));
        var events = query.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < events.Length; i++)
        {
            var destroyingEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);

            if (AffectsBodyLifecycle(destroyingEvent.Target))
            {
                shouldMarkDirty = true;
                break;
            }
        }

        if (shouldMarkDirty)
        {
            MarkBodyDirty();
        }

        events.Dispose();
        query.Dispose();
    }

    private bool AffectsBodyLifecycle(Entity target)
    {
        if (target == Entity.Null || !EntityManager.Exists(target))
        {
            return false;
        }

        if (EntityManager.HasComponent<BodySourceTag>(target))
        {
            return true;
        }

        if (EntityManager.HasComponent<RelationEdge>(target)
            && EntityManager.HasComponent<HardRelationTag>(target))
        {
            return true;
        }

        return IsHardRelationEndpoint(target);
    }

    private bool IsHardRelationEndpoint(Entity target)
    {
        var query = EntityManager.CreateEntityQuery(typeof(RelationEdge), typeof(HardRelationTag));
        var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityManager.Exists(edge) || EntityManager.HasComponent<PendingDestroy>(edge))
            {
                continue;
            }

            var relation = EntityManager.GetComponentData<RelationEdge>(edge);

            if (relation.A == target || relation.B == target)
            {
                edges.Dispose();
                query.Dispose();
                return true;
            }
        }

        edges.Dispose();
        query.Dispose();
        return false;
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

