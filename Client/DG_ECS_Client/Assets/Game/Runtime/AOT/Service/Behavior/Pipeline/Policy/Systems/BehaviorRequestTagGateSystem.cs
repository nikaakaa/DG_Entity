using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(BehaviorRequestGateSystemGroup))]
public partial class BehaviorRequestTagGateSystem : SystemBase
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

        var tick = ReadSimulationTick();
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(BehaviorBlockedByTag));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            if (!BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var blocked = EntityManager.GetBuffer<BehaviorBlockedByTag>(requestEntity);
            var isBlocked = false;
            var blockedTag = default(BehaviorTagId);

            for (int j = 0; j < blocked.Length; j++)
            {
                if (!HasObservedTag(requestEntity, request, blocked[j].Tag))
                {
                    continue;
                }

                isBlocked = true;
                blockedTag = blocked[j].Tag;
                break;
            }

            if (isBlocked)
            {
                var detail = BuildDetail(blockedTag);
                BehaviorRequestTerminalWriter.TrySet(
                    EntityManager,
                    requestEntity,
                    tick,
                    BehaviorTraceStage.RequestGate,
                    BehaviorTraceKind.Blocked,
                    BehaviorResultKind.Blocked,
                    BehaviorRequestTerminalReason.TagBlocked,
                    detail);
            }
        }
    }

    private bool HasObservedTag(Entity requestEntity, BehaviorRequest request, BehaviorTagId tag)
    {
        return HasObservedTag(requestEntity, tag)
            || HasObservedTag(request.Runtime, tag)
            || HasObservedTag(request.Owner, tag)
            || HasObservedTag(request.Anchor, tag)
            || HasObservedTag(request.Actor, tag)
            || HasObservedTag(request.Target, tag);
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

    private static FixedString64Bytes BuildDetail(BehaviorTagId tag)
    {
        return new FixedString64Bytes($"TagBlocked:{tag.Value}");
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}
