using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class GameplayEffectTests
{
    private static readonly GameplayEffectSpecId RootSpec = new GameplayEffectSpecId { Value = 101 };
    private static readonly GameplayEffectSpecId InfiniteSpec = new GameplayEffectSpecId { Value = 102 };
    private static readonly GameplayEffectSpecId AddSpec = new GameplayEffectSpecId { Value = 103 };
    private static readonly GameplayEffectSpecId OverrideLowSpec = new GameplayEffectSpecId { Value = 104 };
    private static readonly GameplayEffectSpecId OverrideHighSpec = new GameplayEffectSpecId { Value = 105 };
    private static readonly GameplayEffectSpecId OverrideTieSmallSpec = new GameplayEffectSpecId { Value = 106 };
    private static readonly GameplayEffectSpecId OverrideTieLargeSpec = new GameplayEffectSpecId { Value = 107 };
    private static readonly GameplayTagId RootTag = new GameplayTagId { Value = 201 };
    private static readonly GameplayTagId ParentTag = new GameplayTagId { Value = 20 };
    private static readonly GameplayModifierChannelId WeightChannel = new GameplayModifierChannelId { Value = 301 };

    private World world;
    private EntityManager entityManager;
    private GameplayEffectApplySystem applySystem;
    private GameplayEffectLifecycleSystem lifecycleSystem;
    private GameplayEffectViewRebuildSystem viewSystem;
    private GameplayEffectTriggerAdapterSystem triggerAdapterSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayEffectTests");
        entityManager = world.EntityManager;
        applySystem = world.CreateSystemManaged<GameplayEffectApplySystem>();
        lifecycleSystem = world.CreateSystemManaged<GameplayEffectLifecycleSystem>();
        viewSystem = world.CreateSystemManaged<GameplayEffectViewRebuildSystem>();
        triggerAdapterSystem = world.CreateSystemManaged<GameplayEffectTriggerAdapterSystem>();
        GameplayEffectStaticSpecRegistry.Clear();
        RegisterDefaultSpecs();
    }

    [TearDown]
    public void TearDown()
    {
        GameplayEffectStaticSpecRegistry.Clear();
        world.Dispose();
    }

    [Test]
    public void GameplayEffectApply_WaitsWithoutActiveGameplay()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.Cleanup);

        RunActiveSystems();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(1));
    }

    [Test]
    public void GameplayEffectApply_CreatesActiveEffect()
    {
        var source = entityManager.CreateEntity();
        var instigator = entityManager.CreateEntity();
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target, source, instigator);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        var activeEntity = GetSingleEntity<ActiveGameplayEffect>();
        var active = entityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);
        Assert.That(active.SpecId.Value, Is.EqualTo(RootSpec.Value));
        Assert.That(active.Source, Is.EqualTo(source));
        Assert.That(active.Instigator, Is.EqualTo(instigator));
        Assert.That(active.Target, Is.EqualTo(target));
        Assert.That(active.StartTick, Is.EqualTo(10));
        Assert.That(active.ExpireTick, Is.EqualTo(13));
        Assert.That(active.State, Is.EqualTo(ActiveGameplayEffectState.Active));
        Assert.That(active.ActiveEffectId, Is.EqualTo(1));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectApply_MissingSpecConsumesWithoutActiveEffect()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(new GameplayEffectSpecId { Value = 999 }, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasBuffer<OwnedGameplayTag>(target), Is.False);
        Assert.That(entityManager.HasBuffer<GameplayModifierAggregate>(target), Is.False);
    }

    [Test]
    public void GameplayEffectApply_UnavailableTargetConsumesWithoutActiveEffect()
    {
        var target = entityManager.CreateEntity();
        entityManager.AddComponentData(target, new PendingDestroy());
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectDuration_ExpiresAtSimulationTick()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        var activeEntity = GetSingleEntity<ActiveGameplayEffect>();

        SetTick(12, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(activeEntity).State, Is.EqualTo(ActiveGameplayEffectState.Active));

        SetTick(13, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();

        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(activeEntity).State, Is.EqualTo(ActiveGameplayEffectState.Expired));
        Assert.That(entityManager.HasComponent<PendingDestroy>(activeEntity), Is.False);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<OwnedGameplayTag>(target).Length, Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectDuration_ZeroIsInfinite()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(InfiniteSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        var activeEntity = GetSingleEntity<ActiveGameplayEffect>();

        SetTick(999, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();

        var active = entityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);
        Assert.That(active.ExpireTick, Is.EqualTo(0));
        Assert.That(active.State, Is.EqualTo(ActiveGameplayEffectState.Active));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.GetBuffer<OwnedGameplayTag>(target)[0].Count, Is.EqualTo(1));
    }

    [Test]
    public void GameplayEffectTagView_CountsSharedGrantedTags()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target);
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        var tags = entityManager.GetBuffer<OwnedGameplayTag>(target);
        Assert.That(tags.Length, Is.EqualTo(1));
        Assert.That(tags[0].Tag.Value, Is.EqualTo(RootTag.Value));
        Assert.That(tags[0].Count, Is.EqualTo(2));
    }

    [Test]
    public void GameplayEffectTagView_RemovingOneEffectKeepsRemainingContribution()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target);
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        var first = FirstActiveEffect();
        CreateRemoveRequest(first);

        SetTick(11, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();

        var tags = entityManager.GetBuffer<OwnedGameplayTag>(target);
        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(first).State, Is.EqualTo(ActiveGameplayEffectState.Removed));
        Assert.That(tags.Length, Is.EqualTo(1));
        Assert.That(tags[0].Tag.Value, Is.EqualTo(RootTag.Value));
        Assert.That(tags[0].Count, Is.EqualTo(1));
    }

    [Test]
    public void GameplayEffectTagView_ExactTagDoesNotMatchParentId()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(HasOwnedTag(target, RootTag), Is.True);
        Assert.That(HasOwnedTag(target, ParentTag), Is.False);
    }

    [Test]
    public void PortGameplayEffectApply_GrantsOwnedPortTag()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayPortEffectSpecIds.Right, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(target, GameplayPortTagIds.Right), Is.True);
    }

    [Test]
    public void GeneratedGameplayEffectProvider_ResolvesRopeableSpec()
    {
        Assert.That(GameplayEffectSpecProvider.TryGet(GameplayEffectStaticIds.Ropeable, out var spec), Is.True);
        Assert.That(spec.Id.Value, Is.EqualTo(GameplayEffectStaticIds.Ropeable.Value));
        Assert.That(spec.DurationTicks, Is.EqualTo(0));
        Assert.That(spec.GrantedTags, Is.Not.Null);
        Assert.That(spec.GrantedTags.Length, Is.EqualTo(1));
        Assert.That(spec.GrantedTags[0].Value, Is.EqualTo(GameplayEffectStaticIds.RopeableTag.Value));
        Assert.That(spec.Modifiers, Is.Null);
        Assert.That(GeneratedCatalogText(), Does.Not.Contain("direction"));
        Assert.That(GeneratedCatalogText(), Does.Not.Contain("targetEntity"));
        Assert.That(GeneratedCatalogText(), Does.Not.Contain("blocker"));
        Assert.That(GeneratedCatalogText(), Does.Not.Contain("winner"));
    }

    [Test]
    public void GeneratedGameplayEffectProvider_ResolvesRelationMarkerSpecs()
    {
        AssertGeneratedSpec(RigidBodyRelationEffectSpecIds.BodySourceRigid, RigidBodyRelationTagIds.BodySourceRigid);
        AssertGeneratedSpec(GameplayPortEffectSpecIds.Right, GameplayPortTagIds.Right);
        AssertGeneratedSpec(GameplayPortEffectSpecIds.Down, GameplayPortTagIds.Down);
        AssertGeneratedSpec(GameplayPortEffectSpecIds.Left, GameplayPortTagIds.Left);
        AssertGeneratedSpec(GameplayPortEffectSpecIds.Up, GameplayPortTagIds.Up);
        AssertGeneratedSpec(HealthBodyRelationEffectSpecIds.BodySourceHealth, HealthBodyRelationTagIds.BodySourceHealth);
    }

    [Test]
    public void GeneratedRopeableGameplayEffectApply_GrantsOwnedTag()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(target, GameplayEffectStaticIds.RopeableTag), Is.True);
        Assert.That(new RopeConstraintCapabilityQuery(entityManager).IsRopeable(target, Entity.Null), Is.True);
    }

    [Test]
    public void GeneratedRopeableGameplayEffectRemove_RemovesOwnedTagView()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        var active = GetSingleEntity<ActiveGameplayEffect>();
        CreateRemoveRequest(active);

        SetTick(11, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();

        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(active).State, Is.EqualTo(ActiveGameplayEffectState.Removed));
        Assert.That(new GameplayTagViewQuery(entityManager).HasTag(target, GameplayEffectStaticIds.RopeableTag), Is.False);
        Assert.That(new RopeConstraintCapabilityQuery(entityManager).IsRopeable(target, Entity.Null), Is.False);
    }

    [Test]
    public void GeneratedRopeableGameplayEffectApply_DoesNotWriteGraphOrMovementFacts()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm);

        RunActiveSystems();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<RopeEdgeTag>(), Is.EqualTo(0));
        Assert.That(CountBuffer<BehaviorMovementContribution>(), Is.EqualTo(0));
    }

    [Test]
    public void PortGameplayEffectApply_DoesNotCreateRelationBodyOrBehaviorFacts()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayPortEffectSpecIds.Right, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void PortGameplayEffectApply_WaitsWithoutActiveGameplay()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayPortEffectSpecIds.Left, target);
        SetTick(10, TickPipelineFlags.Cleanup);

        RunActiveSystems();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(1));
    }

    [Test]
    public void GameplayTagViewQuery_ExactTagDoesNotMatchParentLikeTag()
    {
        var target = entityManager.CreateEntity();
        var tags = entityManager.AddBuffer<OwnedGameplayTag>(target);
        tags.Add(new OwnedGameplayTag { Tag = GameplayPortTagIds.Right, Count = 1 });

        var query = new GameplayTagViewQuery(entityManager);

        Assert.That(query.HasTag(target, GameplayPortTagIds.Right), Is.True);
        Assert.That(query.HasTag(target, new GameplayTagId { Value = 410 }), Is.False);
        Assert.That(query.HasTag(target, GameplayPortTagIds.Left), Is.False);
    }

    [Test]
    public void GameplayEffectModifierView_SumsAddModifiers()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(AddSpec, target);
        CreateApplyRequest(AddSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        var aggregate = GetAggregate(target, WeightChannel);
        Assert.That(aggregate.AddValue, Is.EqualTo(14));
        Assert.That(aggregate.HasOverride, Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectModifierView_SelectsHighestPriorityOverride()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(OverrideLowSpec, target);
        CreateApplyRequest(OverrideHighSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        var aggregate = GetAggregate(target, WeightChannel);
        Assert.That(aggregate.HasOverride, Is.EqualTo(1));
        Assert.That(aggregate.OverrideValue, Is.EqualTo(30));
        Assert.That(aggregate.OverridePriority, Is.EqualTo(9));
        Assert.That(aggregate.OverrideSpecId.Value, Is.EqualTo(OverrideHighSpec.Value));
    }

    [Test]
    public void GameplayEffectModifierView_TieBreaksBySpecThenActiveEffectId()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(OverrideTieLargeSpec, target);
        CreateApplyRequest(OverrideTieSmallSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunActiveSystems();

        var aggregate = GetAggregate(target, WeightChannel);
        Assert.That(aggregate.HasOverride, Is.EqualTo(1));
        Assert.That(aggregate.OverrideValue, Is.EqualTo(41));
        Assert.That(aggregate.OverridePriority, Is.EqualTo(5));
        Assert.That(aggregate.OverrideSpecId.Value, Is.EqualTo(OverrideTieSmallSpec.Value));
    }

    [Test]
    public void GameplayEffectRemove_RemovesActiveEffectAndUpdatesViews()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(AddSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();
        var activeEntity = GetSingleEntity<ActiveGameplayEffect>();
        CreateRemoveRequest(activeEntity);

        SetTick(11, TickPipelineFlags.ActiveGameplay);
        RunActiveSystems();

        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(activeEntity).State, Is.EqualTo(ActiveGameplayEffectState.Removed));
        Assert.That(Count<GameplayEffectRemoveRequest>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<OwnedGameplayTag>(target).Length, Is.EqualTo(0));
        Assert.That(entityManager.GetBuffer<GameplayModifierAggregate>(target).Length, Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectLifecycle_DoesNotWriteGridTreeGraphBodyOrBehaviorRequest()
    {
        var target = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var gridPosition = new int2(2, 9);
        entityManager.AddComponentData(target, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(target, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = target, B = parent });
        var body = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = target });
        var bodyMemberCount = Count<BodyMember>();
        CreateApplyRequest(RootSpec, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Cleanup);

        RunActiveSystems();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(gridPosition));
        Assert.That(entityManager.GetComponentData<TreeChild>(target).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(target));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorConsequencePlanGenerated>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorCommitApplied>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectCore_DoesNotCreateBehaviorStartRequest()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm);

        RunActiveSystems();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectTriggerEmission>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectTriggerAdapter_CreatesStandardBehaviorStartRequest()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm);

        RunActiveSystems();
        triggerAdapterSystem.Update();

        var request = GetSingleEntity<BehaviorStartRequest>();
        var start = entityManager.GetComponentData<BehaviorStartRequest>(request);
        var emission = entityManager.GetComponentData<GameplayEffectTriggerEmission>(request);

        Assert.That(start.Owner, Is.EqualTo(target));
        Assert.That(start.Anchor, Is.EqualTo(target));
        Assert.That(start.DefinitionId.Value, Is.EqualTo(3001UL));
        Assert.That(emission.Target, Is.EqualTo(target));
        Assert.That(emission.TriggerEventId.Value, Is.EqualTo(GameplayEffectTriggerEvents.OnApplied.Value));
        Assert.That(emission.Tick, Is.EqualTo(10));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void GameplayEffectTriggerAdapter_DedupesDuplicateActiveEffectsSameTick()
    {
        var target = entityManager.CreateEntity();
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        CreateApplyRequest(GameplayEffectStaticIds.Ropeable, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm);

        RunActiveSystems();
        triggerAdapterSystem.Update();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(2));
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(1));
        Assert.That(Count<GameplayEffectTriggerEmission>(), Is.EqualTo(1));
    }

    private void RegisterDefaultSpecs()
    {
        RegisterSpec(RootSpec, 3, 1, new[] { RootTag }, null);
        RegisterSpec(InfiniteSpec, 0, 1, new[] { RootTag }, null);
        RegisterSpec(AddSpec, 20, 1, new[] { RootTag }, new[]
        {
            Modifier(WeightChannel, GameplayModifierOp.Add, 7)
        });
        RegisterSpec(OverrideLowSpec, 20, 1, null, new[]
        {
            Modifier(WeightChannel, GameplayModifierOp.Override, 20)
        });
        RegisterSpec(OverrideHighSpec, 20, 9, null, new[]
        {
            Modifier(WeightChannel, GameplayModifierOp.Override, 30)
        });
        RegisterSpec(OverrideTieSmallSpec, 20, 5, null, new[]
        {
            Modifier(WeightChannel, GameplayModifierOp.Override, 41)
        });
        RegisterSpec(OverrideTieLargeSpec, 20, 5, null, new[]
        {
            Modifier(WeightChannel, GameplayModifierOp.Override, 42)
        });
    }

    private static void RegisterSpec(
        GameplayEffectSpecId specId,
        uint durationTicks,
        int priority,
        GameplayTagId[] grantedTags,
        GameplayEffectModifierSpec[] modifiers)
    {
        GameplayEffectStaticSpecRegistry.Register(new GameplayEffectSpec
        {
            Id = specId,
            DurationTicks = durationTicks,
            Priority = priority,
            GrantedTags = grantedTags,
            Modifiers = modifiers
        });
    }

    private static GameplayEffectModifierSpec Modifier(
        GameplayModifierChannelId channel,
        GameplayModifierOp op,
        int value)
    {
        return new GameplayEffectModifierSpec
        {
            Channel = channel,
            Op = op,
            Value = value
        };
    }

    private static void AssertGeneratedSpec(GameplayEffectSpecId specId, GameplayTagId tag)
    {
        GameplayEffectStaticSpecRegistry.Clear();

        Assert.That(GameplayEffectSpecProvider.TryGet(specId, out var spec), Is.True);
        Assert.That(spec.Id.Value, Is.EqualTo(specId.Value));
        Assert.That(spec.DurationTicks, Is.EqualTo(0));
        Assert.That(spec.GrantedTags, Is.Not.Null);
        Assert.That(spec.GrantedTags.Length, Is.EqualTo(1));
        Assert.That(spec.GrantedTags[0].Value, Is.EqualTo(tag.Value));
        Assert.That(spec.Modifiers, Is.Null);
    }

    private Entity CreateApplyRequest(
        GameplayEffectSpecId specId,
        Entity target,
        Entity source = default,
        Entity instigator = default)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectApplyRequest
        {
            SpecId = specId,
            Source = source,
            Instigator = instigator,
            Target = target
        });
        return request;
    }

    private Entity CreateRemoveRequest(Entity activeEffect)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectRemoveRequest { ActiveEffect = activeEffect });
        return request;
    }

    private void RunActiveSystems()
    {
        applySystem.Update();
        lifecycleSystem.Update();
        viewSystem.Update();
    }

    private bool HasOwnedTag(Entity target, GameplayTagId tag)
    {
        var tags = entityManager.GetBuffer<OwnedGameplayTag>(target);

        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i].Tag.Value == tag.Value)
            {
                return true;
            }
        }

        return false;
    }

    private GameplayModifierAggregate GetAggregate(Entity target, GameplayModifierChannelId channel)
    {
        var aggregates = entityManager.GetBuffer<GameplayModifierAggregate>(target);

        for (int i = 0; i < aggregates.Length; i++)
        {
            if (aggregates[i].Channel.Value == channel.Value)
            {
                return aggregates[i];
            }
        }

        Assert.Fail($"Missing aggregate channel {channel.Value}.");
        return default;
    }

    private Entity FirstActiveEffect()
    {
        using var query = entityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.GreaterThanOrEqualTo(1));
        return entities[0];
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private int CountBuffer<T>() where T : unmanaged, IBufferElementData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value) where T : unmanaged, IComponentData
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

    private static string GeneratedCatalogText()
    {
        var path = System.IO.Path.Combine(
            UnityEngine.Application.dataPath,
            "..",
            "Assets/Game/Runtime/AOT/Service/Gameplay/Effect/StaticConfig/Generated/GameplayEffectGeneratedStaticCatalog.cs");
        return System.IO.File.ReadAllText(path);
    }
}
