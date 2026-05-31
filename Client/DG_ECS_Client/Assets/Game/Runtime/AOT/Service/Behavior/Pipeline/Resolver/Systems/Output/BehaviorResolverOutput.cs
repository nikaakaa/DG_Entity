using Unity.Collections;
using Unity.Entities;

public static class BehaviorResolverOutput
{
    public static void SetResolveResult(
        EntityManager entityManager,
        Entity requestEntity,
        BehaviorResolveStatus status)
    {
        EnsureOutputBuffers(entityManager, requestEntity);

        var isTerminal = status == BehaviorResolveStatus.Succeeded ? (byte)0 : (byte)1;
        var result = new BehaviorResolveResult
        {
            Status = status,
            IsTerminal = isTerminal
        };

        if (entityManager.HasComponent<BehaviorResolveResult>(requestEntity))
        {
            entityManager.SetComponentData(requestEntity, result);
        }
        else
        {
            entityManager.AddComponentData(requestEntity, result);
        }

        BehaviorTraceWriter.Append(
            entityManager,
            requestEntity,
            ReadSimulationTick(entityManager),
            BehaviorTraceStage.Resolver,
            status == BehaviorResolveStatus.Succeeded ? BehaviorTraceKind.Resolved : BehaviorTraceKind.Failed,
            status == BehaviorResolveStatus.Succeeded
                ? BehaviorResultReasons.None
                : BehaviorResultReasons.ResolverFailed,
            new FixedString64Bytes(status.ToString()));

        if (isTerminal != 0)
        {
            SetTerminal(
                entityManager,
                requestEntity,
                BehaviorResultClasses.Rejected,
                BehaviorResultReasons.ResolverFailed,
                new FixedString64Bytes(status.ToString()));
        }
    }

    public static void AddBody(EntityManager entityManager, Entity requestEntity, Entity body)
    {
        EnsureOutputBuffers(entityManager, requestEntity);
        var bodies = entityManager.GetBuffer<BehaviorResolvedBody>(requestEntity);

        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i].Body == body)
            {
                return;
            }
        }

        bodies.Add(new BehaviorResolvedBody { Body = body });
    }

    public static void AddMembers(EntityManager entityManager, Entity requestEntity, Entity body)
    {
        EnsureOutputBuffers(entityManager, requestEntity);

        if (!entityManager.HasBuffer<BodyMember>(body))
        {
            return;
        }

        var bodyMembers = entityManager.GetBuffer<BodyMember>(body);
        var resolvedMembers = entityManager.GetBuffer<BehaviorResolvedMember>(requestEntity);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            var member = bodyMembers[i].Member;

            if (!EntityLifecycle.CanUse(entityManager, member)
                || HasResolvedMember(resolvedMembers, body, member))
            {
                continue;
            }

            resolvedMembers.Add(new BehaviorResolvedMember
            {
                Body = body,
                Member = member
            });
        }
    }

    public static void AddMember(
        EntityManager entityManager,
        Entity requestEntity,
        Entity body,
        Entity member)
    {
        EnsureOutputBuffers(entityManager, requestEntity);

        if (!EntityLifecycle.CanUse(entityManager, member))
        {
            return;
        }

        var resolvedMembers = entityManager.GetBuffer<BehaviorResolvedMember>(requestEntity);

        if (HasResolvedMember(resolvedMembers, body, member))
        {
            return;
        }

        resolvedMembers.Add(new BehaviorResolvedMember
        {
            Body = body,
            Member = member
        });
    }

    public static void AddEdge(
        EntityManager entityManager,
        Entity requestEntity,
        Entity edge,
        Entity originMember,
        Entity candidateMember,
        Entity candidateBody)
    {
        EnsureOutputBuffers(entityManager, requestEntity);
        var edges = entityManager.GetBuffer<BehaviorResolvedEdge>(requestEntity);

        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i].Edge == edge
                && edges[i].OriginMember == originMember
                && edges[i].CandidateMember == candidateMember)
            {
                return;
            }
        }

        edges.Add(new BehaviorResolvedEdge
        {
            Edge = edge,
            OriginMember = originMember,
            CandidateMember = candidateMember,
            CandidateBody = candidateBody
        });
    }

    public static void EnsureOutputBuffers(EntityManager entityManager, Entity requestEntity)
    {
        if (!entityManager.HasBuffer<BehaviorResolvedBody>(requestEntity))
        {
            entityManager.AddBuffer<BehaviorResolvedBody>(requestEntity);
        }

        if (!entityManager.HasBuffer<BehaviorResolvedMember>(requestEntity))
        {
            entityManager.AddBuffer<BehaviorResolvedMember>(requestEntity);
        }

        if (!entityManager.HasBuffer<BehaviorResolvedEdge>(requestEntity))
        {
            entityManager.AddBuffer<BehaviorResolvedEdge>(requestEntity);
        }
    }

    private static void SetTerminal(
        EntityManager entityManager,
        Entity requestEntity,
        BehaviorResultClassId kind,
        BehaviorResultReasonId reason,
        FixedString64Bytes detail)
    {
        var terminal = new BehaviorRequestTerminal
        {
            ResultClassId = kind,
            ReasonId = reason,
            Detail = detail,
            ResultEmitted = 0,
            TerminalTick = ReadSimulationTick(entityManager)
        };

        if (entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            entityManager.SetComponentData(requestEntity, terminal);
            return;
        }

        entityManager.AddComponentData(requestEntity, terminal);
    }

    private static bool HasResolvedMember(
        DynamicBuffer<BehaviorResolvedMember> members,
        Entity body,
        Entity member)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i].Body == body && members[i].Member == member)
            {
                return true;
            }
        }

        return false;
    }

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}
