using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceDirtySystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
{
    private EntityQuery tickQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        if (HasCoverageMismatch())
        {
            MarkBodyDirty();
        }
    }

    private bool HasCoverageMismatch()
    {
        var sourceQuery = EntityManager.CreateEntityQuery(typeof(BodySourceTag<TScope>));
        var bodyQuery = EntityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        var sources = sourceQuery.ToEntityArray(Allocator.Temp);
        var bodies = bodyQuery.ToEntityArray(Allocator.Temp);

        var hasMismatch = HasUncoveredAvailableSource(sources, bodies)
            || HasInvalidBodyMember(bodies);

        bodies.Dispose();
        sources.Dispose();
        bodyQuery.Dispose();
        sourceQuery.Dispose();
        return hasMismatch;
    }

    private bool HasUncoveredAvailableSource(NativeArray<Entity> sources, NativeArray<Entity> bodies)
    {
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (EntityLifecycle.CanUse(EntityManager, source) && !HasAvailableBodyMember(source, bodies))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasAvailableBodyMember(Entity source, NativeArray<Entity> bodies)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            if (!EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasBuffer<BodyMember>(body))
            {
                continue;
            }

            var members = EntityManager.GetBuffer<BodyMember>(body);

            for (int j = 0; j < members.Length; j++)
            {
                if (members[j].Member == source)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool HasInvalidBodyMember(NativeArray<Entity> bodies)
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            if (!EntityManager.Exists(body) || !EntityManager.HasBuffer<BodyMember>(body))
            {
                continue;
            }

            var members = EntityManager.GetBuffer<BodyMember>(body);

            for (int j = 0; j < members.Length; j++)
            {
                if (!IsAvailableBodySource(members[j].Member))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsAvailableBodySource(Entity member)
    {
        return EntityLifecycle.CanUse(EntityManager, member)
            && EntityManager.HasComponent<BodySourceTag<TScope>>(member);
    }

    private void MarkBodyDirty()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));

        if (query.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
        }

        query.Dispose();
    }
}
