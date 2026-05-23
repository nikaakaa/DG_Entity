using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceCommandSystem<TScope> : SystemBase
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

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        ProcessDeclareRequests();
        ProcessRevokeRequests();
    }

    private void ProcessDeclareRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodySourceDeclareRequest<TScope>));
        var requests = query.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceDeclareRequest<TScope>>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Source))
            {
                AddSourceTag(request.Source);
                shouldMarkDirty = true;
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        if (shouldMarkDirty)
        {
            MarkDirty();
        }

        requests.Dispose();
        query.Dispose();
    }

    private void ProcessRevokeRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(BodySourceRevokeRequest<TScope>));
        var requests = query.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceRevokeRequest<TScope>>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Source)
                && EntityManager.HasComponent<BodySourceTag<TScope>>(request.Source))
            {
                EntityManager.RemoveComponent<BodySourceTag<TScope>>(request.Source);
                shouldMarkDirty = true;
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        if (shouldMarkDirty)
        {
            MarkDirty();
        }

        requests.Dispose();
        query.Dispose();
    }

    private void AddSourceTag(Entity source)
    {
        if (!EntityManager.HasComponent<BodySourceTag<TScope>>(source))
        {
            EntityManager.AddComponentData(source, new BodySourceTag<TScope>());
        }
    }

    private void MarkDirty()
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
