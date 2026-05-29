using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickCommitSystemGroup))]
public partial class DeferredDestroySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<SimulationTick>();
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.Cleanup) == 0)
        {
            return;
        }

        var tick = SystemAPI.GetSingleton<SimulationTick>().Value;

        ProcessDestroyRequests(tick);
        ExecutePendingDestroys(tick);
    }

    private void ProcessDestroyRequests(uint tick)
    {
        var query = EntityManager.CreateEntityQuery(typeof(DestroyRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<DestroyRequest>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Target))
            {
                MarkPendingDestroy(request.Target, request.Reason, tick);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ExecutePendingDestroys(uint tick)
    {
        var query = EntityManager.CreateEntityQuery(typeof(PendingDestroy), typeof(DestroyOnTick));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var target = entities[i];

            if (!EntityManager.Exists(target))
            {
                continue;
            }

            var destroyOnTick = EntityManager.GetComponentData<DestroyOnTick>(target);

            if (destroyOnTick.Value > tick)
            {
                continue;
            }

            var pendingDestroy = EntityManager.GetComponentData<PendingDestroy>(target);

            TransientEventWriter.Create(EntityManager, new EntityDestroyedEvent
            {
                Target = target,
                Reason = pendingDestroy.Reason,
                Tick = tick
            });

            EntityManager.DestroyEntity(target);
        }

        entities.Dispose();
    }

    private void MarkPendingDestroy(Entity target, FixedString64Bytes reason, uint tick)
    {
        if (EntityManager.HasComponent<PendingDestroy>(target))
        {
            return;
        }

        EntityManager.AddComponentData(target, new PendingDestroy
        {
            Reason = reason,
            RequestedTick = tick
        });

        EntityManager.AddComponentData(target, new DestroyOnTick
        {
            Value = tick + 1
        });

        TransientEventWriter.Create(EntityManager, new EntityDestroyingEvent
        {
            Target = target,
            Reason = reason,
            Tick = tick
        });
    }
}
