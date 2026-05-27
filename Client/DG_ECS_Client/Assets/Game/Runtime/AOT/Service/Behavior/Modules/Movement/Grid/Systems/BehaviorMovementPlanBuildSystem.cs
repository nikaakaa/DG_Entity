using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequencePlanBuildSystemGroup))]
public partial class BehaviorMovementPlanBuildSystem : SystemBase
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
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementSolveOutcome));
        using var subjectBodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(subjectBody);

            if (outcome.Tick != tick
                || outcome.Status != BehaviorMovementSolveOutcomeStatus.CanMove
                || !EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity)
                || EntityManager.HasComponent<BehaviorConsequencePlanGenerated>(outcome.RepresentativeRequestEntity))
            {
                continue;
            }

            if (!TryCollectMembers(subjectBody, out var members))
            {
                FailRequest(outcome.RepresentativeRequestEntity, tick, "MissingResolvedBody");
                continue;
            }

            if (!TryCreatePlan(outcome, members, tick))
            {
                members.Dispose();
                continue;
            }

            members.Dispose();
        }
    }

    private bool TryCollectMembers(Entity subjectBody, out NativeList<Entity> members)
    {
        members = new NativeList<Entity>(Allocator.Temp);

        if (!EntityLifecycle.CanUse(EntityManager, subjectBody)
            || !EntityManager.HasBuffer<BodyMember>(subjectBody))
        {
            members.Dispose();
            members = default;
            return false;
        }

        var bodyMembers = EntityManager.GetBuffer<BodyMember>(subjectBody);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            AddUnique(members, bodyMembers[i].Member);
        }

        if (members.Length > 0)
        {
            return true;
        }

        members.Dispose();
        members = default;
        return false;
    }

    private bool TryCreatePlan(BehaviorMovementSolveOutcome outcome, NativeList<Entity> members, uint tick)
    {
        var requestEntity = outcome.RepresentativeRequestEntity;
        var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
        var fromCells = new NativeList<int2>(Allocator.Temp);
        var toCells = new NativeList<int2>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member)
                || !EntityManager.HasComponent<GridPosition>(member))
            {
                fromCells.Dispose();
                toCells.Dispose();
                FailRequest(requestEntity, tick, "MissingMemberGridPosition");
                return false;
            }

            var fromCell = EntityManager.GetComponentData<GridPosition>(member).Value;
            fromCells.Add(fromCell);
            toCells.Add(fromCell + outcome.Direction);
        }

        var planId = BehaviorConsequenceGridDisplacementPlanWriter.CreatePlan(
            EntityManager,
            requestEntity,
            request,
            outcome.Priority,
            outcome.StableSortKey,
            tick);

        for (int i = 0; i < members.Length; i++)
        {
            BehaviorConsequenceGridDisplacementPlanWriter.AddGridDisplacementEffect(
                EntityManager,
                requestEntity,
                planId,
                request.RequestId,
                members[i],
                fromCells[i],
                toCells[i]);
        }

        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.PlanBuild,
            BehaviorTraceKind.PlanProposed,
            detail: new FixedString64Bytes("GridDisplacement"),
            targetEntity: members[0],
            cell: toCells[0],
            planId: planId);
        AddPlanSources(outcome.SubjectBody, requestEntity, planId, request.RequestId, tick);
        fromCells.Dispose();
        toCells.Dispose();
        return true;
    }

    private void FailRequest(Entity requestEntity, uint tick, string detail)
    {
        BehaviorConsequenceFailure.Fail(
            EntityManager,
            requestEntity,
            tick,
            BehaviorTraceStage.PlanBuild,
            new FixedString64Bytes(detail));
    }

    private void AddPlanSources(
        Entity subjectBody,
        Entity representativeRequestEntity,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId planRequestId,
        uint tick)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return;
        }

        if (!EntityManager.HasBuffer<BehaviorConsequencePlanSource>(representativeRequestEntity))
        {
            EntityManager.AddBuffer<BehaviorConsequencePlanSource>(representativeRequestEntity);
        }

        var sources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);

        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];

            if (source.Tick != tick)
            {
                continue;
            }

            BehaviorConsequenceGridDisplacementPlanWriter.AddSource(
                EntityManager,
                representativeRequestEntity,
                planId,
                planRequestId,
                source.RequestId,
                source.RequestEntity,
                tick,
                source.RequestEntity == representativeRequestEntity
                    ? BehaviorConsequencePlanSourceRole.Representative
                    : BehaviorConsequencePlanSourceRole.Associated);
            BehaviorTraceWriter.Append(
                EntityManager,
                source.RequestEntity,
                tick,
                BehaviorTraceStage.PlanBuild,
                BehaviorTraceKind.SourceAssociated,
                detail: new FixedString64Bytes("PlanSource"),
                targetEntity: subjectBody,
                planId: planId,
                relatedRequestEntity: representativeRequestEntity,
                relatedRequestId: planRequestId);
        }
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

    private static void AddUnique(NativeList<Entity> members, Entity member)
    {
        if (!Contains(members, member))
        {
            members.Add(member);
        }
    }

    private static bool Contains(NativeList<Entity> members, Entity member)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i] == member)
            {
                return true;
            }
        }

        return false;
    }
}
