using Unity.Entities;

public readonly struct GameplayEffectCommands
{
    private readonly EntityManager entityManager;

    public GameplayEffectCommands(EntityManager entityManager)
    {
        this.entityManager = entityManager;
    }

    public Entity Apply(GameplayEffectSpecId specId, Entity target, Entity source = default, Entity instigator = default)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectApplyRequest
        {
            SpecId = specId,
            Source = source,
            Instigator = instigator,
            Target = target
        });
        return request;
    }

    public Entity Remove(Entity activeEffect)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectRemoveRequest
        {
            ActiveEffect = activeEffect
        });
        return request;
    }
}
