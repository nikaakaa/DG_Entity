using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorClaimArbitrationSystem))]
public partial class BehaviorRequestResultLifecycleSystem : SystemBase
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
            typeof(BehaviorRequest),
            typeof(BehaviorRequestTerminal));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            var terminal = EntityManager.GetComponentData<BehaviorRequestTerminal>(requestEntity);

            if (terminal.ResultEmitted != 0)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (TryFindBehaviorResult(request.RequestId, out var resultEntity, out var result))
            {
                if (IsSameOutcome(terminal, result))
                {
                    terminal.ResultEmitted = 1;
                    EntityManager.SetComponentData(requestEntity, terminal);
                    continue;
                }

                MarkConflict(requestEntity, resultEntity, terminal, result);
                continue;
            }

            if (!EntityManager.HasComponent<BehaviorRequestLifecycleConflict>(requestEntity))
            {
                EmitResult(requestEntity, request, terminal);
                terminal.ResultEmitted = 1;
                EntityManager.SetComponentData(requestEntity, terminal);
            }
        }
    }

    private void EmitResult(Entity requestEntity, BehaviorRequest request, BehaviorRequestTerminal terminal)
    {
        var currentTick = ReadSimulationTick();
        var resultEntity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(resultEntity, new BehaviorResult
        {
            RequestId = request.RequestId,
            ClassId = terminal.ResultClassId,
            ReasonId = terminal.ReasonId,
            Reason = GetResultReason(terminal),
            CreatedTick = currentTick,
            ReadyTick = request.CreatedTick == currentTick ? currentTick + 1 : currentTick
        });
        BehaviorTraceWriter.Append(
            EntityManager,
            requestEntity,
            currentTick,
            BehaviorTraceStage.RequestLifecycle,
            BehaviorTraceKind.ResultEmitted,
            terminal.ReasonId,
            GetResultReason(terminal),
            targetEntity: resultEntity);
    }

    private bool TryFindBehaviorResult(
        BehaviorRequestId requestId,
        out Entity resultEntity,
        out BehaviorResult result)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorResult));
        using var resultEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < resultEntities.Length; i++)
        {
            resultEntity = resultEntities[i];
            result = EntityManager.GetComponentData<BehaviorResult>(resultEntity);

            if (AreSameRequest(result.RequestId, requestId))
            {
                return true;
            }
        }

        resultEntity = Entity.Null;
        result = default;
        return false;
    }

    private void MarkConflict(
        Entity requestEntity,
        Entity resultEntity,
        BehaviorRequestTerminal terminal,
        BehaviorResult existingResult)
    {
        if (!EntityManager.HasComponent<BehaviorRequestLifecycleConflict>(requestEntity))
        {
            EntityManager.AddComponentData(requestEntity, new BehaviorRequestLifecycleConflict
            {
                ExpectedClassId = terminal.ResultClassId,
                ExistingClassId = existingResult.ClassId,
                ExpectedReasonId = terminal.ReasonId,
                ExpectedDetail = terminal.Detail,
                ExistingReason = existingResult.Reason,
                Tick = ReadSimulationTick()
            });
        }

        if (!EntityManager.HasComponent<BehaviorResultClosed>(resultEntity)
            && !EntityManager.HasComponent<BehaviorResultConsumed>(resultEntity))
        {
            EntityManager.AddComponentData(resultEntity, new BehaviorResultClosed
            {
                Reason = BehaviorResultCloseReason.LifecycleConflict,
                Tick = ReadSimulationTick()
            });
        }
    }

    private static bool IsSameOutcome(BehaviorRequestTerminal terminal, BehaviorResult result)
    {
        return terminal.ResultClassId == result.ClassId
            && terminal.ReasonId == result.ReasonId
            && GetResultReason(terminal).Equals(result.Reason);
    }

    private static FixedString64Bytes GetResultReason(BehaviorRequestTerminal terminal)
    {
        return terminal.Detail.Length > 0
            ? terminal.Detail
            : new FixedString64Bytes(terminal.ReasonId.ToString());
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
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
