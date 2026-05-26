using Unity.Collections;
using Unity.Entities;

public static class BehaviorTagPolicyCopy
{
    public static void CopyDefinitionPolicy(EntityManager entityManager, Entity definition, Entity runtime)
    {
        CopyPolicy(entityManager, definition, runtime, BehaviorTagPolicySourceKind.DefinitionDefault, definition);
    }

    public static void CopyRuntimePolicy(EntityManager entityManager, Entity runtime, Entity request)
    {
        if (entityManager.HasComponent<BehaviorTagPolicy>(runtime))
        {
            var source = entityManager.GetComponentData<BehaviorTagPolicy>(runtime);
            CopyPolicy(entityManager, runtime, request, source.Source, source.SourceEntity);
            return;
        }

        CopyPolicy(entityManager, runtime, request, BehaviorTagPolicySourceKind.DefinitionDefault, runtime);
    }

    private static void CopyPolicy(
        EntityManager entityManager,
        Entity source,
        Entity target,
        BehaviorTagPolicySourceKind sourceKind,
        Entity sourceEntity)
    {
        var copied = false;
        copied |= CopyBuffer<BehaviorGrantedTag>(entityManager, source, target);
        copied |= CopyBuffer<BehaviorBlockedByTag>(entityManager, source, target);
        copied |= CopyBuffer<BehaviorInterruptByTag>(entityManager, source, target);
        copied |= CopyBuffer<BehaviorRemovedTag>(entityManager, source, target);

        if (copied || entityManager.HasComponent<BehaviorTagPolicy>(source))
        {
            SetPolicy(entityManager, target, sourceKind, sourceEntity);
        }
    }

    private static bool CopyBuffer<TBuffer>(EntityManager entityManager, Entity source, Entity target)
        where TBuffer : unmanaged, IBufferElementData
    {
        if (!entityManager.Exists(source) || !entityManager.HasBuffer<TBuffer>(source))
        {
            return false;
        }

        using var copiedValues = entityManager.GetBuffer<TBuffer>(source).ToNativeArray(Allocator.Temp);
        var targetBuffer = entityManager.HasBuffer<TBuffer>(target)
            ? entityManager.GetBuffer<TBuffer>(target)
            : entityManager.AddBuffer<TBuffer>(target);
        targetBuffer.Clear();

        for (int i = 0; i < copiedValues.Length; i++)
        {
            targetBuffer.Add(copiedValues[i]);
        }

        return true;
    }

    private static void SetPolicy(
        EntityManager entityManager,
        Entity target,
        BehaviorTagPolicySourceKind sourceKind,
        Entity sourceEntity)
    {
        var policy = new BehaviorTagPolicy
        {
            Source = sourceKind,
            SourceEntity = sourceEntity
        };

        if (entityManager.HasComponent<BehaviorTagPolicy>(target))
        {
            entityManager.SetComponentData(target, policy);
            return;
        }

        entityManager.AddComponentData(target, policy);
    }
}
