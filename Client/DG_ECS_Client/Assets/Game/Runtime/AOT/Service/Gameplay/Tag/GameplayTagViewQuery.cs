using Unity.Entities;

public readonly struct GameplayTagViewQuery
{
    private readonly EntityManager entityManager;

    public GameplayTagViewQuery(EntityManager entityManager)
    {
        this.entityManager = entityManager;
    }

    public bool HasTag(Entity target, GameplayTagId tag)
    {
        if (target == Entity.Null
            || !entityManager.Exists(target)
            || !entityManager.HasBuffer<OwnedGameplayTag>(target))
        {
            return false;
        }

        var tags = entityManager.GetBuffer<OwnedGameplayTag>(target);

        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i].Tag.Value == tag.Value && tags[i].Count > 0)
            {
                return true;
            }
        }

        return false;
    }
}
