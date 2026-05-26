#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickCommitSystemGroup))]
[UpdateBefore(typeof(DeferredDestroySystem))]
public partial class RuntimeDebugEntityDestroySystem : SystemBase
{
    private static readonly FixedString64Bytes DestroyReason = new FixedString64Bytes("RuntimeDebug");

    protected override void OnCreate()
    {
        RequireForUpdate<RuntimeDebugDestroyEntityRequest>();
    }

    protected override void OnUpdate()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(RuntimeDebugDestroyEntityRequest));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<RuntimeDebugDestroyEntityRequest>(requestEntity);
            EntityLifecycle.TryRequestDestroy(EntityManager, request.Target, DestroyReason, out _);
            EntityManager.DestroyEntity(requestEntity);
        }
    }
}
#endif
