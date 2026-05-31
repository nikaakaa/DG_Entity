using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateBefore(typeof(HealthBodySourceGrantRequestSystem))]
public partial class GameplayHealthBodyRelationAdapterSystem : SystemBase
{
    private static readonly BodySourceGrantKey GrantKey = new BodySourceGrantKey { Value = 412001 };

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

        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<OwnedGameplayTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var semanticQuery = new GameplaySemanticQuery(EntityManager);

        for (int i = 0; i < entities.Length; i++)
        {
            var source = entities[i];

            if (!EntityLifecycle.CanUse(EntityManager, source))
            {
                continue;
            }

            if (semanticQuery.HasTag(source, HealthBodyRelationTagIds.BodySourceHealth))
            {
                SubmitGrant(source);
            }
        }

        ReleaseMissingGrants(semanticQuery);
    }

    private void SubmitGrant(Entity source)
    {
        if (!HasGrant(source) && !HasPendingGrantRequest(source))
        {
            new RelationCrud(EntityManager).GrantBodySource<HealthBodyScopeTag>(source, GrantKey);
        }
    }

    private void ReleaseMissingGrants(GameplaySemanticQuery semanticQuery)
    {
        using var grantQuery = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<HealthBodyScopeTag>>());
        using var grants = grantQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<HealthBodyScopeTag>>(grants[i]);

            if (grant.Key.Value != GrantKey.Value
                || HasPendingReleaseRequest(grant.Source)
                || semanticQuery.HasTag(grant.Source, HealthBodyRelationTagIds.BodySourceHealth))
            {
                continue;
            }

            new RelationCrud(EntityManager).ReleaseBodySource<HealthBodyScopeTag>(grant.Source, GrantKey);
        }
    }

    private bool HasGrant(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<HealthBodyScopeTag>>());
        using var grants = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < grants.Length; i++)
        {
            var grant = EntityManager.GetComponentData<BodySourceGrant<HealthBodyScopeTag>>(grants[i]);

            if (grant.Source == source && grant.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingGrantRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrantRequest<HealthBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceGrantRequest<HealthBodyScopeTag>>(requests[i]);

            if (request.Source == source && request.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingReleaseRequest(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceReleaseRequest<HealthBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var request = EntityManager.GetComponentData<BodySourceReleaseRequest<HealthBodyScopeTag>>(requests[i]);

            if (request.Source == source && request.Key.Value == GrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }
}
