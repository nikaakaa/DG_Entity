using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceCommandSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
{
    private EntityQuery tickQuery;
    private EntityQuery declareRequestQuery;
    private EntityQuery revokeRequestQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery affectedSetQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        declareRequestQuery = GetEntityQuery(typeof(BodySourceDeclareRequest<TScope>));
        revokeRequestQuery = GetEntityQuery(typeof(BodySourceRevokeRequest<TScope>));
        dirtyQuery = GetEntityQuery(typeof(BodyDirtyTag<TScope>));
        affectedSetQuery = GetEntityQuery(
            typeof(BodyAffectedSource<TScope>),
            typeof(BodyAffectedEndpoint<TScope>),
            typeof(BodyAffectedEdge<TScope>),
            typeof(BodyAffectedBody<TScope>));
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
        var requests = declareRequestQuery.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceDeclareRequest<TScope>>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Source))
            {
                AddSourceTag(request.Source);
                MarkAffectedSource(request.Source);
                shouldMarkDirty = true;
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        if (shouldMarkDirty)
        {
            MarkDirty();
        }

        requests.Dispose();
    }

    private void ProcessRevokeRequests()
    {
        var requests = revokeRequestQuery.ToEntityArray(Allocator.Temp);
        var shouldMarkDirty = false;

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceRevokeRequest<TScope>>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Source)
                && EntityManager.HasComponent<BodySourceTag<TScope>>(request.Source))
            {
                MarkAffectedSource(request.Source);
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
        if (dirtyQuery.IsEmptyIgnoreFilter)
        {
            var dirty = EntityManager.CreateEntity();
            EntityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
        }
    }

    private void MarkAffectedSource(Entity source)
    {
        var affectedSet = BodyAffectedSet.GetOrCreate<TScope>(EntityManager, affectedSetQuery);
        BodyAffectedSet.AddSource<TScope>(EntityManager, affectedSet, source);
        MarkAffectedOwnerBody(affectedSet, source);
    }

    private void MarkAffectedOwnerBody(Entity affectedSet, Entity source)
    {
        if (!EntityManager.HasComponent<BodyMemberOwner<TScope>>(source))
        {
            return;
        }

        var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(source);

        if (owner.Body != Entity.Null)
        {
            BodyAffectedSet.AddBody<TScope>(EntityManager, affectedSet, owner.Body);
        }
    }
}
