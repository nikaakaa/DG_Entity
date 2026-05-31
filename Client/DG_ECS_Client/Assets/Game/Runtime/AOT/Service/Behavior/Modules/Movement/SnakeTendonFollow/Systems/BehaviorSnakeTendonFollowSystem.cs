using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateAfter(typeof(BehaviorRopeConstraintSystem))]
[UpdateBefore(typeof(BehaviorMovementContributionReducerSystem))]
public partial class BehaviorSnakeTendonFollowSystem : SystemBase
{
    private const int DefaultSolverBudget = 16;
    private const string LogPrefix = "[DEBUG-snake-tendon]";
    private static readonly bool EnableVerboseLogs = false;
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery contributionQuery;
    private EntityQuery edgeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        contributionQuery = GetEntityQuery(typeof(BehaviorMovementContribution));
        edgeQuery = GetEntityQuery(typeof(GraphEdge), typeof(SnakeTendonEdgeTag));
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
        using var inputs = new NativeList<BehaviorSnakeTendonFollowContributionInput>(Allocator.Temp);
        using var endpoints = new NativeList<BehaviorSnakeTendonFollowEndpointSnapshot>(Allocator.Temp);
        using var edges = new NativeList<BehaviorSnakeTendonFollowEdgeSnapshot>(Allocator.Temp);
        CollectInputs(tick, inputs);

        if (inputs.Length == 0)
        {
            return;
        }

        CollectEdges(edges, endpoints);

        if (edges.Length == 0)
        {
            return;
        }

        if (EnableVerboseLogs)
        {
            LogCollected(tick, inputs.AsArray(), endpoints.AsArray(), edges.AsArray());
        }

        using var corrections = new NativeList<BehaviorSnakeTendonFollowCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorSnakeTendonFollowTerminalOutput>(Allocator.Temp);
        BehaviorSnakeTendonFollowDecider.Decide(
            inputs.AsArray(),
            endpoints.AsArray(),
            edges.AsArray(),
            tick,
            DefaultSolverBudget,
            corrections,
            terminals);

        if (EnableVerboseLogs || terminals.Length > 0)
        {
            LogDecision(tick, corrections.AsArray(), terminals.AsArray());
        }

        ApplyCorrections(corrections, tick);
        ApplyTerminals(terminals, tick);
    }

    private void CollectInputs(
        uint tick,
        NativeList<BehaviorSnakeTendonFollowContributionInput> inputs)
    {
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
                    || contribution.SourceKind == BehaviorMovementContributionSourceKind.SnakeTendonFollow
                    || math.all(contribution.Direction == int2.zero)
                    || contribution.Strength <= 0)
                {
                    continue;
                }

                inputs.Add(new BehaviorSnakeTendonFollowContributionInput
                {
                    SubjectBody = subjectBody,
                    RequestId = contribution.RequestId,
                    RequestEntity = contribution.SourceRequestEntity,
                    Direction = contribution.Direction,
                    Tick = contribution.Tick,
                    Priority = contribution.Priority,
                    StableSortKey = contribution.StableSortKey
                });
            }
        }
    }

    private void CollectEdges(
        NativeList<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeList<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints)
    {
        using var edgeEntities = edgeQuery.ToEntityArray(Allocator.Temp);
        var movementQuery = new MovementCapabilityQuery(EntityManager);

        for (int i = 0; i < edgeEntities.Length; i++)
        {
            var edgeEntity = edgeEntities[i];

            if (!EntityLifecycle.CanUse(EntityManager, edgeEntity))
            {
                continue;
            }

            var edge = EntityManager.GetComponentData<GraphEdge>(edgeEntity);
            edges.Add(new BehaviorSnakeTendonFollowEdgeSnapshot
            {
                Edge = edgeEntity,
                Leader = edge.A,
                Follower = edge.B
            });
            AddEndpointSnapshot(edge.A, endpoints, movementQuery);
            AddEndpointSnapshot(edge.B, endpoints, movementQuery);
        }
    }

    private void AddEndpointSnapshot(
        Entity endpoint,
        NativeList<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        MovementCapabilityQuery movementQuery)
    {
        if (FindEndpoint(endpoints.AsArray(), endpoint) >= 0)
        {
            return;
        }

        var isAvailable = EntityLifecycle.CanUse(EntityManager, endpoint);
        var hasGrid = isAvailable && EntityManager.HasComponent<GridPosition>(endpoint);
        var body = ResolveRigidBody(endpoint);
        endpoints.Add(new BehaviorSnakeTendonFollowEndpointSnapshot
        {
            Endpoint = endpoint,
            Body = body,
            Cell = hasGrid ? EntityManager.GetComponentData<GridPosition>(endpoint).Value : default,
            IsAvailable = isAvailable ? (byte)1 : (byte)0,
            HasGridPosition = hasGrid ? (byte)1 : (byte)0,
            CanTranslate = movementQuery.CanTranslate(body) ? (byte)1 : (byte)0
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

    private void ApplyCorrections(NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections, uint tick)
    {
        for (int i = 0; i < corrections.Length; i++)
        {
            var correction = corrections[i];

            if (!EntityLifecycle.CanUse(EntityManager, correction.SubjectBody)
                || math.all(correction.Direction == int2.zero))
            {
                if (EnableVerboseLogs)
                {
                    Log("apply correction skipped subject=" + FormatEntity(correction.SubjectBody)
                        + " direction=" + FormatInt2(correction.Direction));
                }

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
                SourceKind = BehaviorMovementContributionSourceKind.SnakeTendonFollow,
                Tick = tick,
                Priority = correction.Priority,
                StableSortKey = correction.StableSortKey
            });
            if (EnableVerboseLogs)
            {
                Log("apply correction tick=" + tick
                    + " subjectBody=" + FormatEntity(correction.SubjectBody)
                    + " request=" + FormatEntity(correction.RequestEntity)
                    + " direction=" + FormatInt2(correction.Direction));
            }

            BehaviorTraceWriter.Append(
                EntityManager,
                correction.RequestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                BehaviorTraceKind.ContributionAdded,
                detail: new FixedString64Bytes("SnakeTendonFollow"),
                targetEntity: correction.SubjectBody,
                cell: correction.Direction);
        }

        using var subjects = contributionQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjects.Length; i++)
        {
            SetGenerated(subjects[i], tick);
        }
    }

    private void ApplyTerminals(NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals, uint tick)
    {
        for (int i = 0; i < terminals.Length; i++)
        {
            var terminal = terminals[i];
            var blocked =
                terminal.Detail == BehaviorSnakeTendonFollowTerminalDetail.EndpointUnavailable
                || terminal.Detail == BehaviorSnakeTendonFollowTerminalDetail.EndpointCannotTranslate;
            Log("apply terminal tick=" + tick
                + " request=" + FormatEntity(terminal.RequestEntity)
                + " related=" + FormatEntity(terminal.RelatedEntity)
                + " direction=" + FormatInt2(terminal.Direction)
                + " detail=" + terminal.Detail
                + " result=" + (blocked ? "Blocked" : "Failed"));
            BehaviorRequestTerminalWriter.TrySet(
                EntityManager,
                terminal.RequestEntity,
                tick,
                BehaviorTraceStage.MovementReducer,
                blocked ? BehaviorTraceKind.Blocked : BehaviorTraceKind.Unresolved,
                blocked ? BehaviorResultClasses.Blocked : BehaviorResultClasses.Failed,
                blocked ? BehaviorResultReasons.ConsequenceBlocked : BehaviorResultReasons.ConsequenceFailed,
                ToFixedString(terminal.Detail),
                terminal.RelatedEntity,
                terminal.Direction);
        }
    }

    private bool HasGenerated(Entity subjectBody, uint tick)
    {
        return EntityManager.HasComponent<BehaviorSnakeTendonFollowGenerated>(subjectBody)
            && EntityManager.GetComponentData<BehaviorSnakeTendonFollowGenerated>(subjectBody).Tick == tick;
    }

    private void SetGenerated(Entity subjectBody, uint tick)
    {
        var generated = new BehaviorSnakeTendonFollowGenerated { Tick = tick };

        if (EntityManager.HasComponent<BehaviorSnakeTendonFollowGenerated>(subjectBody))
        {
            EntityManager.SetComponentData(subjectBody, generated);
            return;
        }

        EntityManager.AddComponentData(subjectBody, generated);
    }

    private uint ReadSimulationTick()
    {
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
    }

    private static int FindEndpoint(NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints, Entity endpoint)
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

    private static FixedString64Bytes ToFixedString(BehaviorSnakeTendonFollowTerminalDetail detail)
    {
        switch (detail)
        {
            case BehaviorSnakeTendonFollowTerminalDetail.EndpointUnavailable:
                return new FixedString64Bytes("SnakeTendonEndpointUnavailable");
            case BehaviorSnakeTendonFollowTerminalDetail.EndpointCannotTranslate:
                return new FixedString64Bytes("SnakeTendonEndpointCannotTranslate");
            case BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection:
                return new FixedString64Bytes("SnakeTendonConflictingCorrection");
            case BehaviorSnakeTendonFollowTerminalDetail.UnstableWithinBudget:
                return new FixedString64Bytes("SnakeTendonUnstableWithinBudget");
            case BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection:
                return new FixedString64Bytes("SnakeTendonInvalidCorrection");
            default:
                return new FixedString64Bytes("SnakeTendonFollow");
        }
    }

    private static void LogCollected(
        uint tick,
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        Log("collect tick=" + tick + " inputs=" + inputs.Length + " endpoints=" + endpoints.Length + " edges=" + edges.Length);

        for (int i = 0; i < inputs.Length; i++)
        {
            var input = inputs[i];
            Log("input[" + i + "] body=" + FormatEntity(input.SubjectBody)
                + " request=" + FormatEntity(input.RequestEntity)
                + " direction=" + FormatInt2(input.Direction)
                + " priority=" + input.Priority
                + " sort=" + input.StableSortKey
                + " leaderEndpoint=" + FormatEntity(FindLeaderEndpointForBody(input.SubjectBody, endpoints, edges)));
        }

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];
            Log("edge[" + i + "] edge=" + FormatEntity(edge.Edge)
                + " leader=" + FormatEntity(edge.Leader)
                + " follower=" + FormatEntity(edge.Follower));
        }

        for (int i = 0; i < endpoints.Length; i++)
        {
            var endpoint = endpoints[i];
            Log("endpoint[" + i + "] endpoint=" + FormatEntity(endpoint.Endpoint)
                + " body=" + FormatEntity(endpoint.Body)
                + " cell=" + FormatInt2(endpoint.Cell)
                + " available=" + endpoint.IsAvailable
                + " hasGrid=" + endpoint.HasGridPosition
                + " canTranslate=" + endpoint.CanTranslate);
        }
    }

    private static void LogDecision(
        uint tick,
        NativeArray<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        NativeArray<BehaviorSnakeTendonFollowTerminalOutput> terminals)
    {
        Log("decision tick=" + tick + " corrections=" + corrections.Length + " terminals=" + terminals.Length);

        for (int i = 0; i < corrections.Length; i++)
        {
            var correction = corrections[i];
            Log("correction[" + i + "] body=" + FormatEntity(correction.SubjectBody)
                + " request=" + FormatEntity(correction.RequestEntity)
                + " direction=" + FormatInt2(correction.Direction));
        }

        for (int i = 0; i < terminals.Length; i++)
        {
            var terminal = terminals[i];
            Log("terminal[" + i + "] request=" + FormatEntity(terminal.RequestEntity)
                + " related=" + FormatEntity(terminal.RelatedEntity)
                + " direction=" + FormatInt2(terminal.Direction)
                + " detail=" + terminal.Detail);
        }
    }

    private static Entity FindLeaderEndpointForBody(
        Entity body,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        for (int i = 0; i < endpoints.Length; i++)
        {
            var endpoint = endpoints[i];

            if (endpoint.Body != body)
            {
                continue;
            }

            for (int j = 0; j < edges.Length; j++)
            {
                if (edges[j].Leader == endpoint.Endpoint)
                {
                    return endpoint.Endpoint;
                }
            }
        }

        return Entity.Null;
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "Entity.Null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + "," + value.y + ")";
    }

    private static void Log(string message)
    {
        Debug.Log(LogPrefix + " " + message);
    }
}

public static class BehaviorSnakeTendonFollowDecider
{
    public static void Decide(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        uint tick,
        int solverBudget,
        NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals)
    {
        corrections.Clear();
        terminals.Clear();

        if (inputs.Length == 0 || edges.Length == 0 || solverBudget <= 0)
        {
            return;
        }

        using var movements = new NativeList<BehaviorSnakeTendonFollowContributionInput>(Allocator.Temp);
        using var activeIndices = new NativeList<int>(Allocator.Temp);
        using var cohesiveInputIndices = new NativeList<int>(Allocator.Temp);
        using var cohesiveComponentEndpoints = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < inputs.Length; i++)
        {
            movements.Add(inputs[i]);
        }

        for (int i = 0; i < inputs.Length; i++)
        {
            if (!ShouldUseCohesiveMovement(inputs[i], endpoints, edges))
            {
                continue;
            }

            cohesiveInputIndices.Add(i);
            AddCohesiveComponentEndpoints(inputs[i], endpoints, edges, cohesiveComponentEndpoints);
            AddCohesiveMovementCandidates(inputs[i], endpoints, edges, movements, corrections, terminals, tick);

            if (terminals.Length > 0)
            {
                corrections.Clear();
                return;
            }
        }

        for (int i = 0; i < inputs.Length; i++)
        {
            if (ContainsIndex(cohesiveInputIndices.AsArray(), i)
                || InputBelongsToCohesiveComponent(inputs[i], endpoints, cohesiveComponentEndpoints.AsArray()))
            {
                continue;
            }

            activeIndices.Add(i);
        }

        if (activeIndices.Length == 0)
        {
            return;
        }

        var stable = false;

        for (int iteration = 0; iteration < solverBudget; iteration++)
        {
            var beforeCorrections = corrections.Length;
            using var candidates = new NativeList<BehaviorSnakeTendonFollowContributionInput>(Allocator.Temp);

            for (int i = 0; i < activeIndices.Length; i++)
            {
                EvaluateActiveMovement(movements[activeIndices[i]], movements.AsArray(), endpoints, edges, candidates, terminals);
            }

            if (terminals.Length > 0)
            {
                corrections.Clear();
                return;
            }

            if (!ReduceCandidates(candidates.AsArray(), movements, corrections, tick, out var conflictTerminal))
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
                movements.Add(new BehaviorSnakeTendonFollowContributionInput
                {
                    SubjectBody = corrections[i].SubjectBody,
                    RequestId = corrections[i].RequestId,
                    RequestEntity = corrections[i].RequestEntity,
                    Direction = corrections[i].Direction,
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
            terminals.Add(new BehaviorSnakeTendonFollowTerminalOutput
            {
                RequestEntity = inputs[0].RequestEntity,
                RelatedEntity = inputs[0].SubjectBody,
                Direction = inputs[0].Direction,
                Detail = BehaviorSnakeTendonFollowTerminalDetail.UnstableWithinBudget
            });
            corrections.Clear();
        }
    }

    private static bool ShouldUseCohesiveMovement(
        BehaviorSnakeTendonFollowContributionInput input,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        if (!TryFindEndpointByBody(endpoints, input.SubjectBody, out var endpoint))
        {
            return false;
        }

        if (!IsLinearAcyclicComponent(endpoint.Endpoint, edges))
        {
            return false;
        }

        return HasIncomingEdge(endpoint.Endpoint, edges)
            || ComponentHasSeparatedEdge(endpoint.Endpoint, endpoints, edges);
    }

    private static bool InputBelongsToCohesiveComponent(
        BehaviorSnakeTendonFollowContributionInput input,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<Entity> cohesiveComponentEndpoints)
    {
        return TryFindEndpointByBody(endpoints, input.SubjectBody, out var inputEndpoint)
            && ContainsEntity(cohesiveComponentEndpoints, inputEndpoint.Endpoint);
    }

    private static void AddCohesiveComponentEndpoints(
        BehaviorSnakeTendonFollowContributionInput input,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeList<Entity> cohesiveComponentEndpoints)
    {
        if (!TryFindEndpointByBody(endpoints, input.SubjectBody, out var inputEndpoint))
        {
            return;
        }

        using var componentEndpoints = new NativeList<Entity>(Allocator.Temp);
        CollectConnectedComponent(inputEndpoint.Endpoint, edges, componentEndpoints);

        for (int i = 0; i < componentEndpoints.Length; i++)
        {
            AddUniqueEntity(cohesiveComponentEndpoints, componentEndpoints[i]);
        }
    }

    private static void AddCohesiveMovementCandidates(
        BehaviorSnakeTendonFollowContributionInput active,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeList<BehaviorSnakeTendonFollowContributionInput> movements,
        NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals,
        uint tick)
    {
        if (!TryFindEndpointByBody(endpoints, active.SubjectBody, out var activeEndpoint))
        {
            return;
        }

        using var componentEndpoints = new NativeList<Entity>(Allocator.Temp);
        CollectConnectedComponent(activeEndpoint.Endpoint, edges, componentEndpoints);

        for (int i = 0; i < componentEndpoints.Length; i++)
        {
            var endpointEntity = componentEndpoints[i];

            if (!TryFindEndpoint(endpoints, endpointEntity, out var endpoint))
            {
                AddTerminal(terminals, active, endpointEntity, BehaviorSnakeTendonFollowTerminalDetail.EndpointUnavailable);
                continue;
            }

            if (!CanEndpointParticipate(endpoint, out var failure))
            {
                AddTerminal(terminals, active, endpoint.Endpoint, failure);
                continue;
            }

            if (CountMovementsForBody(movements.AsArray(), endpoint.Body, out var existingMovement) > 0)
            {
                if (!math.all(existingMovement.Direction == active.Direction))
                {
                    AddTerminal(terminals, active, endpoint.Endpoint, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
                }

                continue;
            }

            if (endpoint.Body == active.SubjectBody)
            {
                movements.Add(active);
                continue;
            }

            if (HasCorrection(corrections.AsArray(), endpoint.Body, active.Direction))
            {
                continue;
            }

            if (TryFindConflictingCorrection(corrections.AsArray(), new BehaviorSnakeTendonFollowContributionInput
                {
                    SubjectBody = endpoint.Body,
                    RequestId = active.RequestId,
                    RequestEntity = active.RequestEntity,
                    Direction = active.Direction,
                    Tick = active.Tick,
                    Priority = active.Priority,
                    StableSortKey = active.StableSortKey
                },
                out _))
            {
                AddTerminal(terminals, active, endpoint.Endpoint, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
                continue;
            }

            corrections.Add(new BehaviorSnakeTendonFollowCorrectionOutput
            {
                SubjectBody = endpoint.Body,
                RequestId = active.RequestId,
                RequestEntity = active.RequestEntity,
                Direction = active.Direction,
                Tick = tick,
                Priority = active.Priority,
                StableSortKey = active.StableSortKey
            });
        }
    }

    private static void EvaluateActiveMovement(
        BehaviorSnakeTendonFollowContributionInput active,
        NativeArray<BehaviorSnakeTendonFollowContributionInput> movements,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeList<BehaviorSnakeTendonFollowContributionInput> candidates,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals)
    {
        if (!TryFindEndpointByBody(endpoints, active.SubjectBody, out var leaderEndpoint))
        {
            return;
        }

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (edge.Leader != leaderEndpoint.Endpoint)
            {
                continue;
            }

            if (!CanEndpointParticipate(leaderEndpoint, out var leaderFailure))
            {
                AddTerminal(terminals, active, leaderEndpoint.Endpoint, leaderFailure);
                continue;
            }

            if (!TryFindEndpoint(endpoints, edge.Follower, out var followerEndpoint))
            {
                AddTerminal(terminals, active, edge.Follower, BehaviorSnakeTendonFollowTerminalDetail.EndpointUnavailable);
                continue;
            }

            if (!CanEndpointParticipate(followerEndpoint, out var followerFailure))
            {
                AddTerminal(terminals, active, followerEndpoint.Endpoint, followerFailure);
                continue;
            }

            var correction = leaderEndpoint.Cell - followerEndpoint.Cell;

            if (math.all(correction == int2.zero))
            {
                continue;
            }

            if (!IsCardinalSingleStep(correction))
            {
                AddTerminal(terminals, active, followerEndpoint.Endpoint, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
                continue;
            }

            if (CountMovementsForBody(movements, followerEndpoint.Body, out var followerMovement) > 0)
            {
                if (!math.all(followerMovement.Direction == correction))
                {
                    AddTerminal(terminals, active, followerEndpoint.Endpoint, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
                }

                continue;
            }

            candidates.Add(new BehaviorSnakeTendonFollowContributionInput
            {
                SubjectBody = followerEndpoint.Body,
                RequestId = active.RequestId,
                RequestEntity = active.RequestEntity,
                Direction = correction,
                Tick = active.Tick,
                Priority = active.Priority,
                StableSortKey = active.StableSortKey
            });
        }
    }

    private static bool ReduceCandidates(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> candidates,
        NativeList<BehaviorSnakeTendonFollowContributionInput> movements,
        NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        uint tick,
        out BehaviorSnakeTendonFollowTerminalOutput conflictTerminal)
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
                conflictTerminal = new BehaviorSnakeTendonFollowTerminalOutput
                {
                    RequestEntity = candidate.RequestEntity,
                    RelatedEntity = candidate.SubjectBody,
                    Direction = conflict.Direction,
                    Detail = BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection
                };
                return false;
            }

            corrections.Add(new BehaviorSnakeTendonFollowCorrectionOutput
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

    private static bool CanEndpointParticipate(
        BehaviorSnakeTendonFollowEndpointSnapshot endpoint,
        out BehaviorSnakeTendonFollowTerminalDetail failure)
    {
        if (endpoint.IsAvailable == 0 || endpoint.HasGridPosition == 0 || endpoint.Body == Entity.Null)
        {
            failure = BehaviorSnakeTendonFollowTerminalDetail.EndpointUnavailable;
            return false;
        }

        if (endpoint.CanTranslate == 0)
        {
            failure = BehaviorSnakeTendonFollowTerminalDetail.EndpointCannotTranslate;
            return false;
        }

        failure = BehaviorSnakeTendonFollowTerminalDetail.None;
        return true;
    }

    private static bool IsCardinalSingleStep(int2 direction)
    {
        return math.abs(direction.x) + math.abs(direction.y) == 1;
    }

    private static int CountMovementsForBody(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> movements,
        Entity body,
        out BehaviorSnakeTendonFollowContributionInput firstMovement)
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

    private static bool HasMovementForBody(NativeArray<BehaviorSnakeTendonFollowContributionInput> movements, Entity body)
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
        NativeArray<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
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

    private static bool TryFindDifferentCandidate(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> candidates,
        int currentIndex,
        out BehaviorSnakeTendonFollowContributionInput conflict)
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
        NativeArray<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        BehaviorSnakeTendonFollowContributionInput candidate,
        out BehaviorSnakeTendonFollowContributionInput conflict)
    {
        for (int i = 0; i < corrections.Length; i++)
        {
            var correction = corrections[i];

            if (correction.SubjectBody == candidate.SubjectBody
                && !math.all(correction.Direction == candidate.Direction))
            {
                conflict = new BehaviorSnakeTendonFollowContributionInput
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

    private static bool TryFindEndpointByBody(
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        Entity body,
        out BehaviorSnakeTendonFollowEndpointSnapshot endpoint)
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
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        Entity entity,
        out BehaviorSnakeTendonFollowEndpointSnapshot endpoint)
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

    private static bool HasIncomingEdge(Entity endpoint, NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i].Follower == endpoint)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsLinearAcyclicComponent(
        Entity root,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        using var componentEndpoints = new NativeList<Entity>(Allocator.Temp);
        CollectConnectedComponent(root, edges, componentEndpoints);

        if (componentEndpoints.Length < 2)
        {
            return false;
        }

        var edgeCount = 0;

        for (int i = 0; i < edges.Length; i++)
        {
            if (ContainsEntity(componentEndpoints.AsArray(), edges[i].Leader)
                && ContainsEntity(componentEndpoints.AsArray(), edges[i].Follower))
            {
                edgeCount++;
            }
        }

        for (int i = 0; i < componentEndpoints.Length; i++)
        {
            var endpoint = componentEndpoints[i];
            var incoming = 0;
            var outgoing = 0;

            for (int j = 0; j < edges.Length; j++)
            {
                if (!ContainsEntity(componentEndpoints.AsArray(), edges[j].Leader)
                    || !ContainsEntity(componentEndpoints.AsArray(), edges[j].Follower))
                {
                    continue;
                }

                if (edges[j].Leader == endpoint)
                {
                    outgoing++;
                }

                if (edges[j].Follower == endpoint)
                {
                    incoming++;
                }
            }

            if (incoming > 1 || outgoing > 1)
            {
                return false;
            }
        }

        return edgeCount == componentEndpoints.Length - 1;
    }

    private static bool ComponentHasSeparatedEdge(
        Entity root,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        using var componentEndpoints = new NativeList<Entity>(Allocator.Temp);
        CollectConnectedComponent(root, edges, componentEndpoints);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!ContainsEntity(componentEndpoints.AsArray(), edge.Leader)
                && !ContainsEntity(componentEndpoints.AsArray(), edge.Follower))
            {
                continue;
            }

            if (!TryFindEndpoint(endpoints, edge.Leader, out var leader)
                || !TryFindEndpoint(endpoints, edge.Follower, out var follower))
            {
                return true;
            }

            if (math.abs(leader.Cell.x - follower.Cell.x) + math.abs(leader.Cell.y - follower.Cell.y) > 1)
            {
                return true;
            }
        }

        return false;
    }

    private static void CollectConnectedComponent(
        Entity root,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeList<Entity> result)
    {
        result.Clear();

        if (root == Entity.Null)
        {
            return;
        }

        result.Add(root);
        var cursor = 0;

        while (cursor < result.Length)
        {
            var current = result[cursor];
            cursor++;

            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i];

                if (edge.Leader == current)
                {
                    AddUniqueEntity(result, edge.Follower);
                }

                if (edge.Follower == current)
                {
                    AddUniqueEntity(result, edge.Leader);
                }
            }
        }
    }

    private static void AddUniqueEntity(NativeList<Entity> entities, Entity entity)
    {
        if (entity != Entity.Null && !ContainsEntity(entities.AsArray(), entity))
        {
            entities.Add(entity);
        }
    }

    private static bool ContainsIndex(NativeArray<int> indices, int index)
    {
        for (int i = 0; i < indices.Length; i++)
        {
            if (indices[i] == index)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsEntity(NativeArray<Entity> entities, Entity entity)
    {
        for (int i = 0; i < entities.Length; i++)
        {
            if (entities[i] == entity)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddTerminal(
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals,
        BehaviorSnakeTendonFollowContributionInput active,
        Entity related,
        BehaviorSnakeTendonFollowTerminalDetail detail)
    {
        terminals.Add(new BehaviorSnakeTendonFollowTerminalOutput
        {
            RequestEntity = active.RequestEntity,
            RelatedEntity = related,
            Direction = active.Direction,
            Detail = detail
        });
    }
}
