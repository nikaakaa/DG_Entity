using Unity.Collections;
using Unity.Entities;

public static class EntityLifecycle
{
    public static bool CanUse(EntityManager entityManager, Entity entity)
    {
        return entity != Entity.Null
            && entityManager.Exists(entity)
            && !entityManager.HasComponent<PendingDestroy>(entity);
    }

    public static bool TryRequestDestroy(
        EntityManager entityManager,
        Entity target,
        FixedString64Bytes reason,
        out Entity requestEntity)
    {
        requestEntity = Entity.Null;

        if (!CanUse(entityManager, target))
        {
            return false;
        }

        requestEntity = entityManager.CreateEntity();
        entityManager.AddComponentData(requestEntity, new DestroyRequest
        {
            Target = target,
            Reason = reason
        });

        return true;
    }
}
