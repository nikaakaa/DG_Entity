using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public sealed class GameplayPipelineContractTests
{
    private static readonly GameplayEffectSpecId EffectSpec = new GameplayEffectSpecId { Value = 7101 };
    private static readonly GameplayTagId EffectTag = new GameplayTagId { Value = 7201 };
    private static readonly GameplayModifierChannelId ModifierChannel = new GameplayModifierChannelId { Value = 7301 };
    private static readonly BehaviorRequestTypeId RequestType = new BehaviorRequestTypeId { Value = 7401 };

    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayPipelineContractTests");
        entityManager = world.EntityManager;
        GameplayEffectStaticSpecRegistry.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        GameplayEffectStaticSpecRegistry.Clear();
        world.Dispose();
    }

    [Test]
    public void GameplayStateUpdateDoesNotCreateBehaviorOrAuthorityFacts()
    {
        RegisterEffectSpec();
        var target = CreateAuthorityProbeEntity(new int2(2, 3));
        CreateApplyRequest(target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit);

        world.CreateSystemManaged<GameplayEffectApplySystem>().Update();
        world.CreateSystemManaged<GameplayEffectLifecycleSystem>().Update();
        world.CreateSystemManaged<GameplayEffectViewRebuildSystem>().Update();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(1));
        Assert.That(Count<OwnedGameplayTag>(), Is.EqualTo(1));
        Assert.That(Count<GameplayModifierAggregate>(), Is.EqualTo(1));
        AssertAuthorityProbeUnchanged(target, new int2(2, 3));
        AssertNoBehaviorOrPresentationAuthority();
    }

    [Test]
    public void GeneratedGameplayEffectCodeStaysOutsideBehaviorPipelineFolders()
    {
        Assert.That(FileExists("Assets/Game/Runtime/AOT/Service/Gameplay/Effect/StaticConfig/Generated/GameplayEffectGeneratedStaticCatalog.cs"), Is.True);
        Assert.That(FileExists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Generated/GameplayEffectGeneratedStaticCatalog.cs"), Is.False);
        Assert.That(FileExists("Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Generated/GameplayEffectGeneratedStaticCatalog.cs"), Is.False);
    }

    [Test]
    public void BehaviorPreCommitStagesDoNotWriteAuthorityFactsOrResults()
    {
        var target = CreateAuthorityProbeEntity(new int2(4, 5));
        var body = CreateRigidBody(target);
        entityManager.AddComponentData(target, new BodyMemberOwner<RigidBodyScopeTag> { Body = body });
        var request = CreateBehaviorRequest(target);
        entityManager.AddComponentData(request, new BehaviorResolveWithTargetScopedBody());
        entityManager.AddComponentData(request, new BehaviorResolveScope<RigidBodyScopeTag>());
        SetTick(20, TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit);

        RunResolverStages();
        AddClaimCandidate(request, body);
        world.CreateSystemManaged<BehaviorClaimCandidateSystem>().Update();
        world.CreateSystemManaged<BehaviorClaimArbitrationSystem>().Update();
        AddProposedPlan(request, target);
        world.CreateSystemManaged<BehaviorPlanArbitrationSystem>().Update();

        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        AssertAuthorityProbeUnchanged(target, new int2(4, 5));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorCommitApplied>(), Is.EqualTo(0));
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
    }

    [Test]
    public void PresentationReadConsumesViewsWithoutDomainGameplayOrDestroyAuthority()
    {
        var source = CreateAuthorityProbeEntity(new int2(6, 7));
        var prefab = CreatePresentationPrefab();
        CreatePresentationCatalog(prefab);
        CreateNodeView(source, new int2(6, 7));
        SetTick(30, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Commit);

        world.CreateSystemManaged<PresentationMaterializationSystem>().Update();

        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(1));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(1));
        AssertAuthorityProbeUnchanged(source, new int2(6, 7));
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    private void RegisterEffectSpec()
    {
        GameplayEffectStaticSpecRegistry.Register(new GameplayEffectSpec
        {
            Id = EffectSpec,
            DurationTicks = 5,
            Priority = 1,
            GrantedTags = new[] { EffectTag },
            Modifiers = new[]
            {
                new GameplayEffectModifierSpec
                {
                    Channel = ModifierChannel,
                    Op = GameplayModifierOp.Add,
                    Value = 3
                }
            }
        });
    }

    private Entity CreateAuthorityProbeEntity(int2 cell)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new TreeChild { Parent = Entity.Null, NextSibling = Entity.Null });
        entityManager.AddComponentData(entity, new StableEntityId { Value = 1 });
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = entity, B = Entity.Null });
        entityManager.AddComponentData(entity, new GameplayPipelineContractGraphProbe { Edge = edge });
        return entity;
    }

    private Entity CreateRigidBody(Entity member)
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = member });
        return body;
    }

    private Entity CreateBehaviorRequest(Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = CreateRequestId(1),
            Runtime = entityManager.CreateEntity(),
            Owner = target,
            Anchor = target,
            Actor = target,
            Target = target,
            RequestTypeId = RequestType,
            CreatedTick = 20,
            Priority = 1
        });
        return request;
    }

    private void AddClaimCandidate(Entity request, Entity body)
    {
        entityManager.AddBuffer<BehaviorClaimCandidate>(request).Add(new BehaviorClaimCandidate
        {
            RequestId = CreateRequestId(1),
            ResourceKind = BehaviorClaimResourceKind.RotationSlot,
            ResourceEntity = body,
            ResourceCell = default,
            Priority = 1,
            CreatedTick = 20,
            StableSortKey = 1
        });
    }

    private void AddProposedPlan(Entity request, Entity target)
    {
        var planId = new BehaviorConsequencePlanId
        {
            RequestId = CreateRequestId(1),
            LocalSequence = 1
        };
        entityManager.AddBuffer<BehaviorConsequencePlan>(request).Add(new BehaviorConsequencePlan
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
            Status = BehaviorConsequencePlanStatus.Proposed,
            Priority = 1,
            CreatedTick = 20,
            StableSortKey = 1
        });
        entityManager.AddBuffer<BehaviorGridDisplacementEffect>(request).Add(new BehaviorGridDisplacementEffect
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            Target = target,
            FromCell = new int2(4, 5),
            ToCell = new int2(5, 5)
        });
        entityManager.AddBuffer<BehaviorPlanConflictKey>(request).Add(new BehaviorPlanConflictKey
        {
            PlanId = planId,
            RequestId = planId.RequestId,
            KeyKindId = BehaviorMovementGridPlanStaticIds.MoveTargetKey,
            FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
            EffectKindId = BehaviorMovementGridPlanStaticIds.MoveTargetEffect,
            TargetEntity = target,
            TargetCell = default
        });
        entityManager.AddComponentData(request, new BehaviorConsequencePlanGenerated { Tick = 20 });
    }

    private Entity CreateApplyRequest(Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectApplyRequest
        {
            SpecId = EffectSpec,
            Source = Entity.Null,
            Instigator = Entity.Null,
            Target = target
        });
        return request;
    }

    private Entity CreatePresentationPrefab()
    {
        var prefab = entityManager.CreateEntity();
        entityManager.AddComponentData(prefab, new Prefab());
        entityManager.AddComponentData(prefab, LocalTransform.Identity);
        return prefab;
    }

    private void CreatePresentationCatalog(Entity nodePrefab)
    {
        var catalog = entityManager.CreateEntity();
        entityManager.AddComponentData(catalog, new PresentationPrefabCatalog
        {
            NodePrefab = nodePrefab,
            RelationPrefab = Entity.Null
        });
    }

    private void CreateNodeView(Entity source, int2 cell)
    {
        var view = entityManager.CreateEntity();
        entityManager.AddComponentData(view, new BehaviorPresentationNodeView
        {
            Source = source,
            Body = Entity.Null,
            TreeRoot = Entity.Null,
            GridPosition = cell,
            StableId = 1,
            Tick = 30
        });
    }

    private void RunResolverStages()
    {
        world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>().Update();
        world.CreateSystemManaged<TargetScopedBodyStrategyDeclarationSystem>().Update();
        world.CreateSystemManaged<RigidBodyScopeDeclarationSystem>().Update();
        world.CreateSystemManaged<BehaviorPropagationResolverSystem>().Update();
        world.CreateSystemManaged<RigidTargetScopedBodyResolverSystem>().Update();
    }

    private void AssertAuthorityProbeUnchanged(Entity entity, int2 cell)
    {
        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(cell));
        Assert.That(entityManager.GetComponentData<TreeChild>(entity).Parent, Is.EqualTo(Entity.Null));
        var edge = entityManager.GetComponentData<GameplayPipelineContractGraphProbe>(entity).Edge;
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(entity));
        Assert.That(Count<BodyMember>(), Is.LessThanOrEqualTo(1));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
    }

    private void AssertNoBehaviorOrPresentationAuthority()
    {
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorConsequencePlan>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorCommitApplied>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorPresentationNodeView>(), Is.EqualTo(0));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        Assert.That(Count<PresentationSource>(), Is.EqualTo(0));
    }

    private static bool FileExists(string projectRelativePath)
    {
        return System.IO.File.Exists(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", projectRelativePath));
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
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

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 74 },
            LocalSequence = localSequence
        };
    }
}

public struct GameplayPipelineContractGraphProbe : IComponentData
{
    public Entity Edge;
}

