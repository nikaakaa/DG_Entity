using Unity.Entities;

public readonly struct GameplaySemanticQuery
{
    private readonly EntityManager entityManager;
    private readonly GameplayTagViewQuery tagQuery;

    public GameplaySemanticQuery(EntityManager entityManager)
    {
        this.entityManager = entityManager;
        tagQuery = new GameplayTagViewQuery(entityManager);
    }

    public bool HasTag(Entity target, GameplayTagId tag)
    {
        return tagQuery.HasTag(target, tag);
    }

    public bool TryGetModifier(Entity target, GameplayModifierChannelId channel, out GameplayModifierAggregate aggregate)
    {
        aggregate = default;

        if (target == Entity.Null
            || !entityManager.Exists(target)
            || !entityManager.HasBuffer<GameplayModifierAggregate>(target))
        {
            return false;
        }

        var aggregates = entityManager.GetBuffer<GameplayModifierAggregate>(target);

        for (int i = 0; i < aggregates.Length; i++)
        {
            if (aggregates[i].Channel.Value == channel.Value)
            {
                aggregate = aggregates[i];
                return true;
            }
        }

        return false;
    }
}
