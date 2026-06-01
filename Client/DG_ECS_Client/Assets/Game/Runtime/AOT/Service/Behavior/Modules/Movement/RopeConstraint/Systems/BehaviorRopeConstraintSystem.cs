using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateBefore(typeof(BehaviorMovementContributionReducerSystem))]
public partial class BehaviorRopeConstraintSystem : SystemBase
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
        using var contributionInputs = new NativeList<BehaviorRopeConstraintContributionInput>(Allocator.Temp);
        using var endpointSnapshots = new NativeList<BehaviorRopeConstraintEndpointSnapshot>(Allocator.Temp);
        using var edgeSnapshots = new NativeList<BehaviorRopeConstraintEdgeSnapshot>(Allocator.Temp);
        CollectInputs(tick, contributionInputs, endpointSnapshots, edgeSnapshots);

        if (contributionInputs.Length == 0 || edgeSnapshots.Length == 0)
        {
            return;
        }

        using var corrections = new NativeList<BehaviorRopeConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorRopeConstraintTerminalOutput>(Allocator.Temp);
        BehaviorRopeConstraintDecider.Decide(
            contributionInputs.AsArray(),
            endpointSnapshots.AsArray(),
            edgeSnapshots.AsArray(),
            tick,
            corrections,
            terminals);
        ApplyCorrections(corrections, tick);
        ApplyTerminals(terminals, tick);
    }

    private void CollectInputs(
        uint tick,
        NativeList<BehaviorRopeConstraintContributionInput> contributionInputs,
        NativeList<BehaviorRopeConstraintEndpointSnapshot> endpointSnapshots,
        NativeList<BehaviorRopeConstraintEdgeSnapshot> edgeSnapshots)
    {
        using var contributionQuery = EntityManager.CreateEntityQuery(typeof(BehaviorMovementContribution));
        using var subjectBodies = contributionQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjectBodies.Length; i++)
        {
            var subjectBody = subjectBodies[i];

            if (HasGenerated(subjectBody, tick)
                || !EntityLifecycle.CanUse(EntityManager, subjectBody))
            {
                continue;
            }

            var contributions = EntityManager.GetBuffer<BehaviorMovementContribution>(subjectBody);

            for (int j = 0; j < contributions.Length; j++)
            {
                var contribution = contributions[j];

                if (contribution.Tick != tick
                    || contribution.SourceKind == BehaviorMovementContributionSourceKind.RopeConstraint
                    || math.all(contribution.Direction == int2.zero)
                    || contribution.Strength <= 0)
                {
                    continue;
                }

                contributionInputs.Add(new BehaviorRopeConstraintContributionInput
                {
                    SubjectBody = subjectBody,
                    RequestId = contribution.RequestId,
                    RequestEntity = contribution.SourceRequestEntity,
                    Direction = contribution.Direction,
                    Strength = contribution.Strength,
                    Tick = contribution.Tick,
                    Priority = contribution.Priority,
                    StableSortKey = contribution.StableSortKey
                });
            }
        }

        CollectEdges(edgeSnapshots, endpointSnapshots);
    }

    private void CollectEdges(
        NativeList<BehaviorRopeConstraintEdgeSnapshot> edgeSnapshots,
        NativeList<BehaviorRopeConstraintEndpointSnapshot> endpointSnapshots)
    {
        var capabilityQuery = new RopeConstraintCapabilityQuery(EntityManager);
        using var edgeQuery = EntityManager.CreateEntityQuery(typeof(GraphEdge), typeof(RopeEdgeTag));
        using var edges = edgeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edgeEntity = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edgeEntity))
            {
                continue;
            }

            var edge = EntityManager.GetComponentData<GraphEdge>(edgeEntity);
            var definitionId = EntityManager.HasComponent<RopeEdgeDefinitionRef>(edgeEntity)
                ? EntityManager.GetComponentData<RopeEdgeDefinitionRef>(edgeEntity).DefinitionId
                : default;
            var definition = BehaviorRopeDefinitionRegistry.Resolve(definitionId);
            edgeSnapshots.Add(new BehaviorRopeConstraintEdgeSnapshot
            {
                Edge = edgeEntity,
                A = edge.A,
                B = edge.B,
                MaxLengthCells = definition.MaxLengthCells,
                SolverBudget = definition.SolverBudget
            });
            AddEndpointSnapshot(edge.A, endpointSnapshots, capabilityQuery);
            AddEndpointSnapshot(edge.B, endpointSnapshots, capabilityQuery);
        }
    }

    private void AddEndpointSnapshot(
        Entity endpoint,
        NativeList<BehaviorRopeConstraintEndpointSnapshot> endpointSnapshots,
        RopeConstraintCapabilityQuery capabilityQuery)
    {
        if (FindEndpoint(endpointSnapshots.AsArray(), endpoint) >= 0)
        {
            return;
        }

        var isAvailable = EntityLifecycle.CanUse(EntityManager, endpoint);
        var hasGrid = isAvailable && EntityManager.HasComponent<GridPosition>(endpoint);
        var body = ResolveRigidBody(endpoint);
        endpointSnapshots.Add(new BehaviorRopeConstraintEndpointSnapshot
        {
            Endpoint = endpoint,
            Body = body,
            Cell = hasGrid ? EntityManager.GetComponentData<GridPosition>(endpoint).Value : default,
            IsAvailable = isAvailable ? (byte)1 : (byte)0,
            HasGridPosition = hasGrid ? (byte)1 : (byte)0,
            IsRopeable = capabilityQuery.IsRopeable(endpoint, body) ? (byte)1 : (byte)0,
            CanTranslate = capabilityQuery.CanTranslate(body) ? (byte)1 : (byte)0
        });
    }

    private Entity ResolveRigidBody(Entity endpoint)
    {
        if (endpoint != Entity.Null
            && EntityManager.Exists(endpoint)
            && EntityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(endpoint))
        {
            var owner = EntityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(endpoint);

            if (owner.Body != Entity.Null && EntityLifecycle.CanUse(EntityManager, owner.Body))
            {
                return owner.Body;
            }
        }

        return endpoint;
    }

    private void ApplyCorrections(NativeList<BehaviorRopeConstraintCorrectionOutput> corrections, uint tick)
    {
        for (int i = 0; i < corrections.Length; i++)
        {
            var correction = corrections[i];

            if (!EntityLifecycle.CanUse(EntityManager, correction.SubjectBody)
                || math.all(correction.Direction == int2.zero))
            {
                continue;
            }

            var contributions = EntityManager.HasBuffer<BehaviorMovementContribution>(correction.SubjectBody)
                ? EntityManager.GetBuffer<BehaviorMovementContribution>(correction.SubjectBody)
                : EntityManager.AddBuffer<BehaviorMovementContribution>(correction.SubjectBody);
            contributions.Add(new BehaviorMovementContribution
            {
                RequestId = correction.RequestId,
                SourceRequestEntity = correction.RequestEntity,
                SubjectBody = correction.SubjectBody,
                Direction = correction.Direction,
                Strength = 1,
                SourceKind = BehaviorMovementContributionSourceKind.RopeConstraint,
                LinkMode = BehaviorMovementContributionLinkMode.DrivesLinkedMovement,
                Tick = tick,
                Priority = correction.Priority,
                StableSortKey = correction.StableSortKey
            });
            BehaviorTraceWriter.Append(
                EntityManager,
                correction.RequestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                BehaviorTraceKind.ContributionAdded,
                detail: new FixedString64Bytes("RopeCorrection"),
                targetEntity: correction.SubjectBody,
                cell: correction.Direction);
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorMovementContribution));
        using var subjects = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjects.Length; i++)
        {
            SetGenerated(subjects[i], tick);
        }
    }

    private void ApplyTerminals(NativeList<BehaviorRopeConstraintTerminalOutput> terminals, uint tick)
    {
        for (int i = 0; i < terminals.Length; i++)
        {
            var terminal = terminals[i];
            BehaviorRequestTerminalWriter.TrySet(
                EntityManager,
                terminal.RequestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                terminal.Detail == BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.ConflictingCorrection
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.IncompatibleActiveMovement
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.InvalidCorrection
                    ? BehaviorTraceKind.Unresolved
                    : BehaviorTraceKind.Blocked,
                terminal.Detail == BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.ConflictingCorrection
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.IncompatibleActiveMovement
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.InvalidCorrection
                    ? BehaviorResultClasses.Failed
                    : BehaviorResultClasses.Blocked,
                terminal.Detail == BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.ConflictingCorrection
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.IncompatibleActiveMovement
                    || terminal.Detail == BehaviorRopeConstraintTerminalDetail.InvalidCorrection
                    ? BehaviorResultReasons.ConsequenceFailed
                    : BehaviorResultReasons.ConsequenceBlocked,
                ToFixedString(terminal.Detail),
                terminal.RelatedEntity,
                terminal.Direction);
        }
    }

    private bool HasGenerated(Entity subjectBody, uint tick)
    {
        return EntityManager.HasComponent<BehaviorRopeConstraintGenerated>(subjectBody)
            && EntityManager.GetComponentData<BehaviorRopeConstraintGenerated>(subjectBody).Tick == tick;
    }

    private void SetGenerated(Entity subjectBody, uint tick)
    {
        if (EntityManager.HasComponent<BehaviorRopeConstraintGenerated>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, new BehaviorRopeConstraintGenerated { Tick = tick });
            return;
        }

        EntityManager.AddComponentData(subjectBody, new BehaviorRopeConstraintGenerated { Tick = tick });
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

    private static int FindEndpoint(NativeArray<BehaviorRopeConstraintEndpointSnapshot> endpoints, Entity endpoint)
    {
        for (int i = 0; i < endpoints.Length; i++)
        {
            if (endpoints[i].Endpoint == endpoint)
            {
                return i;
            }
        }

        return -1;
    }

    private static FixedString64Bytes ToFixedString(BehaviorRopeConstraintTerminalDetail detail)
    {
        switch (detail)
        {
            case BehaviorRopeConstraintTerminalDetail.EndpointUnavailable:
                return new FixedString64Bytes("RopeEndpointUnavailable");
            case BehaviorRopeConstraintTerminalDetail.EndpointNotRopeable:
                return new FixedString64Bytes("RopeEndpointNotRopeable");
            case BehaviorRopeConstraintTerminalDetail.EndpointCannotTranslate:
                return new FixedString64Bytes("RopeEndpointCannotTranslate");
            case BehaviorRopeConstraintTerminalDetail.IncompatibleActiveMovement:
                return new FixedString64Bytes("RopeIncompatibleActiveMovement");
            case BehaviorRopeConstraintTerminalDetail.ConflictingCorrection:
                return new FixedString64Bytes("RopeConflictingCorrection");
            case BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget:
                return new FixedString64Bytes("RopeUnstableWithinBudget");
            case BehaviorRopeConstraintTerminalDetail.InvalidCorrection:
                return new FixedString64Bytes("RopeInvalidCorrection");
            default:
                return new FixedString64Bytes("RopeConstraint");
        }
    }
}

public static class BehaviorRopeConstraintDecider
{
    public static void Decide(
        NativeArray<BehaviorRopeConstraintContributionInput> inputs,
        NativeArray<BehaviorRopeConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorRopeConstraintEdgeSnapshot> edges,
        uint tick,
        NativeList<BehaviorRopeConstraintCorrectionOutput> corrections,
        NativeList<BehaviorRopeConstraintTerminalOutput> terminals)
    {
        corrections.Clear();
        terminals.Clear();

        var maxIterations = ResolveSolverBudget(edges);

        if (inputs.Length == 0 || edges.Length == 0 || maxIterations <= 0)
        {
            return;
        }

        using var movements = new NativeList<BehaviorRopeConstraintContributionInput>(Allocator.Temp);
        using var activeIndices = new NativeList<int>(Allocator.Temp);

        for (int i = 0; i < inputs.Length; i++)
        {
            movements.Add(inputs[i]);
            activeIndices.Add(i);
        }

        var stable = false;

        for (int iteration = 0; iteration < maxIterations; iteration++)
        {
            var beforeCorrections = corrections.Length;
            using var candidateCorrections = new NativeList<BehaviorRopeConstraintContributionInput>(Allocator.Temp);

            for (int i = 0; i < activeIndices.Length; i++)
            {
                var active = movements[activeIndices[i]];
                EvaluateActiveMovement(active, movements.AsArray(), endpoints, edges, candidateCorrections, terminals);
            }

            if (terminals.Length > 0)
            {
                corrections.Clear();
                return;
            }

            if (!ReduceCandidates(candidateCorrections.AsArray(), movements, corrections, tick, out var conflictTerminal))
            {
                if (conflictTerminal.RequestEntity != Entity.Null)
                {
                    terminals.Add(conflictTerminal);
                }

                corrections.Clear();
                return;
            }

            activeIndices.Clear();

            for (int i = beforeCorrections; i < corrections.Length; i++)
            {
                activeIndices.Add(movements.Length);
                movements.Add(new BehaviorRopeConstraintContributionInput
                {
                    SubjectBody = corrections[i].SubjectBody,
                    RequestId = corrections[i].RequestId,
                    RequestEntity = corrections[i].RequestEntity,
                    Direction = corrections[i].Direction,
                    Strength = 1,
                    Tick = corrections[i].Tick,
                    Priority = corrections[i].Priority,
                    StableSortKey = corrections[i].StableSortKey
                });
            }

            if (activeIndices.Length == 0)
            {
                stable = true;
                break;
            }
        }

        if (!stable)
        {
            terminals.Add(new BehaviorRopeConstraintTerminalOutput
            {
                RequestEntity = inputs[0].RequestEntity,
                RelatedEntity = inputs[0].SubjectBody,
                Direction = inputs[0].Direction,
                Detail = BehaviorRopeConstraintTerminalDetail.UnstableWithinBudget
            });
            corrections.Clear();
        }
    }

    private static void EvaluateActiveMovement(
        BehaviorRopeConstraintContributionInput active,
        NativeArray<BehaviorRopeConstraintContributionInput> movements,
        NativeArray<BehaviorRopeConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorRopeConstraintEdgeSnapshot> edges,
        NativeList<BehaviorRopeConstraintContributionInput> candidates,
        NativeList<BehaviorRopeConstraintTerminalOutput> terminals)
    {
        if (!TryFindEndpointByBody(endpoints, active.SubjectBody, out var activeEndpoint))
        {
            return;
        }

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (edge.A != activeEndpoint.Endpoint && edge.B != activeEndpoint.Endpoint)
            {
                continue;
            }

            var passiveEntity = edge.A == activeEndpoint.Endpoint ? edge.B : edge.A;

            if (!TryFindEndpoint(endpoints, passiveEntity, out var passiveEndpoint))
            {
                AddTerminal(terminals, active, passiveEntity, BehaviorRopeConstraintTerminalDetail.EndpointUnavailable);
                continue;
            }

            if (!CanEndpointParticipate(activeEndpoint, out var activeFailure))
            {
                AddTerminal(terminals, active, activeEndpoint.Endpoint, activeFailure);
                continue;
            }

            if (!CanEndpointParticipate(passiveEndpoint, out var passiveFailure))
            {
                AddTerminal(terminals, active, passiveEndpoint.Endpoint, passiveFailure);
                continue;
            }

            var activeMovedCell = activeEndpoint.Cell + active.Direction;
            var passiveMovementCount = CountMovementsForBody(movements, passiveEndpoint.Body, out var passiveMovement);

            if (passiveMovementCount > 0)
            {
                var passiveMovedCell = passiveEndpoint.Cell + passiveMovement.Direction;

                if (Manhattan(activeMovedCell, passiveMovedCell) > ResolveMaxLength(edge))
                {
                    AddTerminal(terminals, active, passiveEndpoint.Endpoint, BehaviorRopeConstraintTerminalDetail.IncompatibleActiveMovement);
                }

                continue;
            }

            var maxLength = ResolveMaxLength(edge);

            if (Manhattan(activeMovedCell, passiveEndpoint.Cell) <= maxLength)
            {
                continue;
            }

            var correction = activeMovedCell - passiveEndpoint.Cell;
            correction = ShortestCardinalCorrection(correction, maxLength);

            if (!TryNormalizeCardinal(correction, out var direction))
            {
                AddTerminal(terminals, active, passiveEndpoint.Endpoint, BehaviorRopeConstraintTerminalDetail.InvalidCorrection);
                continue;
            }

            candidates.Add(new BehaviorRopeConstraintContributionInput
            {
                SubjectBody = passiveEndpoint.Body,
                RequestId = active.RequestId,
                RequestEntity = active.RequestEntity,
                Direction = direction,
                Strength = 1,
                Tick = active.Tick,
                Priority = active.Priority,
                StableSortKey = active.StableSortKey
            });
        }
    }

    private static bool ReduceCandidates(
        NativeArray<BehaviorRopeConstraintContributionInput> candidates,
        NativeList<BehaviorRopeConstraintContributionInput> movements,
        NativeList<BehaviorRopeConstraintCorrectionOutput> corrections,
        uint tick,
        out BehaviorRopeConstraintTerminalOutput conflictTerminal)
    {
        conflictTerminal = default;

        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (candidate.SubjectBody == Entity.Null
                || math.all(candidate.Direction == int2.zero)
                || HasMovementForBody(movements.AsArray(), candidate.SubjectBody)
                || HasCorrection(corrections.AsArray(), candidate.SubjectBody, candidate.Direction))
            {
                continue;
            }

            if (TryFindDifferentCandidate(candidates, i, out var conflict)
                || TryFindConflictingCorrection(corrections.AsArray(), candidate, out conflict))
            {
                conflictTerminal = new BehaviorRopeConstraintTerminalOutput
                {
                    RequestEntity = candidate.RequestEntity,
                    RelatedEntity = candidate.SubjectBody,
                    Direction = conflict.Direction,
                    Detail = BehaviorRopeConstraintTerminalDetail.ConflictingCorrection
                };
                return false;
            }

            corrections.Add(new BehaviorRopeConstraintCorrectionOutput
            {
                SubjectBody = candidate.SubjectBody,
                RequestId = candidate.RequestId,
                RequestEntity = candidate.RequestEntity,
                Direction = candidate.Direction,
                Tick = tick,
                Priority = candidate.Priority,
                StableSortKey = candidate.StableSortKey
            });
        }

        return true;
    }

    private static bool TryFindDifferentCandidate(
        NativeArray<BehaviorRopeConstraintContributionInput> candidates,
        int currentIndex,
        out BehaviorRopeConstraintContributionInput conflict)
    {
        var current = candidates[currentIndex];

        for (int i = currentIndex + 1; i < candidates.Length; i++)
        {
            var candidate = candidates[i];

            if (candidate.SubjectBody == current.SubjectBody
                && !math.all(candidate.Direction == current.Direction))
            {
                conflict = candidate;
                return true;
            }
        }

        conflict = default;
        return false;
    }

    private static bool TryFindConflictingCorrection(
        NativeArray<BehaviorRopeConstraintCorrectionOutput> corrections,
        BehaviorRopeConstraintContributionInput candidate,
        out BehaviorRopeConstraintContributionInput conflict)
    {
        for (int i = 0; i < corrections.Length; i++)
        {
            var correction = corrections[i];

            if (correction.SubjectBody == candidate.SubjectBody
                && !math.all(correction.Direction == candidate.Direction))
            {
                conflict = new BehaviorRopeConstraintContributionInput
                {
                    SubjectBody = correction.SubjectBody,
                    RequestEntity = correction.RequestEntity,
                    RequestId = correction.RequestId,
                    Direction = correction.Direction,
                    Tick = correction.Tick,
                    Priority = correction.Priority,
                    StableSortKey = correction.StableSortKey
                };
                return true;
            }
        }

        conflict = default;
        return false;
    }

    private static bool CanEndpointParticipate(
        BehaviorRopeConstraintEndpointSnapshot endpoint,
        out BehaviorRopeConstraintTerminalDetail failure)
    {
        if (endpoint.IsAvailable == 0 || endpoint.HasGridPosition == 0 || endpoint.Body == Entity.Null)
        {
            failure = BehaviorRopeConstraintTerminalDetail.EndpointUnavailable;
            return false;
        }

        if (endpoint.IsRopeable == 0)
        {
            failure = BehaviorRopeConstraintTerminalDetail.EndpointNotRopeable;
            return false;
        }

        if (endpoint.CanTranslate == 0)
        {
            failure = BehaviorRopeConstraintTerminalDetail.EndpointCannotTranslate;
            return false;
        }

        failure = BehaviorRopeConstraintTerminalDetail.None;
        return true;
    }

    private static bool TryNormalizeCardinal(int2 correction, out int2 direction)
    {
        if (correction.x != 0 && correction.y != 0)
        {
            direction = default;
            return false;
        }

        if (correction.x != 0)
        {
            direction = new int2(math.sign(correction.x), 0);
            return true;
        }

        if (correction.y != 0)
        {
            direction = new int2(0, math.sign(correction.y));
            return true;
        }

        direction = default;
        return false;
    }

    private static int CountMovementsForBody(
        NativeArray<BehaviorRopeConstraintContributionInput> movements,
        Entity body,
        out BehaviorRopeConstraintContributionInput firstMovement)
    {
        firstMovement = default;
        var count = 0;

        for (int i = 0; i < movements.Length; i++)
        {
            if (movements[i].SubjectBody != body)
            {
                continue;
            }

            if (count == 0)
            {
                firstMovement = movements[i];
            }

            count++;
        }

        return count;
    }

    private static bool HasMovementForBody(NativeArray<BehaviorRopeConstraintContributionInput> movements, Entity body)
    {
        for (int i = 0; i < movements.Length; i++)
        {
            if (movements[i].SubjectBody == body)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasCorrection(
        NativeArray<BehaviorRopeConstraintCorrectionOutput> corrections,
        Entity body,
        int2 direction)
    {
        for (int i = 0; i < corrections.Length; i++)
        {
            if (corrections[i].SubjectBody == body
                && math.all(corrections[i].Direction == direction))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryFindEndpointByBody(
        NativeArray<BehaviorRopeConstraintEndpointSnapshot> endpoints,
        Entity body,
        out BehaviorRopeConstraintEndpointSnapshot endpoint)
    {
        for (int i = 0; i < endpoints.Length; i++)
        {
            if (endpoints[i].Body == body)
            {
                endpoint = endpoints[i];
                return true;
            }
        }

        endpoint = default;
        return false;
    }

    private static bool TryFindEndpoint(
        NativeArray<BehaviorRopeConstraintEndpointSnapshot> endpoints,
        Entity entity,
        out BehaviorRopeConstraintEndpointSnapshot endpoint)
    {
        for (int i = 0; i < endpoints.Length; i++)
        {
            if (endpoints[i].Endpoint == entity)
            {
                endpoint = endpoints[i];
                return true;
            }
        }

        endpoint = default;
        return false;
    }

    private static void AddTerminal(
        NativeList<BehaviorRopeConstraintTerminalOutput> terminals,
        BehaviorRopeConstraintContributionInput active,
        Entity related,
        BehaviorRopeConstraintTerminalDetail detail)
    {
        terminals.Add(new BehaviorRopeConstraintTerminalOutput
        {
            RequestEntity = active.RequestEntity,
            RelatedEntity = related,
            Direction = active.Direction,
            Detail = detail
        });
    }

    private static int Manhattan(int2 a, int2 b)
    {
        return math.abs(a.x - b.x) + math.abs(a.y - b.y);
    }

    private static int ResolveMaxLength(BehaviorRopeConstraintEdgeSnapshot edge)
    {
        return edge.MaxLengthCells > 0 ? edge.MaxLengthCells : BehaviorRopeDefinitionRegistry.DefaultDefinition.MaxLengthCells;
    }

    private static int ResolveSolverBudget(NativeArray<BehaviorRopeConstraintEdgeSnapshot> edges)
    {
        var budget = int.MaxValue;

        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i].SolverBudget > 0 && edges[i].SolverBudget < budget)
            {
                budget = edges[i].SolverBudget;
            }
        }

        return budget == int.MaxValue ? BehaviorRopeDefinitionRegistry.DefaultDefinition.SolverBudget : budget;
    }

    private static int2 ShortestCardinalCorrection(int2 correction, int maxLength)
    {
        if (correction.x > maxLength)
        {
            correction.x -= maxLength;
        }
        else if (correction.x < -maxLength)
        {
            correction.x += maxLength;
        }
        else
        {
            correction.x = 0;
        }

        if (correction.y > maxLength)
        {
            correction.y -= maxLength;
        }
        else if (correction.y < -maxLength)
        {
            correction.y += maxLength;
        }
        else
        {
            correction.y = 0;
        }

        return correction;
    }
}
