using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorStartRequestSystem))]
[UpdateBefore(typeof(BehaviorResultResolveSystem))]
public partial class BehaviorControlRequestSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorControlRequest));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            var request = EntityManager.GetComponentData<BehaviorControlRequest>(requestEntity);

            if (request.Kind == BehaviorControlKind.Interrupt
                && EntityManager.Exists(request.Runtime)
                && EntityManager.HasComponent<BehaviorRuntime>(request.Runtime))
            {
                var runtime = EntityManager.GetComponentData<BehaviorRuntime>(request.Runtime);
                runtime.State = BehaviorRuntimeState.Interrupted;
                EntityManager.SetComponentData(request.Runtime, runtime);
            }

            EntityManager.DestroyEntity(requestEntity);
        }
    }
}
