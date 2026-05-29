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
                || HasPlanBuildGenerated(subjectBody, tick)
                || !EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity))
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

            SetPlanBuildGenerated(subjectBody, tick);
            members.Dispose();
        }
    }

    private bool HasPlanBuildGenerated(Entity subjectBody, uint tick)
    {
        return EntityManager.HasComponent<BehaviorMovementPlanBuildGenerated>(subjectBody)
            && EntityManager.GetComponentData<BehaviorMovementPlanBuildGenerated>(subjectBody).Tick == tick;
    }

    private void SetPlanBuildGenerated(Entity subjectBody, uint tick)
    {
        if (EntityManager.HasComponent<BehaviorMovementPlanBuildGenerated>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, new BehaviorMovementPlanBuildGenerated { Tick = tick });
            return;
        }

        EntityManager.AddComponentData(subjectBody, new BehaviorMovementPlanBuildGenerated { Tick = tick });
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
        var memberInputs = new NativeList<BehaviorMovementPlanDraftMemberInput>(Allocator.Temp);
        var effects = new NativeList<BehaviorMovementPlanDraftEffect>(Allocator.Temp);
        var sources = new NativeList<BehaviorMovementPlanDraftSource>(Allocator.Temp);

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];
            var isAvailable = EntityLifecycle.CanUse(EntityManager, member);
            var hasGridPosition = isAvailable && EntityManager.HasComponent<GridPosition>(member);
            var fromCell = hasGridPosition
                ? EntityManager.GetComponentData<GridPosition>(member).Value
                : default;

            memberInputs.Add(new BehaviorMovementPlanDraftMemberInput
            {
                Member = member,
                FromCell = fromCell,
                ToCell = fromCell + outcome.Direction,
                IsAvailable = isAvailable ? (byte)1 : (byte)0,
                HasGridPosition = hasGridPosition ? (byte)1 : (byte)0
            });
        }

        CollectPlanSources(outcome.SubjectBody, requestEntity, request.RequestId, tick, sources);
        var result = BehaviorMovementPlanDraftBuilder.Build(
            new BehaviorMovementPlanDraftInput
            {
                Outcome = outcome,
                PlanRequestId = request.RequestId,
                PlanRequestEntity = requestEntity,
                Tick = tick
            },
            memberInputs.AsArray(),
            sources,
            effects);

        if (result.Status == BehaviorMovementPlanDraftStatus.MissingMemberGridPosition)
        {
            memberInputs.Dispose();
            effects.Dispose();
            sources.Dispose();
            FailRequest(requestEntity, tick, "MissingMemberGridPosition");
            return false;
        }

        var hasExistingPlan = BehaviorMovementGridPlanWriter.TryGetPlan(
            EntityManager,
            requestEntity,
            tick,
            out var planId,
            out _);

        if (!hasExistingPlan)
        {
            planId = BehaviorMovementGridPlanWriter.CreatePlan(
                EntityManager,
                requestEntity,
                request,
                outcome.Priority,
                outcome.StableSortKey,
                tick);
        }

        for (int i = 0; i < effects.Length; i++)
        {
            var effect = effects[i];
            BehaviorMovementGridPlanWriter.AddGridDisplacementEffect(
                EntityManager,
                requestEntity,
                planId,
                request.RequestId,
                effect.Target,
                effect.FromCell,
                effect.ToCell);
        }

        if (!hasExistingPlan)
        {
            BehaviorTraceWriter.Append(
                EntityManager,
                requestEntity,
                tick,
                BehaviorTraceStage.PlanBuild,
                BehaviorTraceKind.PlanProposed,
                detail: new FixedString64Bytes("GridDisplacement"),
                targetEntity: effects[0].Target,
                cell: effects[0].ToCell,
                planId: planId);
        }

        ApplyPlanSources(requestEntity, outcome.SubjectBody, planId, request.RequestId, tick, sources);
        memberInputs.Dispose();
        effects.Dispose();
        sources.Dispose();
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

    private void CollectPlanSources(
        Entity subjectBody,
        Entity representativeRequestEntity,
        BehaviorRequestId planRequestId,
        uint tick,
        NativeList<BehaviorMovementPlanDraftSource> sources)
    {
        if (!EntityManager.HasBuffer<BehaviorMovementReductionSource>(subjectBody))
        {
            return;
        }

        var reductionSources = EntityManager.GetBuffer<BehaviorMovementReductionSource>(subjectBody);

        for (int i = 0; i < reductionSources.Length; i++)
        {
            var source = reductionSources[i];

            if (source.Tick != tick)
            {
                continue;
            }

            sources.Add(new BehaviorMovementPlanDraftSource
            {
                SourceRequestId = source.RequestId,
                SourceRequestEntity = source.RequestEntity,
                SourceRole = source.RequestEntity == representativeRequestEntity
                    ? BehaviorConsequencePlanSourceRole.Representative
                    : BehaviorConsequencePlanSourceRole.Associated
            });
        }
    }

    private void ApplyPlanSources(
        Entity representativeRequestEntity,
        Entity subjectBody,
        BehaviorConsequencePlanId planId,
        BehaviorRequestId planRequestId,
        uint tick,
        NativeList<BehaviorMovementPlanDraftSource> sources)
    {
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];
            BehaviorMovementGridPlanWriter.AddSource(
                EntityManager,
                representativeRequestEntity,
                planId,
                planRequestId,
                source.SourceRequestId,
                source.SourceRequestEntity,
                tick,
                source.SourceRole);
            BehaviorTraceWriter.Append(
                EntityManager,
                source.SourceRequestEntity,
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

public static class BehaviorMovementPlanDraftBuilder
{
    public static BehaviorMovementPlanDraftResult Build(
        BehaviorMovementPlanDraftInput input,
        NativeArray<BehaviorMovementPlanDraftMemberInput> members,
        NativeList<BehaviorMovementPlanDraftSource> sources,
        NativeList<BehaviorMovementPlanDraftEffect> effects)
    {
        effects.Clear();

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (member.IsAvailable == 0 || member.HasGridPosition == 0)
            {
                return new BehaviorMovementPlanDraftResult
                {
                    Status = BehaviorMovementPlanDraftStatus.MissingMemberGridPosition
                };
            }
        }

        for (int i = 0; i < members.Length; i++)
        {
            var member = members[i];

            effects.Add(new BehaviorMovementPlanDraftEffect
            {
                Target = member.Member,
                FromCell = member.FromCell,
                ToCell = member.ToCell
            });
        }

        return new BehaviorMovementPlanDraftResult
        {
            Status = BehaviorMovementPlanDraftStatus.Created
        };
    }
}
