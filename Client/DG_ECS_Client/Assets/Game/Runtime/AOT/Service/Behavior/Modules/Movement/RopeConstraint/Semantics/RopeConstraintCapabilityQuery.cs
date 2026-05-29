using Unity.Entities;

public static class RopeConstraintGameplayTags
{
    public static readonly GameplayTagId Ropeable = new GameplayTagId { Value = 431003 };
}

public struct RopeableTag : IComponentData
{
}

public readonly struct RopeConstraintCapabilityQuery
{
    private readonly EntityManager entityManager;
    private readonly GameplayTagViewQuery tagQuery;
    private readonly MovementCapabilityQuery movementQuery;

    public RopeConstraintCapabilityQuery(EntityManager entityManager)
    {
        this.entityManager = entityManager;
        tagQuery = new GameplayTagViewQuery(entityManager);
        movementQuery = new MovementCapabilityQuery(entityManager);
    }

    public bool IsRopeable(Entity endpoint, Entity body)
    {
        if (EntityHasRopeable(endpoint))
        {
            return true;
        }

        if (body == Entity.Null
            || body == endpoint
            || !entityManager.Exists(body)
            || !entityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var members = entityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            if (EntityHasRopeable(members[i].Member))
            {
                return true;
            }
        }

        return false;
    }

    public bool CanTranslate(Entity body)
    {
        return movementQuery.CanTranslate(body);
    }

    private bool EntityHasRopeable(Entity entity)
    {
        return entity != Entity.Null
            && entityManager.Exists(entity)
            && (entityManager.HasComponent<RopeableTag>(entity)
                || tagQuery.HasTag(entity, RopeConstraintGameplayTags.Ropeable));
    }
}
