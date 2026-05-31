using NUnit.Framework;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public sealed class PresentationBodyAnimationTests
{
    private const float Tolerance = 0.0001f;

    private World world;
    private EntityManager entityManager;
    private PresentationMaterializationSystem materializationSystem;
    private PresentationBodyAnimationSystem animationSystem;
    private BehaviorPresentationBodyMotionBridgeSystem bridgeSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("PresentationBodyAnimationTests");
        entityManager = world.EntityManager;
        materializationSystem = world.CreateSystemManaged<PresentationMaterializationSystem>();
        animationSystem = world.CreateSystemManaged<PresentationBodyAnimationSystem>();
        bridgeSystem = world.CreateSystemManaged<BehaviorPresentationBodyMotionBridgeSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void Sampler_TranslateReturnsInterpolatedRootOffset()
    {
        var pose = PresentationBodyMotionSampler.Sample(
            PresentationBodyMotionKind.Translate,
            new float3(0f, 0f, 0f),
            new float3(2f, 0f, 0f),
            new float2(1f, 0f),
            0.5f,
            RuntimeEasingKind.Linear,
            RuntimeEasingMode.In,
            0.25f);

        AssertFloat3(pose.Position, new float3(1f, 0f, 0f));
        AssertFloat4(pose.Rotation.value, quaternion.identity.value);
    }

    [Test]
    public void Sampler_ReboundProbesForwardThenReturnsToOrigin()
    {
        var origin = new float3(3f, 0f, 2f);
        var start = PresentationBodyMotionSampler.Sample(PresentationBodyMotionKind.Rebound, origin, origin, new float2(1f, 0f), 0f, RuntimeEasingKind.Linear, RuntimeEasingMode.In, 0.25f);
        var middle = PresentationBodyMotionSampler.Sample(PresentationBodyMotionKind.Rebound, origin, origin, new float2(1f, 0f), 0.5f, RuntimeEasingKind.Linear, RuntimeEasingMode.In, 0.25f);
        var end = PresentationBodyMotionSampler.Sample(PresentationBodyMotionKind.Rebound, origin, origin, new float2(1f, 0f), 1f, RuntimeEasingKind.Linear, RuntimeEasingMode.In, 0.25f);

        AssertFloat3(start.Position, origin);
        AssertFloat3(middle.Position, new float3(3.25f, 0f, 2f));
        AssertFloat3(end.Position, origin);
    }

    [Test]
    public void Sampler_DurationSecondsDeriveFromCueTickWindow()
    {
        Assert.That(PresentationBodyMotionSampler.CalculateDurationSeconds(10, 16, 0.02f), Is.EqualTo(0.12f).Within(Tolerance));
        Assert.That(PresentationBodyMotionSampler.CalculateDurationSeconds(10, 10, 0.02f), Is.EqualTo(0.02f).Within(Tolerance));
    }

    [Test]
    public void Sampler_ReboundDurationAndDistanceUseConfig()
    {
        var config = RecommendedConfig();
        var duration = PresentationBodyMotionSampler.CalculateReboundDurationSeconds(config);
        var pose = PresentationBodyMotionSampler.Sample(
            PresentationBodyMotionKind.Rebound,
            float3.zero,
            float3.zero,
            new float2(0f, 1f),
            0.5f,
            RuntimeEasingKind.Linear,
            RuntimeEasingMode.In,
            config.ReboundDistanceCells);

        Assert.That(duration, Is.EqualTo(0.10f).Within(Tolerance));
        AssertFloat3(pose.Position, new float3(0f, 0f, 0.25f));
    }

    [Test]
    public void AnimationSystem_TranslateMovesRootAndKeepsMemberLocalOffsets()
    {
        CreateTimingConfig();
        var firstSource = CreateSource(new int2(0, 0), 1);
        var secondSource = CreateSource(new int2(1, 0), 2);
        var firstPresentation = CreatePresentation(firstSource, new int2(0, 0));
        var secondPresentation = CreatePresentation(secondSource, new int2(1, 0));
        CreateTranslateCue(new[] { firstSource, secondSource }, new[] { firstPresentation, secondPresentation }, new int2(1, 0), 1, 7);

        SetTick(7, TickPipelineFlags.Commit);
        SetDelta(0d, 0f);
        animationSystem.Update();

        var root = GetSingleEntity<PresentationBodyAnimationRoot>();
        Assert.That(entityManager.HasComponent<Parent>(firstPresentation), Is.True);
        Assert.That(entityManager.HasComponent<Parent>(secondPresentation), Is.True);
        Assert.That(entityManager.GetComponentData<Parent>(firstPresentation).Value, Is.EqualTo(root));
        Assert.That(entityManager.GetComponentData<Parent>(secondPresentation).Value, Is.EqualTo(root));
        AssertFloat3(entityManager.GetComponentData<LocalTransform>(firstPresentation).Position, new float3(0f, 0f, 0f));
        AssertFloat3(entityManager.GetComponentData<LocalTransform>(secondPresentation).Position, new float3(1f, 0f, 0f));

        SetDelta(0.06d, 0.06f);
        animationSystem.Update();

        Assert.That(Count<PresentationBodyAnimationRoot>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<PresentationBodyAnimationOwnership>(firstPresentation), Is.True);
        AssertFloat3(entityManager.GetComponentData<LocalTransform>(secondPresentation).Position, new float3(1f, 0f, 0f));
        Assert.That(entityManager.HasComponent<LocalToWorld>(root), Is.True);
        AssertFloat3(GetWorldPosition(root), new float3(0.5f, 0f, 0f));
        AssertFloat3(GetWorldPosition(firstPresentation), new float3(0.5f, 0f, 0f));
        AssertFloat3(GetWorldPosition(secondPresentation), new float3(1.5f, 0f, 0f));
    }

    [Test]
    public void AnimationSystem_ReboundReleasesMembersBackToOriginalPose()
    {
        CreateTimingConfig();
        var source = CreateSource(new int2(2, 0), 1);
        var presentation = CreatePresentation(source, new int2(2, 0));
        CreateReboundCue(Entity.Null, new[] { source }, new[] { presentation }, new int2(1, 0), 3);

        SetTick(3, TickPipelineFlags.BehaviorVm);
        SetDelta(0d, 0f);
        animationSystem.Update();
        SetDelta(0.1d, 0.1f);
        animationSystem.Update();

        Assert.That(Count<PresentationBodyAnimationRoot>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<PresentationBodyAnimationOwnership>(presentation), Is.False);
        Assert.That(entityManager.HasComponent<Parent>(presentation), Is.False);
        AssertFloat3(entityManager.GetComponentData<LocalTransform>(presentation).Position, new float3(2f, 0f, 0f));
        Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void Materialization_SkipsOwnedPresentationAndRealignsAfterRelease()
    {
        var prefab = CreatePresentationPrefab();
        CreateCatalog(prefab, Entity.Null);
        var source = CreateSource(new int2(0, 0), 1);
        CreateNodeView(source, new int2(0, 0), 1);
        SetTick(1, TickPipelineFlags.ActiveGameplay);
        materializationSystem.Update();
        var presentation = GetSingleEntity<PresentationNodeState>();
        entityManager.AddComponentData(presentation, new PresentationBodyAnimationOwnership
        {
            Root = entityManager.CreateEntity(),
            LocalOffset = float3.zero,
            OriginalPosition = float3.zero,
            FinalPosition = new float3(4f, 0f, 0f)
        });
        entityManager.SetComponentData(presentation, LocalTransform.FromPosition(new float3(0.5f, 0f, 0f)));
        entityManager.SetComponentData(source, new BehaviorPresentationNodeView
        {
            Source = source,
            GridPosition = new int2(4, 0),
            StableId = 1,
            Tick = 2
        });

        materializationSystem.Update();

        AssertFloat3(entityManager.GetComponentData<LocalTransform>(presentation).Position, new float3(0.5f, 0f, 0f));

        entityManager.RemoveComponent<PresentationBodyAnimationOwnership>(presentation);
        materializationSystem.Update();

        AssertFloat3(entityManager.GetComponentData<LocalTransform>(presentation).Position, new float3(4f, 0f, 0f));
    }

    [Test]
    public void AnimationSystem_DoesNotInferMembersFromBodyMemberBuffer()
    {
        CreateTimingConfig();
        var body = entityManager.CreateEntity();
        var source = CreateSource(new int2(0, 0), 1);
        CreatePresentation(source, new int2(0, 0));
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = source });
        var cue = TransientEventWriter.Create(entityManager, new PresentationBodyMotionCue
        {
            SourceBody = body,
            MotionKind = PresentationBodyMotionKind.Rebound,
            Direction = new int2(1, 0),
            FromOrigin = new int2(0, 0),
            ToOrigin = new int2(0, 0),
            StartTick = 1,
            EndTick = 6
        });
        entityManager.AddBuffer<PresentationBodyMotionMember>(cue);

        SetTick(1, TickPipelineFlags.BehaviorVm);
        animationSystem.Update();

        Assert.That(Count<PresentationBodyAnimationRoot>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<PresentationBodyMotionCueConsumed>(cue), Is.True);
    }

    [Test]
    public void AnimationSystem_DoesNotWriteDomainOrServiceAuthorityFacts()
    {
        CreateTimingConfig();
        var source = CreateSource(new int2(0, 0), 1);
        var presentation = CreatePresentation(source, new int2(0, 0));
        var body = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = source });
        entityManager.AddComponentData(edge, new GraphEdge { A = source, B = body });
        entityManager.AddComponentData(source, new TreeChild { Parent = body, NextSibling = Entity.Null });
        CreateReboundCue(body, new[] { source }, new[] { presentation }, new int2(1, 0), 2, request);
        var beforeBodyMembers = Count<BodyMember>();

        SetTick(2, TickPipelineFlags.BehaviorVm);
        SetDelta(0d, 0f);
        animationSystem.Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(source).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<TreeChild>(source).Parent, Is.EqualTo(body));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(source));
        Assert.That(Count<BodyMember>(), Is.EqualTo(beforeBodyMembers));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
    }

    [Test]
    public void Bridge_CommitedGridDisplacementProjectsTranslateCue()
    {
        CreateTimingConfig();
        var request = CreateCommittedRequest(4, out var first, out var second);
        CreatePresentation(first, new int2(0, 0));
        CreatePresentation(second, new int2(1, 0));

        SetTick(4, TickPipelineFlags.Commit);
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(1));
        var cue = GetSingle<PresentationBodyMotionCue>();
        Assert.That(cue.MotionKind, Is.EqualTo(PresentationBodyMotionKind.Translate));
        Assert.That(cue.SourceRequest, Is.EqualTo(request));
        Assert.That(cue.StartTick, Is.EqualTo(4));
        Assert.That(cue.EndTick, Is.EqualTo(10));
        Assert.That(BufferLength<PresentationBodyMotionMember>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BehaviorPresentationBodyMotionBridgeEmitted>(request), Is.True);
    }

    [Test]
    public void Bridge_CommittedMixedDirectionDisplacementProjectsSeparateTranslateCues()
    {
        CreateTimingConfig();
        var request = CreateCommittedMixedDirectionRequest(9, out var first, out var second, out var third);
        CreatePresentation(first, new int2(0, 0));
        CreatePresentation(second, new int2(-1, 0));
        CreatePresentation(third, new int2(-2, 0));

        SetTick(9, TickPipelineFlags.Commit);
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(2));
        Assert.That(FindCueMemberCount(new int2(0, 1)), Is.EqualTo(1));
        Assert.That(FindCueMemberCount(new int2(1, 0)), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BehaviorPresentationBodyMotionBridgeEmitted>(request), Is.True);
    }

    [Test]
    public void AnimationSystem_CommittedMixedDirectionDisplacementCreatesSeparateRoots()
    {
        CreateTimingConfig();
        CreateCommittedMixedDirectionRequest(9, out var first, out var second, out var third);
        CreatePresentation(first, new int2(0, 0));
        CreatePresentation(second, new int2(-1, 0));
        CreatePresentation(third, new int2(-2, 0));

        SetTick(9, TickPipelineFlags.Commit);
        bridgeSystem.Update();
        SetDelta(0d, 0f);
        animationSystem.Update();

        Assert.That(Count<PresentationBodyAnimationRoot>(), Is.EqualTo(2));
        Assert.That(FindRootMemberCount(new int2(0, 1)), Is.EqualTo(1));
        Assert.That(FindRootMemberCount(new int2(1, 0)), Is.EqualTo(2));
    }

    [Test]
    public void Bridge_TraceDisabledStillProjectsTranslateCue()
    {
        CreateTimingConfig();
        var request = CreateCommittedRequest(8, out var first, out var second);
        CreatePresentation(first, new int2(0, 0));
        CreatePresentation(second, new int2(1, 0));
        var settings = entityManager.CreateEntity();
        entityManager.AddComponentData(settings, new BehaviorTraceSettings { Enabled = 0 });

        SetTick(8, TickPipelineFlags.Commit);
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(1));
        Assert.That(GetSingle<PresentationBodyMotionCue>().MotionKind, Is.EqualTo(PresentationBodyMotionKind.Translate));
        Assert.That(entityManager.HasBuffer<BehaviorTraceRecord>(request), Is.False);
    }

    [Test]
    public void Bridge_BlockedObstacleProjectsReboundCue()
    {
        CreateTimingConfig();
        var body = CreateBlockedBody(BehaviorMovementSolveOutcomeStatus.BlockedByObstacle, 5, out _);

        SetTick(5, TickPipelineFlags.BehaviorVm);
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(1));
        var cue = GetSingle<PresentationBodyMotionCue>();
        Assert.That(cue.MotionKind, Is.EqualTo(PresentationBodyMotionKind.Rebound));
        Assert.That(cue.SourceBody, Is.EqualTo(body));
        Assert.That(cue.EndTick, Is.EqualTo(10));
        Assert.That(BufferLength<PresentationBodyMotionMember>(), Is.EqualTo(1));
    }

    [Test]
    public void Bridge_BlockedPushableProjectsReboundCue()
    {
        CreateTimingConfig();
        var body = CreateBlockedBody(BehaviorMovementSolveOutcomeStatus.BlockedByPushable, 6, out _);

        SetTick(6, TickPipelineFlags.BehaviorVm);
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(1));
        Assert.That(GetSingle<PresentationBodyMotionCue>().SourceBody, Is.EqualTo(body));
    }

    [Test]
    public void Bridge_DoesNotCreateDuplicateCueForSameInput()
    {
        CreateTimingConfig();
        CreateBlockedBody(BehaviorMovementSolveOutcomeStatus.BlockedByObstacle, 7, out _);

        SetTick(7, TickPipelineFlags.BehaviorVm);
        bridgeSystem.Update();
        bridgeSystem.Update();

        Assert.That(Count<PresentationBodyMotionCue>(), Is.EqualTo(1));
    }

    private PresentationBodyAnimationTimingConfig RecommendedConfig()
    {
        return new PresentationBodyAnimationTimingConfig
        {
            SecondsPerTick = 0.02f,
            TranslateDurationTicks = 6,
            ReboundDurationTicks = 5,
            ReboundDistanceCells = 0.25f
        };
    }

    private void CreateTimingConfig()
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, RecommendedConfig());
    }

    private Entity CreatePresentationPrefab()
    {
        var prefab = entityManager.CreateEntity();
        entityManager.AddComponentData(prefab, new Prefab());
        entityManager.AddComponentData(prefab, LocalTransform.Identity);
        return prefab;
    }

    private void CreateCatalog(Entity nodePrefab, Entity relationPrefab)
    {
        var catalog = entityManager.CreateEntity();
        entityManager.AddComponentData(catalog, new PresentationPrefabCatalog
        {
            NodePrefab = nodePrefab,
            RelationPrefab = relationPrefab
        });
    }

    private Entity CreateSource(int2 cell, ulong stableId)
    {
        var source = entityManager.CreateEntity();
        entityManager.AddComponentData(source, new GridPosition { Value = cell });
        entityManager.AddComponentData(source, new GridPresenceTag());
        entityManager.AddComponentData(source, new StableEntityId { Value = stableId });
        return source;
    }

    private Entity CreatePresentation(Entity source, int2 cell)
    {
        var presentation = entityManager.CreateEntity();
        entityManager.AddComponentData(presentation, new PresentationSource { Source = source });
        entityManager.AddComponentData(presentation, new PresentationNodeState
        {
            Source = source,
            GridPosition = cell,
            StableId = entityManager.HasComponent<StableEntityId>(source) ? entityManager.GetComponentData<StableEntityId>(source).Value : 0,
            Tick = 0
        });
        entityManager.AddComponentData(presentation, LocalTransform.FromPosition(new float3(cell.x, 0f, cell.y)));
        entityManager.AddComponentData(presentation, LocalToWorldFromPosition(new float3(cell.x, 0f, cell.y)));
        entityManager.AddComponentData(source, new BehaviorPresentationNodeView
        {
            Source = source,
            GridPosition = cell,
            StableId = entityManager.HasComponent<StableEntityId>(source) ? entityManager.GetComponentData<StableEntityId>(source).Value : 0,
            Tick = 0
        });
        return presentation;
    }

    private void CreateNodeView(Entity source, int2 cell, uint tick)
    {
        entityManager.AddComponentData(source, new BehaviorPresentationNodeView
        {
            Source = source,
            GridPosition = cell,
            StableId = entityManager.GetComponentData<StableEntityId>(source).Value,
            Tick = tick
        });
    }

    private Entity CreateTranslateCue(Entity[] sources, Entity[] presentations, int2 direction, uint startTick, uint endTick)
    {
        var cue = TransientEventWriter.Create(entityManager, new PresentationBodyMotionCue
        {
            MotionKind = PresentationBodyMotionKind.Translate,
            Direction = direction,
            FromOrigin = new int2(0, 0),
            ToOrigin = direction,
            StartTick = startTick,
            EndTick = endTick
        });
        var members = entityManager.AddBuffer<PresentationBodyMotionMember>(cue);

        for (var i = 0; i < sources.Length; i++)
        {
            var fromCell = entityManager.GetComponentData<GridPosition>(sources[i]).Value;
            members.Add(new PresentationBodyMotionMember
            {
                SourceEntity = sources[i],
                PresentationEntity = presentations[i],
                FromCell = fromCell,
                ToCell = fromCell + direction
            });
        }

        return cue;
    }

    private Entity CreateReboundCue(Entity body, Entity[] sources, Entity[] presentations, int2 direction, uint tick, Entity request = default)
    {
        var origin = entityManager.GetComponentData<GridPosition>(sources[0]).Value;
        var cue = TransientEventWriter.Create(entityManager, new PresentationBodyMotionCue
        {
            SourceBody = body,
            SourceRequest = request,
            MotionKind = PresentationBodyMotionKind.Rebound,
            Direction = direction,
            FromOrigin = origin,
            ToOrigin = origin,
            StartTick = tick,
            EndTick = tick + 5
        });
        var members = entityManager.AddBuffer<PresentationBodyMotionMember>(cue);

        for (var i = 0; i < sources.Length; i++)
        {
            var cell = entityManager.GetComponentData<GridPosition>(sources[i]).Value;
            members.Add(new PresentationBodyMotionMember
            {
                SourceEntity = sources[i],
                PresentationEntity = presentations[i],
                FromCell = cell,
                ToCell = cell
            });
        }

        return cue;
    }

    private Entity CreateCommittedRequest(uint tick, out Entity first, out Entity second)
    {
        first = CreateSource(new int2(0, 0), 1);
        second = CreateSource(new int2(1, 0), 2);
        var request = entityManager.CreateEntity();
        var requestId = new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 1 },
            LocalSequence = 2
        };
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = 1
        };
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            CreatedTick = tick
        });
        entityManager.AddComponentData(request, new BehaviorCommitApplied
        {
            PlanId = planId,
            Tick = tick,
            EffectCount = 2
        });
        entityManager.AddBuffer<BehaviorConsequencePlan>(request).Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = requestId,
            PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
            Status = BehaviorConsequencePlanStatus.Applied,
            CreatedTick = tick
        });
        var effects = entityManager.AddBuffer<BehaviorGridDisplacementEffect>(request);
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = first,
            FromCell = new int2(0, 0),
            ToCell = new int2(1, 0)
        });
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = second,
            FromCell = new int2(1, 0),
            ToCell = new int2(2, 0)
        });
        return request;
    }

    private Entity CreateCommittedMixedDirectionRequest(uint tick, out Entity first, out Entity second, out Entity third)
    {
        first = CreateSource(new int2(0, 0), 1);
        second = CreateSource(new int2(-1, 0), 2);
        third = CreateSource(new int2(-2, 0), 3);
        var request = entityManager.CreateEntity();
        var requestId = new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 1 },
            LocalSequence = 3
        };
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = requestId,
            LocalSequence = 1
        };
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            CreatedTick = tick
        });
        entityManager.AddComponentData(request, new BehaviorCommitApplied
        {
            PlanId = planId,
            Tick = tick,
            EffectCount = 3
        });
        entityManager.AddBuffer<BehaviorConsequencePlan>(request).Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = requestId,
            PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
            Status = BehaviorConsequencePlanStatus.Applied,
            CreatedTick = tick
        });
        var effects = entityManager.AddBuffer<BehaviorGridDisplacementEffect>(request);
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = first,
            FromCell = new int2(0, 0),
            ToCell = new int2(0, 1)
        });
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = second,
            FromCell = new int2(-1, 0),
            ToCell = new int2(0, 0)
        });
        effects.Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = requestId,
            Target = third,
            FromCell = new int2(-2, 0),
            ToCell = new int2(-1, 0)
        });
        return request;
    }

    private Entity CreateBlockedBody(BehaviorMovementSolveOutcomeStatus status, uint tick, out Entity source)
    {
        source = CreateSource(new int2(3, 1), 31);
        CreatePresentation(source, new int2(3, 1));
        var body = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        var requestId = new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 9 },
            LocalSequence = tick
        };
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = source });
        entityManager.AddComponentData(request, new BehaviorRequest { RequestId = requestId });
        entityManager.AddComponentData(body, new BehaviorMovementSolveOutcome
        {
            SubjectBody = body,
            Status = status,
            Direction = new int2(1, 0),
            Tick = tick,
            RepresentativeRequestId = requestId,
            RepresentativeRequestEntity = request
        });
        return body;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetDelta(double elapsedTime, float deltaTime)
    {
        world.SetTime(new TimeData(elapsedTime, deltaTime));
    }

    private void SetSingleton<T>(T value)
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));

        if (query.IsEmptyIgnoreFilter)
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, value);
            return;
        }

        entityManager.SetComponentData(query.GetSingletonEntity(), value);
    }

    private Entity GetSingleEntity<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private T GetSingle<T>()
        where T : unmanaged, IComponentData
    {
        return entityManager.GetComponentData<T>(GetSingleEntity<T>());
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int BufferLength<T>()
        where T : unmanaged, IBufferElementData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);

        if (entities.Length == 0)
        {
            return 0;
        }

        return entityManager.GetBuffer<T>(entities[0]).Length;
    }

    private int FindCueMemberCount(int2 direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(PresentationBodyMotionCue), typeof(PresentationBodyMotionMember));
        using var cues = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < cues.Length; i++)
        {
            var cue = entityManager.GetComponentData<PresentationBodyMotionCue>(cues[i]);

            if (cue.MotionKind == PresentationBodyMotionKind.Translate
                && math.all(cue.Direction == direction))
            {
                return entityManager.GetBuffer<PresentationBodyMotionMember>(cues[i]).Length;
            }
        }

        return 0;
    }

    private int FindRootMemberCount(int2 direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(PresentationBodyAnimationRoot), typeof(PresentationBodyAnimationMember));
        using var roots = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < roots.Length; i++)
        {
            var root = entityManager.GetComponentData<PresentationBodyAnimationRoot>(roots[i]);

            if (root.MotionKind == PresentationBodyMotionKind.Translate
                && math.all(root.Direction == direction))
            {
                return entityManager.GetBuffer<PresentationBodyAnimationMember>(roots[i]).Length;
            }
        }

        return 0;
    }

    private float3 GetWorldPosition(Entity entity)
    {
        var value = entityManager.GetComponentData<LocalToWorld>(entity).Value;
        return new float3(value.c3.x, value.c3.y, value.c3.z);
    }

    private static LocalToWorld LocalToWorldFromPosition(float3 position)
    {
        return new LocalToWorld { Value = float4x4.TRS(position, quaternion.identity, new float3(1f, 1f, 1f)) };
    }

    private static void AssertFloat3(float3 actual, float3 expected)
    {
        Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance));
        Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance));
        Assert.That(actual.z, Is.EqualTo(expected.z).Within(Tolerance));
    }

    private static void AssertFloat4(float4 actual, float4 expected)
    {
        Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance));
        Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance));
        Assert.That(actual.z, Is.EqualTo(expected.z).Within(Tolerance));
        Assert.That(actual.w, Is.EqualTo(expected.w).Within(Tolerance));
    }
}

