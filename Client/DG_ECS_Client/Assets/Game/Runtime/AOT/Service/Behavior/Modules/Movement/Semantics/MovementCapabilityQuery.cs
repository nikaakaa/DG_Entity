using Unity.Entities;

public readonly struct MovementCapabilityQuery
{
    private readonly EntityManager entityManager;
    private readonly GameplaySemanticQuery semanticQuery;

    public MovementCapabilityQuery(EntityManager entityManager)
    {
        this.entityManager = entityManager;
        semanticQuery = new GameplaySemanticQuery(entityManager);
    }

    public bool CanTranslate(Entity body)
    {
        if (body == Entity.Null
            || !entityManager.Exists(body)
            || !entityManager.HasBuffer<BodyMember>(body))
        {
            return true;
        }

        var members = entityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            if (semanticQuery.HasTag(members[i].Member, MovementGameplayTags.TranslationLocked))
            {
                return false;
            }
        }

        return true;
    }

    public bool CanBePushed(Entity entity)
    {
        return CanBePushed(entity, ResolveRigidBody(entity));
    }

    public bool CanBePushed(Entity entity, Entity body)
    {
        if (EntityHasPushable(entity))
        {
            return true;
        }

        if (body == Entity.Null
            || body == entity
            || !entityManager.Exists(body)
            || !entityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var members = entityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            if (EntityHasPushable(members[i].Member))
            {
                return true;
            }
        }

        return false;
    }

    private bool EntityHasPushable(Entity entity)
    {
        return entity != Entity.Null
            && entityManager.Exists(entity)
            && (entityManager.HasComponent<PushableTag>(entity)
                || semanticQuery.HasTag(entity, MovementGameplayTags.Pushable));
    }

    private Entity ResolveRigidBody(Entity entity)
    {
        if (entity != Entity.Null
            && entityManager.Exists(entity)
            && entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(entity))
        {
            var owner = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(entity);

            if (owner.Body != Entity.Null && EntityLifecycle.CanUse(entityManager, owner.Body))
            {
                return owner.Body;
            }
        }

        return entity;
    }
}
