using Unity.Entities;

public static class BehaviorRuntimeRequestInputTransfer
{
    public static void CopyStartInputs(EntityManager entityManager, Entity startRequest, Entity runtime)
    {
        if (entityManager.HasComponent<BehaviorRuntimeRequestInputTarget>(startRequest))
        {
            entityManager.AddComponentData(runtime, entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(startRequest));
        }
    }

    public static Entity ResolveTarget(EntityManager entityManager, Entity runtime, BehaviorRequestTypeId requestTypeId)
    {
        if (!entityManager.HasComponent<BehaviorRuntimeRequestInputTarget>(runtime))
        {
            return Entity.Null;
        }

        var target = entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(runtime);
        return target.RequestTypeId.Value == requestTypeId.Value ? target.Target : Entity.Null;
    }
}
