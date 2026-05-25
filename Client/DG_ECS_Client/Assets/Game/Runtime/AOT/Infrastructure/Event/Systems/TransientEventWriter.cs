using Unity.Entities;

public static class TransientEventWriter
{
    public static Entity Create<T>(EntityManager entityManager, T component)
        where T : unmanaged, IComponentData
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new TransientEventTag());
        entityManager.AddComponentData(entity, component);
        return entity;
    }
}
