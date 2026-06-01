using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceInputSystemGroup))]
[UpdateAfter(typeof(BehaviorConsequenceRequestReadySystem))]
public partial class BehaviorMovePushMovementContributionSystem : SystemBase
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
        using var requestQuery = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult),
            typeof(BehaviorConsequenceReady));
        using var requestEntities = requestQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (!CanProduce(requestEntity, tick))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId))
            {
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                continue;
            }

            if (!TryReadCardinalDirection(requestEntity, out var direction))
            {
                FailRequest(requestEntity, tick, "MissingDirection");
                continue;
            }

            if (!TryReadSubjectBody(requestEntity, out var subjectBody))
            {
                FailRequest(requestEntity, tick, "MissingResolvedBody");
                continue;
            }

            var contributions = EntityManager.HasBuffer<BehaviorMovementContribution>(subjectBody)
                ? EntityManager.GetBuffer<BehaviorMovementContribution>(subjectBody)
                : EntityManager.AddBuffer<BehaviorMovementContribution>(subjectBody);
            contributions.Add(new BehaviorMovementContribution
            {
                RequestId = request.RequestId,
                SourceRequestEntity = requestEntity,
                SubjectBody = subjectBody,
                Direction = direction,
                Strength = 1,
                SourceKind = BehaviorMovementContributionSourceKind.Request,
                LinkMode = BehaviorMovementContributionLinkMode.DrivesLinkedMovement,
                Tick = tick,
                Priority = request.Priority,
                StableSortKey = ReadStableSortKey(request.Target, request)
            });
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                BehaviorTraceKind.ContributionAdded,
                detail: new FixedString64Bytes("MovementContribution"),
                targetEntity: subjectBody,
                cell: direction);
            SetContributionGenerated(requestEntity, tick);
        }
    }

    private bool CanProduce(Entity requestEntity, uint tick)
    {
        if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
        {
            return false;
        }

        if (!EntityManager.HasComponent<BehaviorConsequenceReady>(requestEntity)
            || EntityManager.GetComponentData<BehaviorConsequenceReady>(requestEntity).Tick != tick)
        {
            return false;
        }

        if (!EntityManager.HasComponent<BehaviorMovementContributionGenerated>(requestEntity))
        {
            return true;
        }

        return EntityManager.GetComponentData<BehaviorMovementContributionGenerated>(requestEntity).Tick != tick;
    }

    private bool TryReadCardinalDirection(Entity requestEntity, out int2 direction)
    {
        direction = default;

        if (!EntityManager.HasComponent<BehaviorGridDisplacementInput>(requestEntity))
        {
            return false;
        }

        direction = EntityManager.GetComponentData<BehaviorGridDisplacementInput>(requestEntity).Direction;

        if (math.all(direction == int2.zero))
        {
            return false;
        }

        if (math.abs(direction.x) + math.abs(direction.y) != 1)
        {
            direction = default;
            return false;
        }

        return true;
    }

    private void SetContributionGenerated(Entity requestEntity, uint tick)
    {
        var generated = new BehaviorMovementContributionGenerated
        {
            Tick = tick
        };

        if (EntityManager.HasComponent<BehaviorMovementContributionGenerated>(requestEntity))
        {
            EntityManager.SetComponentData(requestEntity, generated);
            return;
        }

        EntityManager.AddComponentData(requestEntity, generated);
    }

    private bool TryReadSubjectBody(Entity requestEntity, out Entity subjectBody)
    {
        subjectBody = Entity.Null;

        if (!EntityManager.HasBuffer<BehaviorResolvedBody>(requestEntity))
        {
            return false;
        }

        var bodies = EntityManager.GetBuffer<BehaviorResolvedBody>(requestEntity);

        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i].Body;

            if (EntityLifecycle.CanUse(EntityManager, body)
                && EntityManager.HasComponent<BodyTag<RigidBodyScopeTag>>(body))
            {
                subjectBody = body;
                return true;
            }
        }

        return false;
    }

    private ulong ReadStableSortKey(Entity target, BehaviorRequest request)
    {
        if (target != Entity.Null && EntityManager.HasComponent<StableEntityId>(target))
        {
            return EntityManager.GetComponentData<StableEntityId>(target).Value;
        }

        if (request.Actor != Entity.Null && EntityManager.HasComponent<StableEntityId>(request.Actor))
        {
            return EntityManager.GetComponentData<StableEntityId>(request.Actor).Value;
        }

        if (request.Owner != Entity.Null && EntityManager.HasComponent<StableEntityId>(request.Owner))
        {
            return EntityManager.GetComponentData<StableEntityId>(request.Owner).Value;
        }

        return request.RequestId.Value;
    }

    private void FailRequest(Entity requestEntity, uint tick, string detail)
    {
        BehaviorConsequenceFailure.Fail(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.Module,
            new FixedString64Bytes(detail));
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
