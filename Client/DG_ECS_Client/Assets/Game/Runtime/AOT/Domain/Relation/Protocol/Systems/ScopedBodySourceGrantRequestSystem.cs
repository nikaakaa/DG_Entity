using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceGrantRequestSystem<TScope> : SystemBase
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

        using var requestQuery = EntityManager.CreateEntityQuery(typeof(BodySourceGrantRequest<TScope>));
        using var requests = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BodySourceGrantRequest<TScope>>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Source)
                && !HasMatchingGrant(request.Source, request.Key))
            {
                CreateGrantEntity(request);
            }

            EntityManager.DestroyEntity(requestEntity);
        }
    }

    private void CreateGrantEntity(BodySourceGrantRequest<TScope> request)
    {
        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new BodySourceGrant<TScope>
        {
            Source = request.Source,
            Key = request.Key
        });
    }

    private bool HasMatchingGrant(Entity source, BodySourceGrantKey key)
    {
        using var grantQuery = EntityManager.CreateEntityQuery(typeof(BodySourceGrant<TScope>));
        using var grants = grantQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<TScope>>(grants[i]);

            if (grant.Source == source && grant.Key.Value == key.Value)
            {
                return true;
            }
        }

        return false;
    }
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
public partial class RigidBodySourceGrantRequestSystem : ScopedBodySourceGrantRequestSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
public partial class HealthBodySourceGrantRequestSystem : ScopedBodySourceGrantRequestSystem<HealthBodyScopeTag>
{
}
