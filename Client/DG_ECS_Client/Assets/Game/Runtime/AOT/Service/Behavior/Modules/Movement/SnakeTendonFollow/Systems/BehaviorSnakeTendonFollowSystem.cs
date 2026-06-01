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
    private static readonly bool EnableVerboseLogs = true;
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
        using var inputBodyMembers = new NativeList<BehaviorSnakeTendonFollowBodyMemberSnapshot>(Allocator.Temp);
        using var endpoints = new NativeList<BehaviorSnakeTendonFollowEndpointSnapshot>(Allocator.Temp);
        using var edges = new NativeList<BehaviorSnakeTendonFollowEdgeSnapshot>(Allocator.Temp);
        CollectInputs(tick, inputs);

        if (inputs.Length == 0)
        {
            return;
        }

        CollectInputBodyMembers(inputs.AsArray(), inputBodyMembers);
        CollectEdges(edges, endpoints, inputBodyMembers.AsArray());

        if (edges.Length == 0)
        {
            Log("skip tick=" + tick + " reason=no-snake-tendon-edges inputs=" + inputs.Length);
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

                if (contribution.LinkMode != BehaviorMovementContributionLinkMode.DrivesLinkedMovement)
                {
                    if (EnableVerboseLogs)
                    {
                        Log("skip input tick=" + tick
                            + " body=" + FormatEntity(subjectBody)
                            + " request=" + FormatEntity(contribution.SourceRequestEntity)
                            + " linkMode=" + contribution.LinkMode
                            + " direction=" + FormatInt2(contribution.Direction)
                            + " reason=ContributionDoesNotAffectSnakeTendon");
                    }

                    continue;
                }

                inputs.Add(new BehaviorSnakeTendonFollowContributionInput
                {
                    SubjectBody = subjectBody,
                    RequestId = contribution.RequestId,
                    RequestEntity = contribution.SourceRequestEntity,
                    LinkMode = contribution.LinkMode,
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
        NativeList<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowBodyMemberSnapshot> inputBodyMembers)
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
                EndpointA = edge.A,
                EndpointB = edge.B
            });
            AddEndpointSnapshot(edge.A, endpoints, movementQuery, inputBodyMembers);
            AddEndpointSnapshot(edge.B, endpoints, movementQuery, inputBodyMembers);
        }
    }

    private void CollectInputBodyMembers(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeList<BehaviorSnakeTendonFollowBodyMemberSnapshot> inputBodyMembers)
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            var body = inputs[i].SubjectBody;

            if (body == Entity.Null
                || !EntityLifecycle.CanUse(EntityManager, body)
                || !EntityManager.HasBuffer<BodyMember>(body)
                || ContainsBody(inputBodyMembers.AsArray(), body))
            {
                continue;
            }

            var members = EntityManager.GetBuffer<BodyMember>(body);

            for (int j = 0; j < members.Length; j++)
            {
                inputBodyMembers.Add(new BehaviorSnakeTendonFollowBodyMemberSnapshot
                {
                    Body = body,
                    Member = members[j].Member
                });
            }
        }
    }

    private void AddEndpointSnapshot(
        Entity endpoint,
        NativeList<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        MovementCapabilityQuery movementQuery,
        NativeArray<BehaviorSnakeTendonFollowBodyMemberSnapshot> inputBodyMembers)
    {
        if (FindEndpoint(endpoints.AsArray(), endpoint) >= 0)
        {
            return;
        }

        var isAvailable = EntityLifecycle.CanUse(EntityManager, endpoint);
        var hasGrid = isAvailable && EntityManager.HasComponent<GridPosition>(endpoint);
        var body = ResolveRigidBody(endpoint, inputBodyMembers);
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

    private Entity ResolveRigidBody(Entity endpoint, NativeArray<BehaviorSnakeTendonFollowBodyMemberSnapshot> inputBodyMembers)
    {
        for (int i = 0; i < inputBodyMembers.Length; i++)
        {
            if (inputBodyMembers[i].Member == endpoint)
            {
                return inputBodyMembers[i].Body;
            }
        }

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

    private static bool ContainsBody(
        NativeArray<BehaviorSnakeTendonFollowBodyMemberSnapshot> inputBodyMembers,
        Entity body)
    {
        for (int i = 0; i < inputBodyMembers.Length; i++)
        {
            if (inputBodyMembers[i].Body == body)
            {
                return true;
            }
        }

        return false;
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
                LinkMode = BehaviorMovementContributionLinkMode.DrivesLinkedMovement,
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
                + " linkMode=" + input.LinkMode
                + " direction=" + FormatInt2(input.Direction)
                + " priority=" + input.Priority
                + " sort=" + input.StableSortKey
                + " firstSnakeEndpoint=" + FormatEntity(FindSnakeEndpointForBody(input.SubjectBody, endpoints, edges))
                + " snakeEndpointCount=" + CountSnakeEndpointsForBody(input.SubjectBody, endpoints, edges)
                + " endpointCount=" + CountEndpointsForBody(input.SubjectBody, endpoints));
        }

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];
            Log("edge[" + i + "] edge=" + FormatEntity(edge.Edge)
                + " endpointA=" + FormatEntity(edge.EndpointA)
                + " endpointB=" + FormatEntity(edge.EndpointB));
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

    private static Entity FindSnakeEndpointForBody(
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
                if (edges[j].EndpointA == endpoint.Endpoint || edges[j].EndpointB == endpoint.Endpoint)
                {
                    return endpoint.Endpoint;
                }
            }
        }

        return Entity.Null;
    }

    private static int CountSnakeEndpointsForBody(
        Entity body,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges)
    {
        var count = 0;

        for (int i = 0; i < endpoints.Length; i++)
        {
            var endpoint = endpoints[i];

            if (endpoint.Body != body)
            {
                continue;
            }

            for (int j = 0; j < edges.Length; j++)
            {
                if (edges[j].EndpointA == endpoint.Endpoint || edges[j].EndpointB == endpoint.Endpoint)
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    private static int CountEndpointsForBody(
        Entity body,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints)
    {
        var count = 0;

        for (int i = 0; i < endpoints.Length; i++)
        {
            if (endpoints[i].Body == body)
            {
                count++;
            }
        }

        return count;
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "Entity.Null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + "," + value.y + ")";
    }

    internal static void Log(string message)
    {
        Debug.Log(LogPrefix + " " + message);
    }

    internal static string DebugEntity(Entity entity)
    {
        return FormatEntity(entity);
    }

    internal static string DebugInt2(int2 value)
    {
        return FormatInt2(value);
    }
}

public static class BehaviorSnakeTendonFollowDecider
{
    private struct SnakeBodyEdge
    {
        public Entity Edge;
        public Entity EndpointA;
        public Entity EndpointB;
        public Entity BodyA;
        public Entity BodyB;
        public int2 CellA;
        public int2 CellB;
    }

    private struct SnakeBodyNeighbor
    {
        public Entity Body;
        public Entity Edge;
    }

    private struct SnakeBodyMotion
    {
        public Entity Body;
        public Entity ParentBody;
        public Entity Edge;
        public int2 Direction;
    }

    private struct SnakeBodyReservedCell
    {
        public Entity Body;
        public int2 Cell;
    }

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

        BehaviorSnakeTendonFollowSystem.Log("decider start tick=" + tick
            + " inputs=" + inputs.Length
            + " edges=" + edges.Length
            + " endpoints=" + endpoints.Length
            + " mode=snake-link-trail-propagation");

        using var bodyEdges = new NativeList<SnakeBodyEdge>(Allocator.Temp);
        BuildBodyEdges(edges, endpoints, bodyEdges);

        if (bodyEdges.Length == 0)
        {
            BehaviorSnakeTendonFollowSystem.Log("decider stable tick=" + tick + " reason=no-body-edges");
            return;
        }

        using var adjacency = new NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor>(math.max(1, bodyEdges.Length * 2), Allocator.Temp);
        using var bodiesWithEdges = new NativeHashSet<Entity>(math.max(1, bodyEdges.Length * 2), Allocator.Temp);
        BuildAdjacency(bodyEdges.AsArray(), adjacency, bodiesWithEdges);
        using var componentBodies = new NativeHashSet<Entity>(math.max(1, bodyEdges.Length * 2), Allocator.Temp);
        using var processedComponentBodies = new NativeHashSet<Entity>(math.max(1, bodyEdges.Length * 2), Allocator.Temp);
        using var inputIndicesByBody = new NativeParallelMultiHashMap<Entity, int>(math.max(1, inputs.Length), Allocator.Temp);
        BuildInputIndex(inputs, inputIndicesByBody);

        for (int i = 0; i < inputs.Length; i++)
        {
            if (!CanRootParticipate(inputs[i], bodiesWithEdges, out var rootFailure))
            {
                if (rootFailure != BehaviorSnakeTendonFollowTerminalDetail.None)
                {
                    AddUniqueTerminal(terminals, inputs[i], inputs[i].SubjectBody, rootFailure);
                }

                continue;
            }

            if (processedComponentBodies.Contains(inputs[i].SubjectBody))
            {
                BehaviorSnakeTendonFollowSystem.Log("component skip reason=component-already-processed body="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].SubjectBody)
                    + " request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].RequestEntity)
                    + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(inputs[i].Direction));
                continue;
            }

            using var component = new NativeList<Entity>(Allocator.Temp);
            CollectComponent(inputs[i].SubjectBody, adjacency, componentBodies, component);
            BehaviorSnakeTendonFollowSystem.Log("component root=" + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].SubjectBody)
                + " request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].RequestEntity)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(inputs[i].Direction)
                + " size=" + component.Length);

            if (HasCycle(bodyEdges.AsArray(), component.AsArray()))
            {
                BehaviorSnakeTendonFollowSystem.Log("component terminal reason=cycle-not-supported root="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].SubjectBody)
                    + " request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(inputs[i].RequestEntity));
                AddUniqueTerminal(terminals, inputs[i], inputs[i].SubjectBody, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
                corrections.Clear();
                return;
            }

            if (!ValidateRootConflicts(inputs[i], inputs, inputIndicesByBody, component.AsArray(), terminals))
            {
                corrections.Clear();
                return;
            }

            if (!AddComponentTrailCorrections(
                    inputs[i],
                    inputs,
                    inputIndicesByBody,
                    adjacency,
                    bodyEdges.AsArray(),
                    component.AsArray(),
                    tick,
                    corrections,
                    terminals))
            {
                corrections.Clear();
                return;
            }

            if (terminals.Length > 0)
            {
                corrections.Clear();
                return;
            }

            MarkComponentProcessed(component.AsArray(), processedComponentBodies);
        }
    }

    private static void BuildInputIndex(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody)
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            if (inputs[i].SubjectBody != Entity.Null)
            {
                inputIndicesByBody.Add(inputs[i].SubjectBody, i);
            }
        }
    }

    private static void BuildAdjacency(
        NativeArray<SnakeBodyEdge> bodyEdges,
        NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor> adjacency,
        NativeHashSet<Entity> bodiesWithEdges)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var edge = bodyEdges[i];
            adjacency.Add(edge.BodyA, new SnakeBodyNeighbor { Body = edge.BodyB, Edge = edge.Edge });
            adjacency.Add(edge.BodyB, new SnakeBodyNeighbor { Body = edge.BodyA, Edge = edge.Edge });
            bodiesWithEdges.Add(edge.BodyA);
            bodiesWithEdges.Add(edge.BodyB);
        }
    }

    private static void BuildBodyEdges(
        NativeArray<BehaviorSnakeTendonFollowEdgeSnapshot> edges,
        NativeArray<BehaviorSnakeTendonFollowEndpointSnapshot> endpoints,
        NativeList<SnakeBodyEdge> bodyEdges)
    {
        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!TryFindEndpoint(endpoints, edge.EndpointA, out var endpointA))
            {
                BehaviorSnakeTendonFollowSystem.Log("body-edge terminal reason=missing-endpoint-a edge="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.Edge)
                    + " endpoint=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.EndpointA));
                continue;
            }

            if (!TryFindEndpoint(endpoints, edge.EndpointB, out var endpointB))
            {
                BehaviorSnakeTendonFollowSystem.Log("body-edge terminal reason=missing-endpoint-b edge="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.Edge)
                    + " endpoint=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.EndpointB));
                continue;
            }

            if (!CanEndpointParticipate(endpointA, out var failureA))
            {
                BehaviorSnakeTendonFollowSystem.Log("body-edge terminal reason=" + failureA
                    + " endpoint=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Endpoint)
                    + " body=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Body));
                continue;
            }

            if (!CanEndpointParticipate(endpointB, out var failureB))
            {
                BehaviorSnakeTendonFollowSystem.Log("body-edge terminal reason=" + failureB
                    + " endpoint=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointB.Endpoint)
                    + " body=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointB.Body));
                continue;
            }

            if (endpointA.Body == endpointB.Body)
            {
                BehaviorSnakeTendonFollowSystem.Log("body-edge ignored reason=same-body edge="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.Edge)
                    + " endpointA=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Endpoint)
                    + " endpointB=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointB.Endpoint)
                    + " body=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Body));
                continue;
            }

            bodyEdges.Add(new SnakeBodyEdge
            {
                Edge = edge.Edge,
                EndpointA = endpointA.Endpoint,
                EndpointB = endpointB.Endpoint,
                BodyA = endpointA.Body,
                BodyB = endpointB.Body,
                CellA = endpointA.Cell,
                CellB = endpointB.Cell
            });
            BehaviorSnakeTendonFollowSystem.Log("body-edge edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.Edge)
                + " endpointA=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Endpoint)
                + " bodyA=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointA.Body)
                + " cellA=" + BehaviorSnakeTendonFollowSystem.DebugInt2(endpointA.Cell)
                + " endpointB=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointB.Endpoint)
                + " bodyB=" + BehaviorSnakeTendonFollowSystem.DebugEntity(endpointB.Body)
                + " cellB=" + BehaviorSnakeTendonFollowSystem.DebugInt2(endpointB.Cell));
        }
    }

    private static bool CanRootParticipate(
        BehaviorSnakeTendonFollowContributionInput input,
        NativeHashSet<Entity> bodiesWithEdges,
        out BehaviorSnakeTendonFollowTerminalDetail failure)
    {
        failure = BehaviorSnakeTendonFollowTerminalDetail.None;

        if (input.SubjectBody == Entity.Null || math.all(input.Direction == int2.zero))
        {
            return false;
        }

        if (!IsCardinalSingleStep(input.Direction))
        {
            failure = BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection;
            return false;
        }

        var participates = bodiesWithEdges.Contains(input.SubjectBody);

        if (!participates)
        {
            BehaviorSnakeTendonFollowSystem.Log("component skip reason=root-not-in-snake-link body="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(input.SubjectBody)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(input.Direction));
        }

        return participates;
    }

    private static void CollectComponent(
        Entity rootBody,
        NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor> adjacency,
        NativeHashSet<Entity> componentBodies,
        NativeList<Entity> component)
    {
        using var queue = new NativeList<Entity>(Allocator.Temp);
        componentBodies.Clear();
        component.Add(rootBody);
        queue.Add(rootBody);
        componentBodies.Add(rootBody);

        for (int index = 0; index < queue.Length; index++)
        {
            var body = queue[index];
            var neighbors = adjacency.GetValuesForKey(body);

            while (neighbors.MoveNext())
            {
                var next = neighbors.Current.Body;

                if (next == Entity.Null || componentBodies.Contains(next))
                {
                    continue;
                }

                component.Add(next);
                queue.Add(next);
                componentBodies.Add(next);
            }
        }
    }

    private static void MarkComponentProcessed(
        NativeArray<Entity> component,
        NativeHashSet<Entity> processedComponentBodies)
    {
        for (int i = 0; i < component.Length; i++)
        {
            processedComponentBodies.Add(component[i]);
        }
    }

    private static bool ValidateRootConflicts(
        BehaviorSnakeTendonFollowContributionInput root,
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeArray<Entity> component,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals)
    {
        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];
            var inputIndices = inputIndicesByBody.GetValuesForKey(body);

            while (inputIndices.MoveNext())
            {
                var input = inputs[inputIndices.Current];

                if (math.all(input.Direction == root.Direction) && AreSameRequest(input.RequestId, root.RequestId))
                {
                    continue;
                }

                BehaviorSnakeTendonFollowSystem.Log("component conflict rootBody="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(root.SubjectBody)
                    + " rootRequest=" + BehaviorSnakeTendonFollowSystem.DebugEntity(root.RequestEntity)
                    + " rootDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(root.Direction)
                    + " otherBody=" + BehaviorSnakeTendonFollowSystem.DebugEntity(input.SubjectBody)
                    + " otherRequest=" + BehaviorSnakeTendonFollowSystem.DebugEntity(input.RequestEntity)
                    + " otherDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(input.Direction));
                AddUniqueTerminal(terminals, root, input.SubjectBody, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
                AddUniqueTerminal(terminals, input, input.SubjectBody, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
                return false;
            }
        }

        return true;
    }

    private static bool AddComponentTrailCorrections(
        BehaviorSnakeTendonFollowContributionInput root,
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor> adjacency,
        NativeArray<SnakeBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        uint tick,
        NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals)
    {
        using var assignedBodies = new NativeHashSet<Entity>(math.max(1, component.Length), Allocator.Temp);
        using var motions = new NativeList<SnakeBodyMotion>(Allocator.Temp);
        using var reservedCells = new NativeList<SnakeBodyReservedCell>(Allocator.Temp);
        assignedBodies.Add(root.SubjectBody);
        if (!TryGetComponentBodyCell(root.SubjectBody, bodyEdges, out var rootCell))
        {
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
            return false;
        }

        reservedCells.Add(new SnakeBodyReservedCell
        {
            Body = root.SubjectBody,
            Cell = rootCell + root.Direction
        });
        motions.Add(new SnakeBodyMotion
        {
            Body = root.SubjectBody,
            ParentBody = Entity.Null,
            Edge = Entity.Null,
            Direction = root.Direction
        });

        for (int motionIndex = 0; motionIndex < motions.Length; motionIndex++)
        {
            var motion = motions[motionIndex];
            TrySelectTrailNeighbor(motion, adjacency, bodyEdges, assignedBodies, reservedCells.AsArray(), out var trailBody, out var trailDirection);
            var neighbors = adjacency.GetValuesForKey(motion.Body);

            while (neighbors.MoveNext())
            {
                var neighbor = neighbors.Current;

                if (neighbor.Body == Entity.Null
                    || assignedBodies.Contains(neighbor.Body)
                    || !Contains(component, neighbor.Body))
                {
                    continue;
                }

                var direction = neighbor.Body == trailBody
                    ? trailDirection
                    : motion.Direction;
                var reason = neighbor.Body == trailBody ? "trail-old-cell" : "carry-parent-direction";

                if (!TryGetEdgeCells(bodyEdges, motion.Body, neighbor.Body, neighbor.Edge, out _, out var childCell))
                {
                    BehaviorSnakeTendonFollowSystem.Log("component terminal reason=missing-edge-cell parent="
                        + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                        + " edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
                    return false;
                }

                var finalCell = childCell + direction;
                if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out var reservedOwner))
                {
                    if (neighbor.Body == trailBody && !math.all(direction == motion.Direction))
                    {
                        var carryFinalCell = childCell + motion.Direction;

                        if (!TryFindReservedCellOwner(reservedCells.AsArray(), carryFinalCell, neighbor.Body, out _))
                        {
                            BehaviorSnakeTendonFollowSystem.Log("component trail fallback reason=target-cell-reserved body="
                                + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                                + " reservedBy=" + BehaviorSnakeTendonFollowSystem.DebugEntity(reservedOwner)
                                + " trailDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                                + " carryDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(motion.Direction)
                                + " cell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(finalCell));
                            direction = motion.Direction;
                            reason = "carry-parent-direction";
                            finalCell = carryFinalCell;
                        }
                    }

                    if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out reservedOwner))
                    {
                        BehaviorSnakeTendonFollowSystem.Log("component terminal reason=target-cell-reserved body="
                            + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                            + " reservedBy=" + BehaviorSnakeTendonFollowSystem.DebugEntity(reservedOwner)
                            + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                            + " cell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(finalCell));
                        AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
                        return false;
                    }
                }

                if (!IsCardinalSingleStep(direction))
                {
                    BehaviorSnakeTendonFollowSystem.Log("component terminal reason=invalid-child-direction parent="
                        + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                        + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                        + " edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorSnakeTendonFollowTerminalDetail.InvalidCorrection);
                    return false;
                }

                if (!AddTrailMotion(
                        root,
                        inputs,
                        inputIndicesByBody,
                        corrections,
                        terminals,
                        motions,
                        assignedBodies,
                        motion.Body,
                        neighbor,
                        direction,
                        reason,
                        tick,
                        reservedCells,
                        finalCell))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AddTrailMotion(
        BehaviorSnakeTendonFollowContributionInput root,
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeList<BehaviorSnakeTendonFollowCorrectionOutput> corrections,
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals,
        NativeList<SnakeBodyMotion> motions,
        NativeHashSet<Entity> assignedBodies,
        Entity parentBody,
        SnakeBodyNeighbor neighbor,
        int2 direction,
        string reason,
        uint tick,
        NativeList<SnakeBodyReservedCell> reservedCells,
        int2 finalCell)
    {
        if (TryFindInputForBody(inputs, inputIndicesByBody, neighbor.Body, out var existingInput))
        {
            if (AreSameRequest(existingInput.RequestId, root.RequestId)
                && math.all(existingInput.Direction == direction))
            {
                BehaviorSnakeTendonFollowSystem.Log("component motion existing-input body="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                    + " parent=" + BehaviorSnakeTendonFollowSystem.DebugEntity(parentBody)
                    + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                    + " reason=" + reason);
                assignedBodies.Add(neighbor.Body);
                motions.Add(new SnakeBodyMotion
                {
                    Body = neighbor.Body,
                    ParentBody = parentBody,
                    Edge = neighbor.Edge,
                    Direction = direction
                });
                AddReservedCell(reservedCells, neighbor.Body, finalCell);
                return true;
            }

            BehaviorSnakeTendonFollowSystem.Log("component conflict body="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                + " expectedDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                + " existingDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(existingInput.Direction)
                + " reason=" + reason);
            AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
            AddUniqueTerminal(terminals, existingInput, neighbor.Body, BehaviorSnakeTendonFollowTerminalDetail.ConflictingCorrection);
            return false;
        }

        if (HasCorrection(corrections.AsArray(), neighbor.Body, direction))
        {
            BehaviorSnakeTendonFollowSystem.Log("component motion existing-correction body="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                + " parent=" + BehaviorSnakeTendonFollowSystem.DebugEntity(parentBody)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
                + " reason=" + reason);
            assignedBodies.Add(neighbor.Body);
            motions.Add(new SnakeBodyMotion
            {
                Body = neighbor.Body,
                ParentBody = parentBody,
                Edge = neighbor.Edge,
                Direction = direction
            });
            AddReservedCell(reservedCells, neighbor.Body, finalCell);
            return true;
        }

        BehaviorSnakeTendonFollowSystem.Log("component add correction body="
            + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
            + " parent=" + BehaviorSnakeTendonFollowSystem.DebugEntity(parentBody)
            + " edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Edge)
            + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(direction)
            + " request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(root.RequestEntity)
            + " reason=" + reason);
        corrections.Add(new BehaviorSnakeTendonFollowCorrectionOutput
        {
            SubjectBody = neighbor.Body,
            RequestId = root.RequestId,
            RequestEntity = root.RequestEntity,
            LinkMode = root.LinkMode,
            Direction = direction,
            Tick = tick,
            Priority = root.Priority,
            StableSortKey = root.StableSortKey
        });
        assignedBodies.Add(neighbor.Body);
        motions.Add(new SnakeBodyMotion
        {
            Body = neighbor.Body,
            ParentBody = parentBody,
            Edge = neighbor.Edge,
            Direction = direction
        });
        AddReservedCell(reservedCells, neighbor.Body, finalCell);
        return true;
    }

    private static bool TrySelectTrailNeighbor(
        SnakeBodyMotion motion,
        NativeParallelMultiHashMap<Entity, SnakeBodyNeighbor> adjacency,
        NativeArray<SnakeBodyEdge> bodyEdges,
        NativeHashSet<Entity> assignedBodies,
        NativeArray<SnakeBodyReservedCell> reservedCells,
        out Entity trailBody,
        out int2 trailDirection)
    {
        trailBody = Entity.Null;
        trailDirection = int2.zero;
        var totalUnassigned = 0;
        var trailCandidates = 0;
        var soleTrailBody = Entity.Null;
        var soleTrailDirection = int2.zero;
        var preferredTrailBody = Entity.Null;
        var preferredTrailDirection = int2.zero;
        var neighbors = adjacency.GetValuesForKey(motion.Body);

        while (neighbors.MoveNext())
        {
            var neighbor = neighbors.Current;

            if (neighbor.Body == Entity.Null || assignedBodies.Contains(neighbor.Body))
            {
                continue;
            }

            totalUnassigned++;

            if (!TryGetEdgeCells(bodyEdges, motion.Body, neighbor.Body, neighbor.Edge, out var parentCell, out var childCell))
            {
                continue;
            }

            if (math.all(parentCell + motion.Direction == childCell))
            {
                BehaviorSnakeTendonFollowSystem.Log("trail candidate excluded reason=parent-enters-child-cell parent="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
                    + " child=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                    + " edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Edge)
                    + " parentCell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(parentCell)
                    + " childCell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(childCell)
                    + " parentDirection=" + BehaviorSnakeTendonFollowSystem.DebugInt2(motion.Direction));
                continue;
            }

            var candidateDirection = parentCell - childCell;

            if (!IsCardinalSingleStep(candidateDirection))
            {
                continue;
            }

            var candidateFinalCell = childCell + candidateDirection;

            if (TryFindReservedCellOwner(reservedCells, candidateFinalCell, neighbor.Body, out var reservedOwner))
            {
                BehaviorSnakeTendonFollowSystem.Log("trail candidate excluded reason=target-cell-reserved parent="
                    + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
                    + " child=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                    + " reservedBy=" + BehaviorSnakeTendonFollowSystem.DebugEntity(reservedOwner)
                    + " cell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(candidateFinalCell));
                continue;
            }

            trailCandidates++;
            soleTrailBody = neighbor.Body;
            soleTrailDirection = candidateDirection;

            if (math.all(childCell == parentCell - motion.Direction))
            {
                preferredTrailBody = neighbor.Body;
                preferredTrailDirection = candidateDirection;
            }

            BehaviorSnakeTendonFollowSystem.Log("trail candidate parent="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
                + " child=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Body)
                + " edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(neighbor.Edge)
                + " parentCell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(parentCell)
                + " childCell=" + BehaviorSnakeTendonFollowSystem.DebugInt2(childCell)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(candidateDirection));
        }

        if (preferredTrailBody != Entity.Null)
        {
            trailBody = preferredTrailBody;
            trailDirection = preferredTrailDirection;
            BehaviorSnakeTendonFollowSystem.Log("trail selected reason=behind-motion body="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(trailBody)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(trailDirection));
            return true;
        }

        if (totalUnassigned == 1 && trailCandidates == 1)
        {
            trailBody = soleTrailBody;
            trailDirection = soleTrailDirection;
            BehaviorSnakeTendonFollowSystem.Log("trail selected reason=single-continuation body="
                + BehaviorSnakeTendonFollowSystem.DebugEntity(trailBody)
                + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(trailDirection));
            return true;
        }

        BehaviorSnakeTendonFollowSystem.Log("trail not selected parent="
            + BehaviorSnakeTendonFollowSystem.DebugEntity(motion.Body)
            + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(motion.Direction)
            + " totalUnassigned=" + totalUnassigned
            + " trailCandidates=" + trailCandidates);
        return false;
    }

    private static bool TryGetComponentBodyCell(Entity body, NativeArray<SnakeBodyEdge> bodyEdges, out int2 cell)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            if (bodyEdges[i].BodyA == body)
            {
                cell = bodyEdges[i].CellA;
                return true;
            }

            if (bodyEdges[i].BodyB == body)
            {
                cell = bodyEdges[i].CellB;
                return true;
            }
        }

        cell = default;
        return false;
    }

    private static void AddReservedCell(
        NativeList<SnakeBodyReservedCell> reservedCells,
        Entity body,
        int2 cell)
    {
        for (int i = 0; i < reservedCells.Length; i++)
        {
            if (reservedCells[i].Body == body)
            {
                reservedCells[i] = new SnakeBodyReservedCell
                {
                    Body = body,
                    Cell = cell
                };
                return;
            }
        }

        reservedCells.Add(new SnakeBodyReservedCell
        {
            Body = body,
            Cell = cell
        });
    }

    private static bool TryFindReservedCellOwner(
        NativeArray<SnakeBodyReservedCell> reservedCells,
        int2 cell,
        Entity ignoredBody,
        out Entity owner)
    {
        for (int i = 0; i < reservedCells.Length; i++)
        {
            if (reservedCells[i].Body != ignoredBody
                && math.all(reservedCells[i].Cell == cell))
            {
                owner = reservedCells[i].Body;
                return true;
            }
        }

        owner = Entity.Null;
        return false;
    }

    private static bool HasCycle(NativeArray<SnakeBodyEdge> bodyEdges, NativeArray<Entity> component)
    {
        var edgeCount = 0;

        for (int i = 0; i < bodyEdges.Length; i++)
        {
            if (Contains(component, bodyEdges[i].BodyA) && Contains(component, bodyEdges[i].BodyB))
            {
                edgeCount++;
            }
        }

        return edgeCount >= component.Length;
    }

    private static bool TryGetEdgeCells(
        NativeArray<SnakeBodyEdge> bodyEdges,
        Entity parentBody,
        Entity childBody,
        Entity edgeEntity,
        out int2 parentCell,
        out int2 childCell)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var edge = bodyEdges[i];

            if (edge.Edge != edgeEntity)
            {
                continue;
            }

            if (edge.BodyA == parentBody && edge.BodyB == childBody)
            {
                parentCell = edge.CellA;
                childCell = edge.CellB;
                return true;
            }

            if (edge.BodyB == parentBody && edge.BodyA == childBody)
            {
                parentCell = edge.CellB;
                childCell = edge.CellA;
                return true;
            }
        }

        parentCell = default;
        childCell = default;
        return false;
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

    private static bool TryFindInputForBody(
        NativeArray<BehaviorSnakeTendonFollowContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        Entity body,
        out BehaviorSnakeTendonFollowContributionInput input)
    {
        input = default;
        var inputIndices = inputIndicesByBody.GetValuesForKey(body);

        if (inputIndices.MoveNext())
        {
            input = inputs[inputIndices.Current];
            return true;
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

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }

    private static bool Contains(NativeArray<Entity> entities, Entity entity)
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

    private static void AddTerminal(
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals,
        BehaviorSnakeTendonFollowContributionInput active,
        Entity related,
        BehaviorSnakeTendonFollowTerminalDetail detail)
    {
        BehaviorSnakeTendonFollowSystem.Log("add terminal request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(active.RequestEntity)
            + " related=" + BehaviorSnakeTendonFollowSystem.DebugEntity(related)
            + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(active.Direction)
            + " detail=" + detail);
        terminals.Add(new BehaviorSnakeTendonFollowTerminalOutput
        {
            RequestEntity = active.RequestEntity,
            RelatedEntity = related,
            Direction = active.Direction,
            Detail = detail
        });
    }

    private static void AddUniqueTerminal(
        NativeList<BehaviorSnakeTendonFollowTerminalOutput> terminals,
        BehaviorSnakeTendonFollowContributionInput active,
        Entity related,
        BehaviorSnakeTendonFollowTerminalDetail detail)
    {
        for (int i = 0; i < terminals.Length; i++)
        {
            if (terminals[i].RequestEntity == active.RequestEntity)
            {
                return;
            }
        }

        AddTerminal(terminals, active, related, detail);
    }
}

[UpdateInGroup(typeof(BehaviorConsequencePlanBuildSystemGroup))]
[UpdateBefore(typeof(BehaviorMovementPlanBuildSystem))]
public partial class BehaviorSnakeTendonDistanceValidationSystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery edgeQuery;
    private EntityQuery outcomeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        edgeQuery = GetEntityQuery(typeof(GraphEdge), typeof(SnakeTendonEdgeTag));
        outcomeQuery = GetEntityQuery(typeof(BehaviorMovementSolveOutcome));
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
        using var edges = edgeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edgeEntity = edges[i];
            var edge = EntityManager.GetComponentData<GraphEdge>(edgeEntity);

            if (!TryResolveEndpoint(edge.A, out var endpointA)
                || !TryResolveEndpoint(edge.B, out var endpointB))
            {
                continue;
            }

            var endpointACanMove = TryGetCanMoveOutcome(endpointA.Body, tick, out var endpointAOutcome);
            var endpointBCanMove = TryGetCanMoveOutcome(endpointB.Body, tick, out var endpointBOutcome);

            if (!endpointACanMove && !endpointBCanMove)
            {
                continue;
            }

            var endpointAFinal = endpointA.Cell + (endpointACanMove ? endpointAOutcome.Direction : int2.zero);
            var endpointBFinal = endpointB.Cell + (endpointBCanMove ? endpointBOutcome.Direction : int2.zero);
            var distance = math.abs(endpointAFinal.x - endpointBFinal.x) + math.abs(endpointAFinal.y - endpointBFinal.y);
            BehaviorSnakeTendonFollowSystem.Log("post-solve distance edge=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edgeEntity)
                + " endpointA=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.A)
                + " endpointB=" + BehaviorSnakeTendonFollowSystem.DebugEntity(edge.B)
                + " endpointAFinal=" + BehaviorSnakeTendonFollowSystem.DebugInt2(endpointAFinal)
                + " endpointBFinal=" + BehaviorSnakeTendonFollowSystem.DebugInt2(endpointBFinal)
                + " distance=" + distance
                + " endpointACanMove=" + (endpointACanMove ? 1 : 0)
                + " endpointBCanMove=" + (endpointBCanMove ? 1 : 0));

            if (distance == 1)
            {
                continue;
            }

            if (endpointACanMove)
            {
                TerminalOutcomeRequest(endpointAOutcome, tick, edgeEntity);
            }

            if (endpointBCanMove && (!endpointACanMove || endpointBOutcome.RepresentativeRequestEntity != endpointAOutcome.RepresentativeRequestEntity))
            {
                TerminalOutcomeRequest(endpointBOutcome, tick, edgeEntity);
            }
        }
    }

    private bool TryResolveEndpoint(Entity endpoint, out BehaviorSnakeTendonDistanceEndpoint endpointState)
    {
        endpointState = default;

        if (!EntityLifecycle.CanUse(EntityManager, endpoint)
            || !EntityManager.HasComponent<GridPosition>(endpoint))
        {
            return false;
        }

        endpointState = new BehaviorSnakeTendonDistanceEndpoint
        {
            Endpoint = endpoint,
            Body = ResolveRigidBody(endpoint),
            Cell = EntityManager.GetComponentData<GridPosition>(endpoint).Value
        };
        return endpointState.Body != Entity.Null;
    }

    private Entity ResolveRigidBody(Entity endpoint)
    {
        if (endpoint != Entity.Null
            && EntityManager.Exists(endpoint)
            && EntityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(endpoint))
        {
            var owner = EntityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(endpoint).Body;

            if (EntityLifecycle.CanUse(EntityManager, owner))
            {
                return owner;
            }
        }

        return endpoint;
    }

    private bool TryGetCanMoveOutcome(Entity body, uint tick, out BehaviorMovementSolveOutcome outcome)
    {
        outcome = default;

        if (!EntityLifecycle.CanUse(EntityManager, body)
            || !EntityManager.HasComponent<BehaviorMovementSolveOutcome>(body))
        {
            return false;
        }

        outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(body);
        return outcome.Tick == tick
            && outcome.Status == BehaviorMovementSolveOutcomeStatus.CanMove
            && EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity);
    }

    private void TerminalOutcomeRequest(BehaviorMovementSolveOutcome outcome, uint tick, Entity related)
    {
        BehaviorSnakeTendonFollowSystem.Log("post-solve terminal request=" + BehaviorSnakeTendonFollowSystem.DebugEntity(outcome.RepresentativeRequestEntity)
            + " body=" + BehaviorSnakeTendonFollowSystem.DebugEntity(outcome.SubjectBody)
            + " related=" + BehaviorSnakeTendonFollowSystem.DebugEntity(related)
            + " direction=" + BehaviorSnakeTendonFollowSystem.DebugInt2(outcome.Direction)
            + " detail=InvalidCorrection");
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            outcome.RepresentativeRequestEntity,
            tick,
            BehaviorTraceStage.MovementSolve,
            BehaviorTraceKind.Unresolved,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.ConsequenceFailed,
            new FixedString64Bytes("SnakeTendonInvalidCorrection"),
            related,
            outcome.Direction);
    }

    private uint ReadSimulationTick()
    {
        if (simulationTickQuery.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(simulationTickQuery.GetSingletonEntity()).Value;
    }

    private struct BehaviorSnakeTendonDistanceEndpoint
    {
        public Entity Endpoint;
        public Entity Body;
        public int2 Cell;
    }
}
