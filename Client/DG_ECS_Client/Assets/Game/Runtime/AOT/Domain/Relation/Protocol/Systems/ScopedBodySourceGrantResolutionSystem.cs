using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodySourceGrantResolutionSystem<TScope> : SystemBase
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

        using var sources = CollectGrantedSources();
        EmitDeclareRequests(sources);
        EmitRevokeRequests(sources);
    }

    private NativeHashSet<Entity> CollectGrantedSources()
    {
        var sources = new NativeHashSet<Entity>(8, Allocator.Temp);
        using var grantQuery = EntityManager.CreateEntityQuery(typeof(BodySourceGrant<TScope>));
        using var grants = grantQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<TScope>>(grants[i]);

            if (grant.Source != Entity.Null && EntityLifecycle.CanUse(EntityManager, grant.Source))
            {
                sources.Add(grant.Source);
            }
        }

        return sources;
    }

    private void EmitDeclareRequests(NativeHashSet<Entity> grantedSources)
    {
        var crud = new RelationCrud(EntityManager);
        var iterator = grantedSources.GetEnumerator();

        while (iterator.MoveNext())
        {
            var source = iterator.Current;

            if (EntityManager.HasComponent<BodySourceTag<TScope>>(source))
            {
                continue;
            }

            if (HasPendingDeclareRequest(source))
            {
                continue;
            }

            crud.DeclareBodySource<TScope>(source);
            MarkManagedByGrants(source);
        }
    }

    private void EmitRevokeRequests(NativeHashSet<Entity> grantedSources)
    {
        var crud = new RelationCrud(EntityManager);
        using var managedQuery = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<BodySourceManagedByGrants<TScope>>(),
            ComponentType.ReadOnly<BodySourceTag<TScope>>());
        using var managed = managedQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < managed.Length; i++)
        {
            var source = managed[i];

            if (grantedSources.Contains(source) || HasPendingRevokeRequest(source))
            {
                continue;
            }

            crud.RevokeBodySource<TScope>(source);
            EntityManager.RemoveComponent<BodySourceManagedByGrants<TScope>>(source);
        }
    }

    private void MarkManagedByGrants(Entity source)
    {
        if (!EntityManager.HasComponent<BodySourceManagedByGrants<TScope>>(source))
        {
            EntityManager.AddComponentData(source, new BodySourceManagedByGrants<TScope>());
        }
    }

    private bool HasPendingDeclareRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BodySourceDeclareRequest<TScope>));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            if (EntityManager.GetComponentData<BodySourceDeclareRequest<TScope>>(requests[i]).Source == source)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingRevokeRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BodySourceRevokeRequest<TScope>));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            if (EntityManager.GetComponentData<BodySourceRevokeRequest<TScope>>(requests[i]).Source == source)
            {
                return true;
            }
        }

        return false;
    }
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodySourceReleaseRequestSystem))]
public partial class RigidBodySourceGrantResolutionSystem : ScopedBodySourceGrantResolutionSystem<RigidBodyScopeTag>
{
}

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(HealthBodySourceReleaseRequestSystem))]
public partial class HealthBodySourceGrantResolutionSystem : ScopedBodySourceGrantResolutionSystem<HealthBodyScopeTag>
{
}
