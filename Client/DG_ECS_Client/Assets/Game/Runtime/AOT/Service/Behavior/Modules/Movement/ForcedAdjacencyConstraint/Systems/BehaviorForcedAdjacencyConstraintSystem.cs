using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(BehaviorConsequenceReduceSystemGroup))]
[UpdateAfter(typeof(BehaviorRopeConstraintSystem))]
[UpdateBefore(typeof(BehaviorMovementContributionReducerSystem))]
public partial class BehaviorForcedAdjacencyConstraintSystem : SystemBase
{
    private const int DefaultSolverBudget = 16;
    private const string LogPrefix = "[DEBUG-forced-adjacency]";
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
        edgeQuery = GetEntityQuery(typeof(GraphEdge), typeof(ForcedAdjacencyConstraintEdgeTag));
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
        using var inputs = new NativeList<BehaviorForcedAdjacencyConstraintContributionInput>(Allocator.Temp);
        using var inputBodyMembers = new NativeList<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot>(Allocator.Temp);
        using var endpoints = new NativeList<BehaviorForcedAdjacencyConstraintEndpointSnapshot>(Allocator.Temp);
        using var edges = new NativeList<BehaviorForcedAdjacencyConstraintEdgeSnapshot>(Allocator.Temp);
        CollectInputs(tick, inputs);

        if (inputs.Length == 0)
        {
            return;
        }

        CollectInputBodyMembers(inputs.AsArray(), inputBodyMembers);
        CollectEdges(edges, endpoints, inputBodyMembers.AsArray());

        if (edges.Length == 0)
        {
            Log("skip tick=" + tick + " reason=no-forced-adjacency-edges inputs=" + inputs.Length);
            return;
        }

        if (EnableVerboseLogs)
        {
            LogCollected(tick, inputs.AsArray(), endpoints.AsArray(), edges.AsArray());
        }

        using var corrections = new NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput>(Allocator.Temp);
        using var terminals = new NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput>(Allocator.Temp);
        BehaviorForcedAdjacencyConstraintDecider.Decide(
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
        NativeList<BehaviorForcedAdjacencyConstraintContributionInput> inputs)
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
                    || contribution.SourceKind == BehaviorMovementContributionSourceKind.ForcedAdjacencyConstraint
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
                            + " reason=ContributionDoesNotAffectForcedAdjacency");
                    }

                    continue;
                }

                inputs.Add(new BehaviorForcedAdjacencyConstraintContributionInput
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
        NativeList<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges,
        NativeList<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot> inputBodyMembers)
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
            edges.Add(new BehaviorForcedAdjacencyConstraintEdgeSnapshot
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
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeList<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot> inputBodyMembers)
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
                inputBodyMembers.Add(new BehaviorForcedAdjacencyConstraintBodyMemberSnapshot
                {
                    Body = body,
                    Member = members[j].Member
                });
            }
        }
    }

    private void AddEndpointSnapshot(
        Entity endpoint,
        NativeList<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        MovementCapabilityQuery movementQuery,
        NativeArray<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot> inputBodyMembers)
    {
        if (FindEndpoint(endpoints.AsArray(), endpoint) >= 0)
        {
            return;
        }

        var isAvailable = EntityLifecycle.CanUse(EntityManager, endpoint);
        var hasGrid = isAvailable && EntityManager.HasComponent<GridPosition>(endpoint);
        var body = ResolveRigidBody(endpoint, inputBodyMembers);
        endpoints.Add(new BehaviorForcedAdjacencyConstraintEndpointSnapshot
        {
            Endpoint = endpoint,
            Body = body,
            Cell = hasGrid ? EntityManager.GetComponentData<GridPosition>(endpoint).Value : default,
            IsAvailable = isAvailable ? (byte)1 : (byte)0,
            HasGridPosition = hasGrid ? (byte)1 : (byte)0,
            CanTranslate = movementQuery.CanTranslate(body) ? (byte)1 : (byte)0
        });
    }

    private Entity ResolveRigidBody(Entity endpoint, NativeArray<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot> inputBodyMembers)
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
        NativeArray<BehaviorForcedAdjacencyConstraintBodyMemberSnapshot> inputBodyMembers,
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

    private void ApplyCorrections(NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections, uint tick)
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
                SourceKind = BehaviorMovementContributionSourceKind.ForcedAdjacencyConstraint,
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
                detail: new FixedString64Bytes("ForcedAdjacencyConstraint"),
                targetEntity: correction.SubjectBody,
                cell: correction.Direction);
        }

        using var subjects = contributionQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < subjects.Length; i++)
        {
            SetGenerated(subjects[i], tick);
        }
    }

    private void ApplyTerminals(NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals, uint tick)
    {
        for (int i = 0; i < terminals.Length; i++)
        {
            var terminal = terminals[i];
            var blocked =
                terminal.Detail == BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointUnavailable
                || terminal.Detail == BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointCannotTranslate;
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
        return EntityManager.HasComponent<BehaviorForcedAdjacencyConstraintGenerated>(subjectBody)
            && EntityManager.GetComponentData<BehaviorForcedAdjacencyConstraintGenerated>(subjectBody).Tick == tick;
    }

    private void SetGenerated(Entity subjectBody, uint tick)
    {
        var generated = new BehaviorForcedAdjacencyConstraintGenerated { Tick = tick };

        if (EntityManager.HasComponent<BehaviorForcedAdjacencyConstraintGenerated>(subjectBody))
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

    private static int FindEndpoint(NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints, Entity endpoint)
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

    private static FixedString64Bytes ToFixedString(BehaviorForcedAdjacencyConstraintTerminalDetail detail)
    {
        switch (detail)
        {
            case BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointUnavailable:
                return new FixedString64Bytes("ForcedAdjacencyEndpointUnavailable");
            case BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointCannotTranslate:
                return new FixedString64Bytes("ForcedAdjacencyEndpointCannotTranslate");
            case BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection:
                return new FixedString64Bytes("ForcedAdjacencyConflictingCorrection");
            case BehaviorForcedAdjacencyConstraintTerminalDetail.UnstableWithinBudget:
                return new FixedString64Bytes("ForcedAdjacencyUnstableWithinBudget");
            case BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection:
                return new FixedString64Bytes("ForcedAdjacencyInvalidCorrection");
            default:
                return new FixedString64Bytes("ForcedAdjacencyConstraint");
        }
    }

    private static void LogCollected(
        uint tick,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges)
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
                + " firstConstraintEndpoint=" + FormatEntity(FindConstraintEndpointForBody(input.SubjectBody, endpoints, edges))
                + " constraintEndpointCount=" + CountConstraintEndpointsForBody(input.SubjectBody, endpoints, edges)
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
        NativeArray<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeArray<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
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

    private static Entity FindConstraintEndpointForBody(
        Entity body,
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges)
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

    private static int CountConstraintEndpointsForBody(
        Entity body,
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges)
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
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints)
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

public static class BehaviorForcedAdjacencyConstraintDecider
{
    private struct ConstraintBodyEdge
    {
        public Entity Edge;
        public Entity EndpointA;
        public Entity EndpointB;
        public Entity BodyA;
        public Entity BodyB;
        public int2 CellA;
        public int2 CellB;
    }

    private struct ConstraintBodyNeighbor
    {
        public Entity Body;
        public Entity Edge;
    }

    private struct ConstraintBodyMotion
    {
        public Entity Body;
        public Entity ParentBody;
        public Entity Edge;
        public int2 Direction;
    }

    private struct ConstraintBodyReservedCell
    {
        public Entity Body;
        public int2 Cell;
    }

    private struct ConstraintCycleNode
    {
        public Entity Body;
        public int Degree;
        public byte Removed;
    }

    private struct ConstraintCycleEntry
    {
        public Entity RootBody;
        public Entity EntryBody;
        public Entity Edge;
        public int2 RootCell;
        public int2 EntryCell;
        public byte IsExternal;
    }

    public static void Decide(
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeArray<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges,
        uint tick,
        int solverBudget,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
    {
        corrections.Clear();
        terminals.Clear();

        if (inputs.Length == 0 || edges.Length == 0 || solverBudget <= 0)
        {
            return;
        }

        BehaviorForcedAdjacencyConstraintSystem.Log("decider start tick=" + tick
            + " inputs=" + inputs.Length
            + " edges=" + edges.Length
            + " endpoints=" + endpoints.Length
            + " mode=forced-adjacency-propagation");

        using var bodyEdges = new NativeList<ConstraintBodyEdge>(Allocator.Temp);
        BuildBodyEdges(edges, endpoints, bodyEdges);

        if (bodyEdges.Length == 0)
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("decider stable tick=" + tick + " reason=no-body-edges");
            return;
        }

        using var adjacency = new NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor>(math.max(1, bodyEdges.Length * 2), Allocator.Temp);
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
                if (rootFailure != BehaviorForcedAdjacencyConstraintTerminalDetail.None)
                {
                    AddUniqueTerminal(terminals, inputs[i], inputs[i].SubjectBody, rootFailure);
                }

                continue;
            }

            if (processedComponentBodies.Contains(inputs[i].SubjectBody))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component skip reason=component-already-processed body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(inputs[i].SubjectBody)
                    + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(inputs[i].RequestEntity)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(inputs[i].Direction));
                continue;
            }

            using var component = new NativeList<Entity>(Allocator.Temp);
            CollectComponent(inputs[i].SubjectBody, adjacency, componentBodies, component);
            BehaviorForcedAdjacencyConstraintSystem.Log("component root=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(inputs[i].SubjectBody)
                + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(inputs[i].RequestEntity)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(inputs[i].Direction)
                + " size=" + component.Length);

            var componentHasCycle = HasCycle(bodyEdges.AsArray(), component.AsArray());

            if (!ValidateRootConflicts(inputs[i], inputs, inputIndicesByBody, component.AsArray(), terminals))
            {
                corrections.Clear();
                return;
            }

            var solved = componentHasCycle
                ? AddComponentCycleCorrections(
                    inputs[i],
                    inputs,
                    inputIndicesByBody,
                    adjacency,
                    bodyEdges.AsArray(),
                    component.AsArray(),
                    tick,
                    corrections,
                    terminals)
                : AddComponentPropagationCorrections(
                    inputs[i],
                    inputs,
                    inputIndicesByBody,
                    adjacency,
                    bodyEdges.AsArray(),
                    component.AsArray(),
                    tick,
                    corrections,
                    terminals);

            if (!solved)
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
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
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
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
        NativeHashSet<Entity> bodiesWithEdges)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var edge = bodyEdges[i];
            adjacency.Add(edge.BodyA, new ConstraintBodyNeighbor { Body = edge.BodyB, Edge = edge.Edge });
            adjacency.Add(edge.BodyB, new ConstraintBodyNeighbor { Body = edge.BodyA, Edge = edge.Edge });
            bodiesWithEdges.Add(edge.BodyA);
            bodiesWithEdges.Add(edge.BodyB);
        }
    }

    private static void BuildBodyEdges(
        NativeArray<BehaviorForcedAdjacencyConstraintEdgeSnapshot> edges,
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        NativeList<ConstraintBodyEdge> bodyEdges)
    {
        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!TryFindEndpoint(endpoints, edge.EndpointA, out var endpointA))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("body-edge terminal reason=missing-endpoint-a edge="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.Edge)
                    + " endpoint=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.EndpointA));
                continue;
            }

            if (!TryFindEndpoint(endpoints, edge.EndpointB, out var endpointB))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("body-edge terminal reason=missing-endpoint-b edge="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.Edge)
                    + " endpoint=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.EndpointB));
                continue;
            }

            if (!CanEndpointParticipate(endpointA, out var failureA))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("body-edge terminal reason=" + failureA
                    + " endpoint=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Endpoint)
                    + " body=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Body));
                continue;
            }

            if (!CanEndpointParticipate(endpointB, out var failureB))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("body-edge terminal reason=" + failureB
                    + " endpoint=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointB.Endpoint)
                    + " body=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointB.Body));
                continue;
            }

            if (endpointA.Body == endpointB.Body)
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("body-edge ignored reason=same-body edge="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.Edge)
                    + " endpointA=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Endpoint)
                    + " endpointB=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointB.Endpoint)
                    + " body=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Body));
                continue;
            }

            bodyEdges.Add(new ConstraintBodyEdge
            {
                Edge = edge.Edge,
                EndpointA = endpointA.Endpoint,
                EndpointB = endpointB.Endpoint,
                BodyA = endpointA.Body,
                BodyB = endpointB.Body,
                CellA = endpointA.Cell,
                CellB = endpointB.Cell
            });
            BehaviorForcedAdjacencyConstraintSystem.Log("body-edge edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.Edge)
                + " endpointA=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Endpoint)
                + " bodyA=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointA.Body)
                + " cellA=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(endpointA.Cell)
                + " endpointB=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointB.Endpoint)
                + " bodyB=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(endpointB.Body)
                + " cellB=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(endpointB.Cell));
        }
    }

    private static bool CanRootParticipate(
        BehaviorForcedAdjacencyConstraintContributionInput input,
        NativeHashSet<Entity> bodiesWithEdges,
        out BehaviorForcedAdjacencyConstraintTerminalDetail failure)
    {
        failure = BehaviorForcedAdjacencyConstraintTerminalDetail.None;

        if (input.SubjectBody == Entity.Null || math.all(input.Direction == int2.zero))
        {
            return false;
        }

        if (!IsCardinalSingleStep(input.Direction))
        {
            failure = BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection;
            return false;
        }

        var participates = bodiesWithEdges.Contains(input.SubjectBody);

        if (!participates)
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component skip reason=root-not-in-forced-adjacency body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(input.SubjectBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(input.Direction));
        }

        return participates;
    }

    private static void CollectComponent(
        Entity rootBody,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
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
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeArray<Entity> component,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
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

                BehaviorForcedAdjacencyConstraintSystem.Log("component conflict rootBody="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                    + " rootRequest=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.RequestEntity)
                    + " rootDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction)
                    + " otherBody=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(input.SubjectBody)
                    + " otherRequest=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(input.RequestEntity)
                    + " otherDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(input.Direction));
                AddUniqueTerminal(terminals, root, input.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
                AddUniqueTerminal(terminals, input, input.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
                return false;
            }
        }

        return true;
    }

    private static bool AddComponentPropagationCorrections(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
    {
        using var assignedBodies = new NativeHashSet<Entity>(math.max(1, component.Length), Allocator.Temp);
        using var motions = new NativeList<ConstraintBodyMotion>(Allocator.Temp);
        using var reservedCells = new NativeList<ConstraintBodyReservedCell>(Allocator.Temp);
        assignedBodies.Add(root.SubjectBody);
        if (!TryGetComponentBodyCell(root.SubjectBody, bodyEdges, out var rootCell))
        {
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        reservedCells.Add(new ConstraintBodyReservedCell
        {
            Body = root.SubjectBody,
            Cell = rootCell + root.Direction
        });
        motions.Add(new ConstraintBodyMotion
        {
            Body = root.SubjectBody,
            ParentBody = Entity.Null,
            Edge = Entity.Null,
            Direction = root.Direction
        });

        for (int motionIndex = 0; motionIndex < motions.Length; motionIndex++)
        {
            var motion = motions[motionIndex];
            TrySelectOldCellNeighbor(motion, adjacency, bodyEdges, assignedBodies, reservedCells.AsArray(), out var oldCellBody, out var oldCellDirection);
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

                var direction = neighbor.Body == oldCellBody
                    ? oldCellDirection
                    : motion.Direction;
                var reason = neighbor.Body == oldCellBody ? "old-cell-transfer" : "carry-parent-direction";

                if (!TryGetEdgeCells(bodyEdges, motion.Body, neighbor.Body, neighbor.Edge, out _, out var childCell))
                {
                    BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=missing-edge-cell parent="
                        + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                        + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                    return false;
                }

                var finalCell = childCell + direction;
                if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out var reservedOwner))
                {
                    if (neighbor.Body == oldCellBody && !math.all(direction == motion.Direction))
                    {
                        var carryFinalCell = childCell + motion.Direction;

                        if (!TryFindReservedCellOwner(reservedCells.AsArray(), carryFinalCell, neighbor.Body, out _))
                        {
                            BehaviorForcedAdjacencyConstraintSystem.Log("component old-cell fallback reason=target-cell-reserved body="
                                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                                + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                                + " oldCellDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                                + " carryDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(motion.Direction)
                                + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                            direction = motion.Direction;
                            reason = "carry-parent-direction";
                            finalCell = carryFinalCell;
                        }
                    }

                    if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out reservedOwner))
                    {
                        BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=target-cell-reserved body="
                            + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                            + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                            + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                        AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                        return false;
                    }
                }

                if (!IsCardinalSingleStep(direction))
                {
                    BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=invalid-child-direction parent="
                        + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                        + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                        + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                    return false;
                }

                if (!AddOldCellMotion(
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

    private static bool AddComponentCycleCorrections(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
    {
        using var cycleBodies = new NativeList<Entity>(Allocator.Temp);

        if (!TryExtractSimpleCycleCore(bodyEdges, component, cycleBodies)
            || cycleBodies.Length == 0)
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=unsupported-cycle root="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.RequestEntity));
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        var rootInCycle = Contains(cycleBodies.AsArray(), root.SubjectBody);
        var externalEntry = default(ConstraintCycleEntry);
        var hasDirectEntry = false;
        var tractionEntry = default(ConstraintCycleEntry);
        using var tractionPath = new NativeList<Entity>(Allocator.Temp);

        if (!rootInCycle)
        {
            hasDirectEntry = TryGetDirectCycleEntry(root.SubjectBody, cycleBodies.AsArray(), bodyEdges, out externalEntry);
        }

        if (!rootInCycle
            && !hasDirectEntry
            && !TryGetUniqueTractionCycleEntry(root.SubjectBody, cycleBodies.AsArray(), bodyEdges, component, tractionPath, out tractionEntry))
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=unsupported-cycle root="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.RequestEntity));
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        using var orderedCycle = new NativeList<Entity>(Allocator.Temp);

        if (!TryOrderSimpleCycle(cycleBodies.AsArray(), bodyEdges, orderedCycle))
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=cycle-order-failed root="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody));
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        var shiftRootBody = rootInCycle
            ? root.SubjectBody
            : hasDirectEntry
                ? externalEntry.EntryBody
                : tractionEntry.EntryBody;
        var rootIndex = IndexOf(orderedCycle.AsArray(), shiftRootBody);

        if (rootIndex < 0)
        {
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        using var assignedBodies = new NativeHashSet<Entity>(math.max(1, component.Length), Allocator.Temp);
        using var motions = new NativeList<ConstraintBodyMotion>(Allocator.Temp);
        using var reservedCells = new NativeList<ConstraintBodyReservedCell>(Allocator.Temp);

        if (!rootInCycle && !hasDirectEntry)
        {
            if (!AddTractionPathMotions(
                    root,
                    inputs,
                    inputIndicesByBody,
                    bodyEdges,
                    tractionPath.AsArray(),
                    tick,
                    corrections,
                    terminals,
                    assignedBodies,
                    motions,
                    reservedCells))
            {
                return false;
            }
        }

        var entryDirection = !rootInCycle && !hasDirectEntry && motions.Length > 0
            ? motions[motions.Length - 1].Direction
            : root.Direction;
        var forwardIndex = NextCycleIndex(rootIndex, orderedCycle.Length, 1);
        var backwardIndex = NextCycleIndex(rootIndex, orderedCycle.Length, -1);
        var forwardBody = orderedCycle[forwardIndex];
        var backwardBody = orderedCycle[backwardIndex];

        if (!TryGetComponentBodyCell(shiftRootBody, bodyEdges, out var rootCell)
            || !TryGetComponentBodyCell(forwardBody, bodyEdges, out var forwardCell)
            || !TryGetComponentBodyCell(backwardBody, bodyEdges, out var backwardCell))
        {
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        var step = 0;

        if (math.all(rootCell + entryDirection == forwardCell))
        {
            step = 1;
        }
        else if (math.all(rootCell + entryDirection == backwardCell))
        {
            step = -1;
        }

        if (step == 0)
        {
            if (!rootInCycle)
            {
                if (!hasDirectEntry)
                {
                    BehaviorForcedAdjacencyConstraintSystem.Log("component traction-ring translate root="
                        + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                        + " entry=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(shiftRootBody)
                        + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(entryDirection));
                    return AddRemainingComponentTranslationCorrections(
                        root,
                        inputs,
                        inputIndicesByBody,
                        bodyEdges,
                        component,
                        entryDirection,
                        tick,
                        corrections,
                        terminals,
                        assignedBodies,
                        motions,
                        reservedCells);
                }

                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=cycle-entry-direction-not-adjacent-old-cell root="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                    + " entry=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(shiftRootBody)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction));
                AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            return AddComponentTranslationCorrections(
                root,
                inputs,
                inputIndicesByBody,
                bodyEdges,
                component,
                tick,
                corrections,
                terminals);
        }

        if (!rootInCycle && hasDirectEntry)
        {
            assignedBodies.Add(root.SubjectBody);
            AddReservedCell(reservedCells, root.SubjectBody, externalEntry.RootCell + root.Direction);
            motions.Add(new ConstraintBodyMotion
            {
                Body = root.SubjectBody,
                ParentBody = Entity.Null,
                Edge = Entity.Null,
                Direction = root.Direction
            });
            BehaviorForcedAdjacencyConstraintSystem.Log("component cycle-entry-root body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                + " entry=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(shiftRootBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction)
                + " finalCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(externalEntry.RootCell + root.Direction));
        }
        for (int i = 0; i < orderedCycle.Length; i++)
        {
            var body = orderedCycle[i];
            var nextBody = orderedCycle[NextCycleIndex(i, orderedCycle.Length, step)];

            if (!TryGetComponentBodyCell(body, bodyEdges, out var bodyCell)
                || !TryGetComponentBodyCell(nextBody, bodyEdges, out var nextCell))
            {
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            var direction = nextCell - bodyCell;

            if (!IsCardinalSingleStep(direction))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=invalid-cycle-direction body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                    + " next=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(nextBody)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction));
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            assignedBodies.Add(body);
            var finalCell = bodyCell + direction;

            if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, body, out var reservedOwner))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=cycle-target-cell-reserved body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                    + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                    + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            AddReservedCell(reservedCells, body, finalCell);
            motions.Add(new ConstraintBodyMotion
            {
                Body = body,
                ParentBody = Entity.Null,
                Edge = Entity.Null,
                Direction = direction
            });

            if ((!rootInCycle || body != root.SubjectBody)
                && !AddAssignedBodyCorrection(root, inputs, inputIndicesByBody, corrections, terminals, body, direction, tick))
            {
                return false;
            }

            BehaviorForcedAdjacencyConstraintSystem.Log("component cycle-core body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                + " next=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(nextBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                + " finalCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
        }

        return PropagateFromAssignedMotions(
            root,
            inputs,
            inputIndicesByBody,
            adjacency,
            bodyEdges,
            component,
            tick,
            corrections,
            terminals,
            assignedBodies,
            motions,
            reservedCells);
    }

    private static bool AddComponentTranslationCorrections(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals)
    {
        if (!IsCardinalSingleStep(root.Direction))
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=invalid-cycle-translation-direction root="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction));
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        using var reservedCells = new NativeList<ConstraintBodyReservedCell>(math.max(1, component.Length), Allocator.Temp);

        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];

            if (!TryGetComponentBodyCell(body, bodyEdges, out var bodyCell))
            {
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            var finalCell = bodyCell + root.Direction;

            if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, body, out var reservedOwner))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=cycle-translation-target-cell-reserved body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                    + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction)
                    + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            AddReservedCell(reservedCells, body, finalCell);
        }

        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];

            if (!TryGetComponentBodyCell(body, bodyEdges, out var bodyCell))
            {
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            if (body != root.SubjectBody
                && !AddAssignedBodyCorrection(root, inputs, inputIndicesByBody, corrections, terminals, body, root.Direction, tick))
            {
                return false;
            }

            BehaviorForcedAdjacencyConstraintSystem.Log("component cycle-translation body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(root.Direction)
                + " finalCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(bodyCell + root.Direction));
        }

        return true;
    }

    private static bool AddRemainingComponentTranslationCorrections(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        int2 direction,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        NativeHashSet<Entity> assignedBodies,
        NativeList<ConstraintBodyMotion> motions,
        NativeList<ConstraintBodyReservedCell> reservedCells)
    {
        if (!IsCardinalSingleStep(direction))
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=invalid-remaining-translation-direction root="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.SubjectBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction));
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];

            if (assignedBodies.Contains(body))
            {
                continue;
            }

            if (!TryGetComponentBodyCell(body, bodyEdges, out var bodyCell))
            {
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            var finalCell = bodyCell + direction;

            if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, body, out var reservedOwner))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=remaining-translation-target-cell-reserved body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                    + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                    + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            AddReservedCell(reservedCells, body, finalCell);
        }

        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];

            if (assignedBodies.Contains(body))
            {
                continue;
            }

            if (!TryGetComponentBodyCell(body, bodyEdges, out var bodyCell))
            {
                AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            if (!AddAssignedBodyCorrection(root, inputs, inputIndicesByBody, corrections, terminals, body, direction, tick))
            {
                return false;
            }

            assignedBodies.Add(body);
            motions.Add(new ConstraintBodyMotion
            {
                Body = body,
                ParentBody = Entity.Null,
                Edge = Entity.Null,
                Direction = direction
            });
            BehaviorForcedAdjacencyConstraintSystem.Log("component remaining-translation body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(body)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                + " finalCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(bodyCell + direction));
        }

        return true;
    }

    private static bool PropagateFromAssignedMotions(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        NativeHashSet<Entity> assignedBodies,
        NativeList<ConstraintBodyMotion> motions,
        NativeList<ConstraintBodyReservedCell> reservedCells)
    {
        for (int motionIndex = 0; motionIndex < motions.Length; motionIndex++)
        {
            var motion = motions[motionIndex];
            TrySelectOldCellNeighbor(motion, adjacency, bodyEdges, assignedBodies, reservedCells.AsArray(), out var oldCellBody, out var oldCellDirection);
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

                var direction = neighbor.Body == oldCellBody
                    ? oldCellDirection
                    : motion.Direction;
                var reason = neighbor.Body == oldCellBody ? "old-cell-transfer" : "carry-parent-direction";

                if (!TryGetEdgeCells(bodyEdges, motion.Body, neighbor.Body, neighbor.Edge, out _, out var childCell))
                {
                    BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=missing-edge-cell parent="
                        + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                        + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                    return false;
                }

                var finalCell = childCell + direction;
                if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out var reservedOwner))
                {
                    if (neighbor.Body == oldCellBody && !math.all(direction == motion.Direction))
                    {
                        var carryFinalCell = childCell + motion.Direction;

                        if (!TryFindReservedCellOwner(reservedCells.AsArray(), carryFinalCell, neighbor.Body, out _))
                        {
                            BehaviorForcedAdjacencyConstraintSystem.Log("component old-cell fallback reason=target-cell-reserved body="
                                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                                + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                                + " oldCellDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                                + " carryDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(motion.Direction)
                                + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                            direction = motion.Direction;
                            reason = "carry-parent-direction";
                            finalCell = carryFinalCell;
                        }
                    }

                    if (TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, neighbor.Body, out reservedOwner))
                    {
                        BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=target-cell-reserved body="
                            + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                            + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                            + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                        AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                        return false;
                    }
                }

                if (!IsCardinalSingleStep(direction))
                {
                    BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=invalid-child-direction parent="
                        + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                        + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                        + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                        + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge));
                    AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                    return false;
                }

                if (!AddOldCellMotion(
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

    private static bool AddAssignedBodyCorrection(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        Entity body,
        int2 direction,
        uint tick)
    {
        if (TryFindInputForBody(inputs, inputIndicesByBody, body, out var existingInput))
        {
            if (AreSameRequest(existingInput.RequestId, root.RequestId)
                && math.all(existingInput.Direction == direction))
            {
                return true;
            }

            AddUniqueTerminal(terminals, root, body, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
            AddUniqueTerminal(terminals, existingInput, body, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
            return false;
        }

        if (HasCorrection(corrections.AsArray(), body, direction))
        {
            return true;
        }

        corrections.Add(new BehaviorForcedAdjacencyConstraintCorrectionOutput
        {
            SubjectBody = body,
            RequestId = root.RequestId,
            RequestEntity = root.RequestEntity,
            LinkMode = root.LinkMode,
            Direction = direction,
            Tick = tick,
            Priority = root.Priority,
            StableSortKey = root.StableSortKey
        });
        return true;
    }

    private static bool AddOldCellMotion(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        NativeList<ConstraintBodyMotion> motions,
        NativeHashSet<Entity> assignedBodies,
        Entity parentBody,
        ConstraintBodyNeighbor neighbor,
        int2 direction,
        string reason,
        uint tick,
        NativeList<ConstraintBodyReservedCell> reservedCells,
        int2 finalCell)
    {
        if (TryFindInputForBody(inputs, inputIndicesByBody, neighbor.Body, out var existingInput))
        {
            if (AreSameRequest(existingInput.RequestId, root.RequestId)
                && math.all(existingInput.Direction == direction))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component motion existing-input body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                    + " parent=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(parentBody)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                    + " reason=" + reason);
                assignedBodies.Add(neighbor.Body);
                motions.Add(new ConstraintBodyMotion
                {
                    Body = neighbor.Body,
                    ParentBody = parentBody,
                    Edge = neighbor.Edge,
                    Direction = direction
                });
                AddReservedCell(reservedCells, neighbor.Body, finalCell);
                return true;
            }

            BehaviorForcedAdjacencyConstraintSystem.Log("component conflict body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                + " expectedDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                + " existingDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(existingInput.Direction)
                + " reason=" + reason);
            AddUniqueTerminal(terminals, root, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
            AddUniqueTerminal(terminals, existingInput, neighbor.Body, BehaviorForcedAdjacencyConstraintTerminalDetail.ConflictingCorrection);
            return false;
        }

        if (HasCorrection(corrections.AsArray(), neighbor.Body, direction))
        {
            BehaviorForcedAdjacencyConstraintSystem.Log("component motion existing-correction body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                + " parent=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(parentBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                + " reason=" + reason);
            assignedBodies.Add(neighbor.Body);
            motions.Add(new ConstraintBodyMotion
            {
                Body = neighbor.Body,
                ParentBody = parentBody,
                Edge = neighbor.Edge,
                Direction = direction
            });
            AddReservedCell(reservedCells, neighbor.Body, finalCell);
            return true;
        }

        BehaviorForcedAdjacencyConstraintSystem.Log("component add correction body="
            + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
            + " parent=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(parentBody)
            + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge)
            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
            + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(root.RequestEntity)
            + " reason=" + reason);
        corrections.Add(new BehaviorForcedAdjacencyConstraintCorrectionOutput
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
        motions.Add(new ConstraintBodyMotion
        {
            Body = neighbor.Body,
            ParentBody = parentBody,
            Edge = neighbor.Edge,
            Direction = direction
        });
        AddReservedCell(reservedCells, neighbor.Body, finalCell);
        return true;
    }

    private static bool TrySelectOldCellNeighbor(
        ConstraintBodyMotion motion,
        NativeParallelMultiHashMap<Entity, ConstraintBodyNeighbor> adjacency,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeHashSet<Entity> assignedBodies,
        NativeArray<ConstraintBodyReservedCell> reservedCells,
        out Entity oldCellBody,
        out int2 oldCellDirection)
    {
        oldCellBody = Entity.Null;
        oldCellDirection = int2.zero;
        var totalUnassigned = 0;
        var oldCellCandidates = 0;
        var soleOldCellBody = Entity.Null;
        var soleOldCellDirection = int2.zero;
        var preferredOldCellBody = Entity.Null;
        var preferredOldCellDirection = int2.zero;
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
                BehaviorForcedAdjacencyConstraintSystem.Log("old-cell candidate excluded reason=parent-enters-child-cell parent="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                    + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                    + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge)
                    + " parentCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(parentCell)
                    + " childCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(childCell)
                    + " parentDirection=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(motion.Direction));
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
                BehaviorForcedAdjacencyConstraintSystem.Log("old-cell candidate excluded reason=target-cell-reserved parent="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                    + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                    + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                    + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(candidateFinalCell));
                continue;
            }

            oldCellCandidates++;
            soleOldCellBody = neighbor.Body;
            soleOldCellDirection = candidateDirection;

            if (math.all(childCell == parentCell - motion.Direction))
            {
                preferredOldCellBody = neighbor.Body;
                preferredOldCellDirection = candidateDirection;
            }

            BehaviorForcedAdjacencyConstraintSystem.Log("old-cell candidate parent="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
                + " child=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Body)
                + " edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(neighbor.Edge)
                + " parentCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(parentCell)
                + " childCell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(childCell)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(candidateDirection));
        }

        if (preferredOldCellBody != Entity.Null)
        {
            oldCellBody = preferredOldCellBody;
            oldCellDirection = preferredOldCellDirection;
            BehaviorForcedAdjacencyConstraintSystem.Log("old-cell selected reason=behind-motion body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(oldCellBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(oldCellDirection));
            return true;
        }

        if (oldCellCandidates == 1)
        {
            oldCellBody = soleOldCellBody;
            oldCellDirection = soleOldCellDirection;
            BehaviorForcedAdjacencyConstraintSystem.Log("old-cell selected reason=single-continuation body="
                + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(oldCellBody)
                + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(oldCellDirection));
            return true;
        }

        BehaviorForcedAdjacencyConstraintSystem.Log("old-cell not selected parent="
            + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(motion.Body)
            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(motion.Direction)
            + " totalUnassigned=" + totalUnassigned
            + " oldCellCandidates=" + oldCellCandidates);
        return false;
    }

    private static bool TryGetComponentBodyCell(Entity body, NativeArray<ConstraintBodyEdge> bodyEdges, out int2 cell)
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
        NativeList<ConstraintBodyReservedCell> reservedCells,
        Entity body,
        int2 cell)
    {
        for (int i = 0; i < reservedCells.Length; i++)
        {
            if (reservedCells[i].Body == body)
            {
                reservedCells[i] = new ConstraintBodyReservedCell
                {
                    Body = body,
                    Cell = cell
                };
                return;
            }
        }

        reservedCells.Add(new ConstraintBodyReservedCell
        {
            Body = body,
            Cell = cell
        });
    }

    private static bool TryFindReservedCellOwner(
        NativeArray<ConstraintBodyReservedCell> reservedCells,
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

    private static bool HasCycle(NativeArray<ConstraintBodyEdge> bodyEdges, NativeArray<Entity> component)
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

    private static bool TryExtractSimpleCycleCore(
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        NativeList<Entity> cycleBodies)
    {
        cycleBodies.Clear();
        var nodes = new NativeList<ConstraintCycleNode>(Allocator.Temp);

        try
        {
            for (int i = 0; i < component.Length; i++)
            {
                nodes.Add(new ConstraintCycleNode
                {
                    Body = component[i],
                    Degree = CountIncidentBodyEdges(bodyEdges, component, component[i]),
                    Removed = 0
                });
            }

            var changed = true;

            while (changed)
            {
                changed = false;

                for (int i = 0; i < nodes.Length; i++)
                {
                    var node = nodes[i];

                    if (node.Removed != 0 || node.Degree > 1)
                    {
                        continue;
                    }

                    node.Removed = 1;
                    nodes[i] = node;
                    changed = true;

                    for (int edgeIndex = 0; edgeIndex < bodyEdges.Length; edgeIndex++)
                    {
                        var edge = bodyEdges[edgeIndex];

                        if (!Contains(component, edge.BodyA) || !Contains(component, edge.BodyB))
                        {
                            continue;
                        }

                        if (edge.BodyA == node.Body)
                        {
                            DecrementCycleNodeDegree(ref nodes, edge.BodyB);
                        }
                        else if (edge.BodyB == node.Body)
                        {
                            DecrementCycleNodeDegree(ref nodes, edge.BodyA);
                        }
                    }
                }
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Removed == 0)
                {
                    cycleBodies.Add(nodes[i].Body);
                }
            }
        }
        finally
        {
            nodes.Dispose();
        }

        if (cycleBodies.Length < 3)
        {
            return false;
        }

        var coreEdgeCount = 0;

        for (int i = 0; i < bodyEdges.Length; i++)
        {
            if (Contains(cycleBodies.AsArray(), bodyEdges[i].BodyA)
                && Contains(cycleBodies.AsArray(), bodyEdges[i].BodyB))
            {
                coreEdgeCount++;
            }
        }

        if (coreEdgeCount != cycleBodies.Length)
        {
            return false;
        }

        for (int i = 0; i < cycleBodies.Length; i++)
        {
            if (CountIncidentBodyEdges(bodyEdges, cycleBodies.AsArray(), cycleBodies[i]) != 2)
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetDirectCycleEntry(
        Entity rootBody,
        NativeArray<Entity> cycleBodies,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        out ConstraintCycleEntry entry)
    {
        entry = default;
        var found = false;

        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var edge = bodyEdges[i];

            if (edge.BodyA == rootBody && Contains(cycleBodies, edge.BodyB))
            {
                if (found)
                {
                    entry = default;
                    return false;
                }

                entry = new ConstraintCycleEntry
                {
                    RootBody = rootBody,
                    EntryBody = edge.BodyB,
                    Edge = edge.Edge,
                    RootCell = edge.CellA,
                    EntryCell = edge.CellB,
                    IsExternal = 1
                };
                found = true;
            }
            else if (edge.BodyB == rootBody && Contains(cycleBodies, edge.BodyA))
            {
                if (found)
                {
                    entry = default;
                    return false;
                }

                entry = new ConstraintCycleEntry
                {
                    RootBody = rootBody,
                    EntryBody = edge.BodyA,
                    Edge = edge.Edge,
                    RootCell = edge.CellB,
                    EntryCell = edge.CellA,
                    IsExternal = 1
                };
                found = true;
            }
        }

        return found && IsCardinalSingleStep(entry.EntryCell - entry.RootCell);
    }

    private static bool TryGetUniqueTractionCycleEntry(
        Entity rootBody,
        NativeArray<Entity> cycleBodies,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> component,
        NativeList<Entity> tractionPath,
        out ConstraintCycleEntry entry)
    {
        entry = default;
        tractionPath.Clear();

        if (Contains(cycleBodies, rootBody))
        {
            return false;
        }

        var previous = Entity.Null;
        var current = rootBody;

        for (int guard = 0; guard < component.Length; guard++)
        {
            if (Contains(tractionPath.AsArray(), current))
            {
                return false;
            }

            tractionPath.Add(current);

            var cycleNeighborCount = 0;
            var nextOutsideCycle = Entity.Null;
            var outsideCycleNextCount = 0;
            var foundEntry = default(ConstraintCycleEntry);

            for (int i = 0; i < bodyEdges.Length; i++)
            {
                var edge = bodyEdges[i];
                var neighbor = Entity.Null;
                var currentCell = int2.zero;
                var neighborCell = int2.zero;

                if (edge.BodyA == current)
                {
                    neighbor = edge.BodyB;
                    currentCell = edge.CellA;
                    neighborCell = edge.CellB;
                }
                else if (edge.BodyB == current)
                {
                    neighbor = edge.BodyA;
                    currentCell = edge.CellB;
                    neighborCell = edge.CellA;
                }

                if (neighbor == Entity.Null || !Contains(component, neighbor))
                {
                    continue;
                }

                if (Contains(cycleBodies, neighbor))
                {
                    cycleNeighborCount++;
                    foundEntry = new ConstraintCycleEntry
                    {
                        RootBody = current,
                        EntryBody = neighbor,
                        Edge = edge.Edge,
                        RootCell = currentCell,
                        EntryCell = neighborCell,
                        IsExternal = 1
                    };
                    continue;
                }

                if (neighbor != previous)
                {
                    outsideCycleNextCount++;
                    nextOutsideCycle = neighbor;
                }
            }

            if (cycleNeighborCount > 0)
            {
                if (cycleNeighborCount != 1
                    || outsideCycleNextCount != 0
                    || tractionPath.Length < 2
                    || !IsCardinalSingleStep(foundEntry.EntryCell - foundEntry.RootCell)
                    || !AllRemainingNonCycleBodiesArePassiveCycleBranches(component, cycleBodies, tractionPath.AsArray(), bodyEdges))
                {
                    return false;
                }

                entry = foundEntry;
                return true;
            }

            if (outsideCycleNextCount != 1)
            {
                return false;
            }

            previous = current;
            current = nextOutsideCycle;
        }

        return false;
    }

    private static bool AllRemainingNonCycleBodiesArePassiveCycleBranches(
        NativeArray<Entity> component,
        NativeArray<Entity> cycleBodies,
        NativeArray<Entity> tractionPath,
        NativeArray<ConstraintBodyEdge> bodyEdges)
    {
        for (int i = 0; i < component.Length; i++)
        {
            var body = component[i];

            if (Contains(cycleBodies, body) || Contains(tractionPath, body))
            {
                continue;
            }

            var passiveCycleNeighborCount = 0;
            var passiveNonCycleNeighborCount = 0;

            for (int edgeIndex = 0; edgeIndex < bodyEdges.Length; edgeIndex++)
            {
                var edge = bodyEdges[edgeIndex];
                var neighbor = Entity.Null;

                if (edge.BodyA == body)
                {
                    neighbor = edge.BodyB;
                }
                else if (edge.BodyB == body)
                {
                    neighbor = edge.BodyA;
                }

                if (neighbor == Entity.Null || !Contains(component, neighbor))
                {
                    continue;
                }

                if (Contains(cycleBodies, neighbor))
                {
                    passiveCycleNeighborCount++;
                }
                else
                {
                    passiveNonCycleNeighborCount++;
                }
            }

            if (passiveCycleNeighborCount > 1
                || (passiveCycleNeighborCount == 0 && passiveNonCycleNeighborCount == 0))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AddTractionPathMotions(
        BehaviorForcedAdjacencyConstraintContributionInput root,
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> tractionPath,
        uint tick,
        NativeList<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        NativeHashSet<Entity> assignedBodies,
        NativeList<ConstraintBodyMotion> motions,
        NativeList<ConstraintBodyReservedCell> reservedCells)
    {
        if (tractionPath.Length == 0
            || tractionPath[0] != root.SubjectBody
            || !TryGetComponentBodyCell(root.SubjectBody, bodyEdges, out var rootCell))
        {
            AddUniqueTerminal(terminals, root, root.SubjectBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
            return false;
        }

        assignedBodies.Add(root.SubjectBody);
        AddReservedCell(reservedCells, root.SubjectBody, rootCell + root.Direction);
        motions.Add(new ConstraintBodyMotion
        {
            Body = root.SubjectBody,
            ParentBody = Entity.Null,
            Edge = Entity.Null,
            Direction = root.Direction
        });

        for (int i = 1; i < tractionPath.Length; i++)
        {
            var parentBody = tractionPath[i - 1];
            var childBody = tractionPath[i];

            if (TryFindInputForBody(inputs, inputIndicesByBody, childBody, out var existingInput))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=traction-path-multiple-root body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(childBody)
                    + " request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(existingInput.RequestEntity));
                AddUniqueTerminal(terminals, root, childBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            if (!TryGetBodyEdge(bodyEdges, parentBody, childBody, out var edge, out var parentCell, out var childCell))
            {
                AddUniqueTerminal(terminals, root, childBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            var parentDirection = motions[motions.Length - 1].Direction;
            var direction = parentDirection;
            var reason = "traction-carry-parent-direction";
            var finalCell = childCell + direction;

            if (!math.all(parentCell + parentDirection == childCell))
            {
                var oldCellDirection = parentCell - childCell;
                var oldCellFinal = childCell + oldCellDirection;

                if (IsCardinalSingleStep(oldCellDirection)
                    && !TryFindReservedCellOwner(reservedCells.AsArray(), oldCellFinal, childBody, out _))
                {
                    direction = oldCellDirection;
                    reason = "traction-old-cell-transfer";
                    finalCell = oldCellFinal;
                }
            }

            var reservedOwner = Entity.Null;

            if (!IsCardinalSingleStep(direction)
                || TryFindReservedCellOwner(reservedCells.AsArray(), finalCell, childBody, out reservedOwner))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("component terminal reason=traction-path-target-cell-reserved body="
                    + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(childBody)
                    + " reservedBy=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(reservedOwner)
                    + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(direction)
                    + " cell=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(finalCell));
                AddUniqueTerminal(terminals, root, childBody, BehaviorForcedAdjacencyConstraintTerminalDetail.InvalidCorrection);
                return false;
            }

            if (!AddOldCellMotion(
                    root,
                    inputs,
                    inputIndicesByBody,
                    corrections,
                    terminals,
                    motions,
                    assignedBodies,
                    parentBody,
                    new ConstraintBodyNeighbor { Body = childBody, Edge = edge.Edge },
                    direction,
                    reason,
                    tick,
                    reservedCells,
                    finalCell))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetBodyEdge(
        NativeArray<ConstraintBodyEdge> bodyEdges,
        Entity left,
        Entity right,
        out ConstraintBodyEdge found,
        out int2 leftCell,
        out int2 rightCell)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var edge = bodyEdges[i];

            if (edge.BodyA == left && edge.BodyB == right)
            {
                found = edge;
                leftCell = edge.CellA;
                rightCell = edge.CellB;
                return true;
            }

            if (edge.BodyB == left && edge.BodyA == right)
            {
                found = edge;
                leftCell = edge.CellB;
                rightCell = edge.CellA;
                return true;
            }
        }

        found = default;
        leftCell = default;
        rightCell = default;
        return false;
    }

    private static bool TryOrderSimpleCycle(
        NativeArray<Entity> cycleBodies,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeList<Entity> orderedCycle)
    {
        orderedCycle.Clear();

        if (cycleBodies.Length < 3)
        {
            return false;
        }

        var start = cycleBodies[0];
        var previous = Entity.Null;
        var current = start;

        for (int i = 0; i < cycleBodies.Length; i++)
        {
            if (Contains(orderedCycle.AsArray(), current))
            {
                return false;
            }

            orderedCycle.Add(current);

            if (i == cycleBodies.Length - 1)
            {
                break;
            }

            if (!TryGetNextCycleBody(current, previous, cycleBodies, bodyEdges, out var next)
                || next == start
                || Contains(orderedCycle.AsArray(), next))
            {
                return false;
            }

            previous = current;
            current = next;
        }

        return orderedCycle.Length == cycleBodies.Length
            && AreCycleNeighbors(orderedCycle[orderedCycle.Length - 1], start, bodyEdges);
    }

    private static bool TryGetNextCycleBody(
        Entity current,
        Entity previous,
        NativeArray<Entity> cycleBodies,
        NativeArray<ConstraintBodyEdge> bodyEdges,
        out Entity next)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            var candidate = Entity.Null;

            if (bodyEdges[i].BodyA == current)
            {
                candidate = bodyEdges[i].BodyB;
            }
            else if (bodyEdges[i].BodyB == current)
            {
                candidate = bodyEdges[i].BodyA;
            }

            if (candidate != Entity.Null
                && candidate != previous
                && Contains(cycleBodies, candidate))
            {
                next = candidate;
                return true;
            }
        }

        next = Entity.Null;
        return false;
    }

    private static bool AreCycleNeighbors(Entity left, Entity right, NativeArray<ConstraintBodyEdge> bodyEdges)
    {
        for (int i = 0; i < bodyEdges.Length; i++)
        {
            if ((bodyEdges[i].BodyA == left && bodyEdges[i].BodyB == right)
                || (bodyEdges[i].BodyA == right && bodyEdges[i].BodyB == left))
            {
                return true;
            }
        }

        return false;
    }

    private static int CountIncidentBodyEdges(
        NativeArray<ConstraintBodyEdge> bodyEdges,
        NativeArray<Entity> bodySet,
        Entity body)
    {
        var count = 0;

        for (int i = 0; i < bodyEdges.Length; i++)
        {
            if (!Contains(bodySet, bodyEdges[i].BodyA) || !Contains(bodySet, bodyEdges[i].BodyB))
            {
                continue;
            }

            if (bodyEdges[i].BodyA == body || bodyEdges[i].BodyB == body)
            {
                count++;
            }
        }

        return count;
    }

    private static void DecrementCycleNodeDegree(ref NativeList<ConstraintCycleNode> nodes, Entity body)
    {
        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];

            if (node.Body != body || node.Removed != 0)
            {
                continue;
            }

            node.Degree--;
            nodes[i] = node;
            return;
        }
    }

    private static int IndexOf(NativeArray<Entity> entities, Entity entity)
    {
        for (int i = 0; i < entities.Length; i++)
        {
            if (entities[i] == entity)
            {
                return i;
            }
        }

        return -1;
    }

    private static int NextCycleIndex(int index, int length, int step)
    {
        return (index + length + step) % length;
    }

    private static bool TryGetEdgeCells(
        NativeArray<ConstraintBodyEdge> bodyEdges,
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
        BehaviorForcedAdjacencyConstraintEndpointSnapshot endpoint,
        out BehaviorForcedAdjacencyConstraintTerminalDetail failure)
    {
        if (endpoint.IsAvailable == 0 || endpoint.HasGridPosition == 0 || endpoint.Body == Entity.Null)
        {
            failure = BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointUnavailable;
            return false;
        }

        if (endpoint.CanTranslate == 0)
        {
            failure = BehaviorForcedAdjacencyConstraintTerminalDetail.EndpointCannotTranslate;
            return false;
        }

        failure = BehaviorForcedAdjacencyConstraintTerminalDetail.None;
        return true;
    }

    private static bool IsCardinalSingleStep(int2 direction)
    {
        return math.abs(direction.x) + math.abs(direction.y) == 1;
    }

    private static bool TryFindInputForBody(
        NativeArray<BehaviorForcedAdjacencyConstraintContributionInput> inputs,
        NativeParallelMultiHashMap<Entity, int> inputIndicesByBody,
        Entity body,
        out BehaviorForcedAdjacencyConstraintContributionInput input)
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
        NativeArray<BehaviorForcedAdjacencyConstraintCorrectionOutput> corrections,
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
        NativeArray<BehaviorForcedAdjacencyConstraintEndpointSnapshot> endpoints,
        Entity entity,
        out BehaviorForcedAdjacencyConstraintEndpointSnapshot endpoint)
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
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        BehaviorForcedAdjacencyConstraintContributionInput active,
        Entity related,
        BehaviorForcedAdjacencyConstraintTerminalDetail detail)
    {
        BehaviorForcedAdjacencyConstraintSystem.Log("add terminal request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(active.RequestEntity)
            + " related=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(related)
            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(active.Direction)
            + " detail=" + detail);
        terminals.Add(new BehaviorForcedAdjacencyConstraintTerminalOutput
        {
            RequestEntity = active.RequestEntity,
            RelatedEntity = related,
            Direction = active.Direction,
            Detail = detail
        });
    }

    private static void AddUniqueTerminal(
        NativeList<BehaviorForcedAdjacencyConstraintTerminalOutput> terminals,
        BehaviorForcedAdjacencyConstraintContributionInput active,
        Entity related,
        BehaviorForcedAdjacencyConstraintTerminalDetail detail)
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
public partial class BehaviorForcedAdjacencyDistanceValidationSystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery simulationTickQuery;
    private EntityQuery edgeQuery;
    private EntityQuery outcomeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        simulationTickQuery = GetEntityQuery(typeof(SimulationTick));
        edgeQuery = GetEntityQuery(typeof(GraphEdge), typeof(ForcedAdjacencyConstraintEdgeTag));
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

            var endpointAHasOutcome = TryGetCurrentOutcome(endpointA.Body, tick, out var endpointAOutcome);
            var endpointBHasOutcome = TryGetCurrentOutcome(endpointB.Body, tick, out var endpointBOutcome);
            var endpointACanMove = IsCanMoveOutcome(endpointAHasOutcome, endpointAOutcome);
            var endpointBCanMove = IsCanMoveOutcome(endpointBHasOutcome, endpointBOutcome);

            if (!endpointACanMove && !endpointBCanMove)
            {
                continue;
            }

            var endpointAFinal = endpointA.Cell + (endpointACanMove ? endpointAOutcome.Direction : int2.zero);
            var endpointBFinal = endpointB.Cell + (endpointBCanMove ? endpointBOutcome.Direction : int2.zero);
            var distance = math.abs(endpointAFinal.x - endpointBFinal.x) + math.abs(endpointAFinal.y - endpointBFinal.y);
            BehaviorForcedAdjacencyConstraintSystem.Log("post-solve distance edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edgeEntity)
                + " endpointA=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.A)
                + " endpointB=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edge.B)
                + " endpointAFinal=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(endpointAFinal)
                + " endpointBFinal=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(endpointBFinal)
                + " distance=" + distance
                + " endpointACanMove=" + (endpointACanMove ? 1 : 0)
                + " endpointBCanMove=" + (endpointBCanMove ? 1 : 0));

            if (distance == 1)
            {
                continue;
            }

            if (ShouldDeferToPushableOutcome(endpointAHasOutcome, endpointAOutcome, endpointBHasOutcome, endpointBOutcome))
            {
                BehaviorForcedAdjacencyConstraintSystem.Log("post-solve defer to pushable blocker edge=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(edgeEntity)
                    + " endpointAOutcome=" + endpointAOutcome.Status
                    + " endpointBOutcome=" + endpointBOutcome.Status);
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

    private bool TryResolveEndpoint(Entity endpoint, out BehaviorForcedAdjacencyDistanceEndpoint endpointState)
    {
        endpointState = default;

        if (!EntityLifecycle.CanUse(EntityManager, endpoint)
            || !EntityManager.HasComponent<GridPosition>(endpoint))
        {
            return false;
        }

        endpointState = new BehaviorForcedAdjacencyDistanceEndpoint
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

    private bool TryGetCurrentOutcome(Entity body, uint tick, out BehaviorMovementSolveOutcome outcome)
    {
        outcome = default;

        if (!EntityLifecycle.CanUse(EntityManager, body)
            || !EntityManager.HasComponent<BehaviorMovementSolveOutcome>(body))
        {
            return false;
        }

        outcome = EntityManager.GetComponentData<BehaviorMovementSolveOutcome>(body);
        return outcome.Tick == tick
            && EntityLifecycle.CanUse(EntityManager, outcome.RepresentativeRequestEntity)
            && !EntityManager.HasComponent<BehaviorRequestTerminal>(outcome.RepresentativeRequestEntity);
    }

    private static bool IsCanMoveOutcome(bool hasOutcome, BehaviorMovementSolveOutcome outcome)
    {
        return hasOutcome && outcome.Status == BehaviorMovementSolveOutcomeStatus.CanMove;
    }

    private static bool ShouldDeferToPushableOutcome(
        bool endpointAHasOutcome,
        BehaviorMovementSolveOutcome endpointAOutcome,
        bool endpointBHasOutcome,
        BehaviorMovementSolveOutcome endpointBOutcome)
    {
        return IsSameRequestPushableBoundary(endpointAHasOutcome, endpointAOutcome, endpointBHasOutcome, endpointBOutcome)
            || IsSameRequestPushableBoundary(endpointBHasOutcome, endpointBOutcome, endpointAHasOutcome, endpointAOutcome);
    }

    private static bool IsSameRequestPushableBoundary(
        bool canMoveSideHasOutcome,
        BehaviorMovementSolveOutcome canMoveSide,
        bool pushableSideHasOutcome,
        BehaviorMovementSolveOutcome pushableSide)
    {
        return canMoveSideHasOutcome
            && pushableSideHasOutcome
            && canMoveSide.Status == BehaviorMovementSolveOutcomeStatus.CanMove
            && pushableSide.Status == BehaviorMovementSolveOutcomeStatus.BlockedByPushable
            && AreSameRequest(canMoveSide.RepresentativeRequestId, pushableSide.RepresentativeRequestId);
    }

    private static bool AreSameRequest(BehaviorRequestId left, BehaviorRequestId right)
    {
        return left.RuntimeId.Value == right.RuntimeId.Value
            && left.LocalSequence == right.LocalSequence;
    }

    private void TerminalOutcomeRequest(BehaviorMovementSolveOutcome outcome, uint tick, Entity related)
    {
        BehaviorForcedAdjacencyConstraintSystem.Log("post-solve terminal request=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(outcome.RepresentativeRequestEntity)
            + " body=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(outcome.SubjectBody)
            + " related=" + BehaviorForcedAdjacencyConstraintSystem.DebugEntity(related)
            + " direction=" + BehaviorForcedAdjacencyConstraintSystem.DebugInt2(outcome.Direction)
            + " detail=InvalidCorrection");
        BehaviorRequestTerminalWriter.TrySet(
            EntityManager,
            outcome.RepresentativeRequestEntity,
            tick,
            BehaviorTraceStage.MovementSolve,
            BehaviorTraceKind.Unresolved,
            BehaviorResultClasses.Failed,
            BehaviorResultReasons.ConsequenceFailed,
            new FixedString64Bytes("ForcedAdjacencyInvalidCorrection"),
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

    private struct BehaviorForcedAdjacencyDistanceEndpoint
    {
        public Entity Endpoint;
        public Entity Body;
        public int2 Cell;
    }
}
