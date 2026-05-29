using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorStartRequestSystem))]
[UpdateBefore(typeof(BehaviorControlRequestSystem))]
public partial class BehaviorRuntimeInterruptPolicySystem : SystemBase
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

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRuntime),
            typeof(BehaviorInterruptByTag));
        using var runtimeEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < runtimeEntities.Length; i++)
        {
            var runtimeEntity = runtimeEntities[i];
            var runtime = EntityManager.GetComponentData<BehaviorRuntime>(runtimeEntity);

            if (runtime.State == BehaviorRuntimeState.Interrupted
                || runtime.State == BehaviorRuntimeState.Finished
                || runtime.State == BehaviorRuntimeState.Failed)
            {
                continue;
            }

            if (HasPendingInterrupt(runtimeEntity))
            {
                continue;
            }

            var interruptTags = EntityManager.GetBuffer<BehaviorInterruptByTag>(runtimeEntity);
            var shouldInterrupt = false;

            for (int j = 0; j < interruptTags.Length; j++)
            {
                if (!HasObservedTag(runtimeEntity, runtime, interruptTags[j].Tag))
                {
                    continue;
                }

                shouldInterrupt = true;
                break;
            }

            if (shouldInterrupt)
            {
                CreateInterruptRequest(runtimeEntity);
            }
        }
    }

    private bool HasObservedTag(Entity runtimeEntity, BehaviorRuntime runtime, BehaviorTagId tag)
    {
        return HasObservedTag(runtimeEntity, tag)
            || HasObservedTag(runtime.Owner, tag)
            || HasObservedTag(runtime.Anchor, tag);
    }

    private bool HasObservedTag(Entity entity, BehaviorTagId tag)
    {
        if (entity == Entity.Null
            || !EntityManager.Exists(entity)
            || !EntityManager.HasBuffer<BehaviorTagPolicyObservedTag>(entity))
        {
            return false;
        }

        var tags = EntityManager.GetBuffer<BehaviorTagPolicyObservedTag>(entity);

        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i].Tag.Value == tag.Value)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasPendingInterrupt(Entity runtimeEntity)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorControlRequest));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var request = EntityManager.GetComponentData<BehaviorControlRequest>(requestEntities[i]);

            if (request.Runtime == runtimeEntity && request.Kind == BehaviorControlKind.Interrupt)
            {
                return true;
            }
        }

        return false;
    }

    private void CreateInterruptRequest(Entity runtimeEntity)
    {
        var requestEntity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(requestEntity, new BehaviorControlRequest
        {
            Runtime = runtimeEntity,
            Kind = BehaviorControlKind.Interrupt
        });
    }
}
