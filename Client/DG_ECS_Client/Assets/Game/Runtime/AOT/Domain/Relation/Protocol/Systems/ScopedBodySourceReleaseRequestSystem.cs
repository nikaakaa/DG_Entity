using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceReleaseRequestSystem<TScope> : SystemBase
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

        using var requestQuery = EntityManager.CreateEntityQuery(typeof(BodySourceReleaseRequest<TScope>));
        using var requests = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceReleaseRequest<TScope>>(requestEntity);
            DestroyMatchingGrant(request.Source, request.Key);
            EntityManager.DestroyEntity(requestEntity);
        }
    }

    private void DestroyMatchingGrant(Entity source, BodySourceGrantKey key)
    {
        using var grantQuery = EntityManager.CreateEntityQuery(typeof(BodySourceGrant<TScope>));
        using var grants = grantQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<TScope>>(grants[i]);

            if (grant.Source == source && grant.Key.Value == key.Value)
            {
                EntityManager.DestroyEntity(grants[i]);
                return;
            }
        }
    }
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceGrantRequestSystem))]
public partial class RigidBodySourceReleaseRequestSystem : ScopedBodySourceReleaseRequestSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceGrantRequestSystem))]
public partial class HealthBodySourceReleaseRequestSystem : ScopedBodySourceReleaseRequestSystem<HealthBodyScopeTag>
{
}
