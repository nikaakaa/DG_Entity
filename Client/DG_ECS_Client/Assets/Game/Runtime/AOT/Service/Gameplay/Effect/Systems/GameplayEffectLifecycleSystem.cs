using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayEffectSystemGroup))]
[UpdateAfter(typeof(GameplayEffectApplySystem))]
public partial class GameplayEffectLifecycleSystem : SystemBase
{
    private static readonly FixedString64Bytes DestroyReason = new FixedString64Bytes("GameplayEffect");

    protected override void OnCreate()
    {
        RequireForUpdate<SimulationTick>();
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        var tick = SystemAPI.GetSingleton<SimulationTick>().Value;
        ProcessRemoveRequests();
        ProcessExpires(tick);
    }

    private void ProcessRemoveRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(GameplayEffectRemoveRequest));
        var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            var request = EntityManager.GetComponentData<GameplayEffectRemoveRequest>(requestEntity);

            if (EntityManager.Exists(request.ActiveEffect)
                && EntityManager.HasComponent<ActiveGameplayEffect>(request.ActiveEffect))
            {
                MarkInactive(request.ActiveEffect, ActiveGameplayEffectState.Removed);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        requestEntities.Dispose();
    }

    private void ProcessExpires(uint tick)
    {
        var query = EntityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        var activeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < activeEntities.Length; i++)
        {
            var activeEntity = activeEntities[i];
            var active = EntityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);

            if (active.State != ActiveGameplayEffectState.Active
                || active.ExpireTick == 0
                || tick < active.ExpireTick)
            {
                continue;
            }

            MarkInactive(activeEntity, ActiveGameplayEffectState.Expired);
        }

        activeEntities.Dispose();
    }

    private void MarkInactive(Entity activeEntity, ActiveGameplayEffectState state)
    {
        var active = EntityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);

        if (active.State != ActiveGameplayEffectState.Active)
        {
            return;
        }

        active.State = state;
        EntityManager.SetComponentData(activeEntity, active);
        MarkTargetDirty(active.Target);
        EntityLifecycle.TryRequestDestroy(EntityManager, activeEntity, DestroyReason, out _);
    }

    private void MarkTargetDirty(Entity target)
    {
        if (target != Entity.Null
            && EntityManager.Exists(target)
            && !EntityManager.HasComponent<GameplayEffectViewDirty>(target))
        {
            EntityManager.AddComponent<GameplayEffectViewDirty>(target);
        }
    }
}
