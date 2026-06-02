using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequencePlanBuildSystemGroup))]
public partial class BehaviorMovementPlanBuildSystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery solveOutcomeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        solveOutcomeQuery = GetEntityQuery(typeof(BehaviorMovementSolveOutcome));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var subjectBodies = solveOutcomeQuery.ToEntityArray(Allocator.Temp);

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

            if (HasCurrentBlockedByPushableOutcomeForRequest(subjectBodies, outcome.RepresentativeRequestId, tick))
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

    private bool HasCurrentBlockedByPushableOutcomeForRequest(
        NativeArray<Entity> subjectBodies,
        BehaviorRequestId requestId,
        uint tick)
    {
        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];
            var outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(subjectBody);

            if (outcome.Tick == tick
                && outcome.Status == BehaviorMovementSolveOutcomeStatus.BlockedByPushable
                && AreSameRequest(outcome.RepresentativeRequestId, requestId)
                && EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
                && !EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity))
            {
                return true;
            }
        }

        return false;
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
        var memberInputs = new NativeList<BehaviorMovementPlanDraftMemberInput>(Allocator.TempJob);
        var effects = new NativeList<BehaviorMovementPlanDraftEffect>(Allocator.TempJob);
        var sources = new NativeList<BehaviorMovementPlanDraftSource>(Allocator.TempJob);
        var jobResult = new NativeArray<BehaviorMovementPlanDraftJobResult>(1, Allocator.TempJob);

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
        new BehaviorMovementPlanDraftJob
        {
            Input = new BehaviorMovementPlanDraftInput
            {
                Outcome = outcome,
                PlanRequestId = request.RequestId,
                PlanRequestEntity = requestEntity,
                Tick = tick
            },
            Members = memberInputs.AsArray(),
            Sources = sources.AsArray(),
            Result = jobResult,
            Effects = effects
        }.Schedule().Complete();

        var result = jobResult[0].Result;

        if (result.Status == BehaviorMovementPlanDraftStatus.MissingMemberGridPosition)
        {
            memberInputs.Dispose();
            effects.Dispose();
            sources.Dispose();
            jobResult.Dispose();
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
        jobResult.Dispose();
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
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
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

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }
}

public struct BehaviorMovementPlanDraftJobResult
{
    public BehaviorMovementPlanDraftResult Result;
    public int EffectCount;
    public int SourceCount;
}

[BurstCompile]
public struct BehaviorMovementPlanDraftJob : IJob
{
    public BehaviorMovementPlanDraftInput Input;
    [ReadOnly] public NativeArray<BehaviorMovementPlanDraftMemberInput> Members;
    [ReadOnly] public NativeArray<BehaviorMovementPlanDraftSource> Sources;
    public NativeArray<BehaviorMovementPlanDraftJobResult> Result;
    public NativeList<BehaviorMovementPlanDraftEffect> Effects;

    public void Execute()
    {
        Effects.Clear();

        for (int i = 0; i < Members.Length; i++)
        {
            var member = Members[i];

            if (member.IsAvailable == 0 || member.HasGridPosition == 0)
            {
                Result[0] = new BehaviorMovementPlanDraftJobResult
                {
                    Result = new BehaviorMovementPlanDraftResult
                    {
                        Status = BehaviorMovementPlanDraftStatus.MissingMemberGridPosition
                    },
                    SourceCount = Sources.Length
                };
                return;
            }
        }

        for (int i = 0; i < Members.Length; i++)
        {
            var member = Members[i];
            Effects.Add(new BehaviorMovementPlanDraftEffect
            {
                Target = member.Member,
                FromCell = member.FromCell,
                ToCell = member.ToCell
            });
        }

        Result[0] = new BehaviorMovementPlanDraftJobResult
        {
            Result = new BehaviorMovementPlanDraftResult
            {
                Status = BehaviorMovementPlanDraftStatus.Created
            },
            EffectCount = Effects.Length,
            SourceCount = Sources.Length
        };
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
