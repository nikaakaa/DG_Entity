#if UNITY_EDITOR || DEVELOPMENT_BUILD
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public sealed class RuntimeWorldEditorTests
{
    private World world;
    private EntityManager entityManager;
    private RuntimeDebugEntityDestroySystem destroySystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("RuntimeWorldEditorTests");
        entityManager = world.EntityManager;
        destroySystem = world.CreateSystemManaged<RuntimeDebugEntityDestroySystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void State_SelectSlotMatchesMovePushPaletteModes()
    {
        var state = new RuntimeWorldEditorState();

        state.SelectSlot(RuntimeWorldEditorSlot.Actor);

        Assert.That(state.CurrentSlot, Is.EqualTo(RuntimeWorldEditorSlot.Actor));
        Assert.That(state.PaletteClassId, Is.EqualTo(RuntimeWorldEditorPaletteKind.BaseEntity));
        Assert.That(state.ToolState, Is.EqualTo(RuntimeWorldEditorToolState.SingleCellTool));

        state.SelectSlot(RuntimeWorldEditorSlot.Drag);

        Assert.That(state.PaletteClassId, Is.EqualTo(RuntimeWorldEditorPaletteKind.None));
        Assert.That(state.ToolState, Is.EqualTo(RuntimeWorldEditorToolState.DraggingSelection));
    }

    [Test]
    public void Coordinates_DefaultToLegacyXyPlaneWithCellSize()
    {
        var cell = RuntimeWorldEditorUtility.WorldToGridCell(new Vector3(3.9f, 5.1f, 0f), RuntimeWorldEditorGridPlane.XY, 2f);
        var corner = RuntimeWorldEditorUtility.GridCellToWorldCorner(new int2(1, 2), RuntimeWorldEditorGridPlane.XY, 2f);

        Assert.That(cell, Is.EqualTo(new int2(1, 2)));
        Assert.That(corner, Is.EqualTo(new Vector3(2f, 4f, 0f)));
    }

    [Test]
    public void Coordinates_DefaultEditorPlaneMatchesPresentationXzPlane()
    {
        var editor = new GameObject("RuntimeWorldEditorTest").AddComponent<RuntimeWorldEditor>();

        try
        {
            var nearCenter = RuntimeWorldEditorUtility.WorldToGridCell(new Vector3(2.9f, 0f, 4.9f), editor.GridPlane, 2f);
            var nearPreviousEdge = RuntimeWorldEditorUtility.WorldToGridCell(new Vector3(0.99f, 0f, 2.99f), editor.GridPlane, 2f);
            var corner = RuntimeWorldEditorUtility.GridCellToWorldCorner(new int2(1, 2), editor.GridPlane, 2f);
            var center = RuntimeWorldEditorUtility.GridCellToWorldCenter(new int2(1, 2), editor.GridPlane, 2f);

            Assert.That(editor.GridPlane, Is.EqualTo(RuntimeWorldEditorGridPlane.XZ));
            Assert.That(nearCenter, Is.EqualTo(new int2(1, 2)));
            Assert.That(nearPreviousEdge, Is.EqualTo(new int2(0, 1)));
            Assert.That(corner, Is.EqualTo(new Vector3(1f, 0f, 3f)));
            Assert.That(center, Is.EqualTo(new Vector3(2f, 0f, 4f)));
        }
        finally
        {
            Object.DestroyImmediate(editor.gameObject);
        }
    }

    [Test]
    public void PointerOverDebugUi_IsExcludedFromWorldPicking()
    {
        var editor = new GameObject("RuntimeWorldEditorTest").AddComponent<RuntimeWorldEditor>();

        try
        {
            var insideWindow = new Vector3(1000f, Screen.height - 20f, 0f);
            var outsideWindow = new Vector3(100f, Screen.height - 20f, 0f);

            Assert.That(editor.IsPointerOverDebugUi(insideWindow), Is.True);
            Assert.That(editor.IsPointerOverDebugUi(outsideWindow), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(editor.gameObject);
        }
    }

    [Test]
    public void RuntimeWorldEditorDiagnostics_AreDisabledByDefault()
    {
        var editor = new GameObject("RuntimeWorldEditorTest").AddComponent<RuntimeWorldEditor>();

        try
        {
            Assert.That(editor.DebugEnabled, Is.True);
            Assert.That(editor.LogInputDiagnostics, Is.False);
            Assert.That(RuntimeWorldEditorUtility.LogDiagnostics, Is.False);
            Assert.That(GameplayEffectDiagnostics.Enabled, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(editor.gameObject);
        }
    }

    [Test]
    public void RuntimeWorldEditorDebugSwitch_IsEnabledByDefault()
    {
        var editor = new GameObject("RuntimeWorldEditorTest").AddComponent<RuntimeWorldEditor>();

        try
        {
            Assert.That(editor.DebugEnabled, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(editor.gameObject);
        }
    }

    [Test]
    public void CreateEntity_ActorCreatesVisibleDebugBodyBlocker()
    {
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 3), RuntimeWorldEditorDirection.Right);

        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(new int2(2, 3)));
        Assert.That(entityManager.HasComponent<GridPresenceTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<GridBlockerTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<PushableTag>(entity), Is.False);
        Assert.That(entityManager.HasComponent<RuntimeDebugFixtureTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(entity), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(entity), Is.True);
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.Actor));
    }

    [Test]
    public void CreateEntity_ActorCreatesPlayerControllerBodySourceAndQueuesRigidBodySourceDeclaration()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 3), RuntimeWorldEditorDirection.Right);

        var control = GetSingletonEntity<PlayerControllerBodySource>();
        var source = entityManager.GetComponentData<PlayerControllerBodySource>(control);

        Assert.That(source.SourceEntity, Is.EqualTo(actor));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(control), Is.False);
        Assert.That(entityManager.HasBuffer<BodyMember>(control), Is.False);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(actor), Is.False);
        Assert.That(HasRigidBodySourceDeclareRequest(actor), Is.True);
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
    }

    [Test]
    public void EnsurePlayerControllerBodySource_AddsSourceWithoutReplacingExistingActors()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        var firstControl = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, first);
        var secondControl = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, second);

        Assert.That(firstControl, Is.Not.EqualTo(Entity.Null));
        Assert.That(secondControl, Is.Not.EqualTo(Entity.Null));
        Assert.That(firstControl, Is.Not.EqualTo(secondControl));
        Assert.That(Count<PlayerControllerBodySource>(), Is.EqualTo(2));
        Assert.That(HasPlayerControllerBodySource(first), Is.True);
        Assert.That(HasPlayerControllerBodySource(second), Is.True);
    }

    [Test]
    public void EnsurePlayerControllerBodySource_DoesNotDuplicateSameActorSource()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);

        var firstControl = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);
        var secondControl = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);

        Assert.That(secondControl, Is.EqualTo(firstControl));
        Assert.That(Count<PlayerControllerBodySource>(), Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<PlayerControllerBodySource>(firstControl).SourceEntity, Is.EqualTo(actor));
    }

    [Test]
    public void EnsurePlayerControllerBodySource_RepairsSelectedDebugActorMissingBodyOwner()
    {
        var actor = entityManager.CreateEntity();
        entityManager.AddComponentData(actor, new GridPosition { Value = new int2(-3, 3) });
        entityManager.AddComponentData(actor, new GridPresenceTag());
        entityManager.AddComponentData(actor, new GridBlockerTag());
        entityManager.AddComponentData(actor, new StableEntityId { Value = 117 });
        entityManager.AddComponentData(actor, new RuntimeDebugFixtureTag { SourceId = RuntimeWorldEditorUtility.DebugSourceId });
        entityManager.AddComponentData(actor, new RuntimeWorldEditorEntityMetadata
        {
            Kind = RuntimeWorldEditorEntityKind.Actor,
            Direction = RuntimeWorldEditorDirection.Right
        });

        Assert.That(RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, actor), Is.False);
        Assert.That(RuntimeWorldEditorUtility.CanSetPlayerControllerBodySource(entityManager, actor), Is.True);

        var control = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);

        Assert.That(control, Is.Not.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, actor), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(control), Is.False);
        Assert.That(entityManager.GetComponentData<PlayerControllerBodySource>(control).SourceEntity, Is.EqualTo(actor));
    }

    [Test]
    public void CreateEntity_PushBoxAndWallMapToMovePushFacts()
    {
        var pushBox = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var wall = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(1, 0), RuntimeWorldEditorDirection.Down);

        Assert.That(entityManager.HasComponent<GridBlockerTag>(pushBox), Is.True);
        Assert.That(entityManager.HasComponent<PushableTag>(pushBox), Is.True);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(pushBox), Is.True);
        Assert.That(entityManager.HasComponent<GridBlockerTag>(wall), Is.True);
        Assert.That(entityManager.HasComponent<PushableTag>(wall), Is.False);
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(wall), Is.True);
    }

    [Test]
    public void MoveCommandBinding_IsGeneratedStaticConfig()
    {
        Assert.That(RuntimeWorldEditorUtility.TryGetMoveCommandBinding(out var binding), Is.True);
        Assert.That(binding.CommandId.Value, Is.EqualTo(RuntimeWorldEditorUtility.DebugMoveCommandId));
        Assert.That(binding.DefinitionId.Value, Is.EqualTo(3001UL));
        Assert.That(binding.RuntimeInputSlotId.Value, Is.EqualTo(BehaviorMovePushStaticIds.GridDisplacementInput.Value));
        Assert.That(binding.RequestTypeId.Value, Is.EqualTo(BehaviorMovePushRequestTypes.Move));
        Assert.That(binding.TargetBindingId.Value, Is.EqualTo(BehaviorCommandTargetBindings.Owner.Value));
    }

    [Test]
    public void MoveCommandBinding_DoesNotStoreDirectionOrRuntimeEntityValues()
    {
        var text = ReadFile("Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/BehaviorGeneratedCommandBindingCatalog.cs");

        Assert.That(text, Does.Not.Contain("GridDirection"));
        Assert.That(text, Does.Not.Contain("MoveDirection"));
        Assert.That(text, Does.Not.Contain("Right"));
        Assert.That(text, Does.Not.Contain("Left"));
        Assert.That(text, Does.Not.Contain("TargetEntity"));
        Assert.That(text, Does.Not.Contain("GridPosition"));
    }

    [Test]
    public void MoveSelected_CreatesBehaviorStartRequestWithoutMovingActor()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);

        var request = RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, actor, RuntimeWorldEditorDirection.Right);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.HasComponent<BehaviorStartRequest>(request), Is.True);
        var start = entityManager.GetComponentData<BehaviorStartRequest>(request);
        Assert.That(start.Owner, Is.EqualTo(actor));
        Assert.That(start.Anchor, Is.EqualTo(actor));
        Assert.That(RuntimeWorldEditorUtility.TryGetMoveCommandBinding(out var binding), Is.True);
        Assert.That(start.DefinitionId.Value, Is.EqualTo(binding.DefinitionId.Value));
        var target = entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(request);
        Assert.That(target.RequestTypeId.Value, Is.EqualTo(binding.RequestTypeId.Value));
        Assert.That(target.Target, Is.EqualTo(actor));
        Assert.That(entityManager.HasComponent<MoveDirection>(request), Is.True);
        Assert.That(entityManager.GetComponentData<MoveDirection>(request).Value, Is.EqualTo(GridDirection.Right));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void MoveSelected_RejectsPushBoxFixture()
    {
        var pushBox = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        var request = RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, pushBox, RuntimeWorldEditorDirection.Right);

        Assert.That(request, Is.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, pushBox), Is.False);
        Assert.That(RuntimeWorldEditorUtility.CanSetPlayerControllerBodySource(entityManager, pushBox), Is.False);
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void MoveSelected_RejectsWallFixture()
    {
        var wall = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(1, 0), RuntimeWorldEditorDirection.Right);

        var request = RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, wall, RuntimeWorldEditorDirection.Right);

        Assert.That(request, Is.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, wall), Is.False);
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void FullTick_CreatesTickDriverRequestOnly()
    {
        RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var request = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation));
        Assert.That(request.SourceId, Is.EqualTo(RuntimeWorldEditorUtility.DebugSourceId));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
    }

    [Test]
    public void ApplyPortGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var beforeGraphRequests = Count<GraphCreateRequest>();

        var request = RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, actor, RuntimeWorldEditorDirection.Right);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        var apply = entityManager.GetComponentData<GameplayEffectApplyRequest>(request);
        Assert.That(apply.SpecId.Value, Is.EqualTo(GameplayPortEffectSpecIds.Right.Value));
        Assert.That(apply.Target, Is.EqualTo(actor));
        Assert.That(apply.Source, Is.EqualTo(actor));
        Assert.That(apply.Instigator, Is.EqualTo(actor));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(beforeGraphRequests));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void ApplyPortGameplayEffect_RequiresDebugFixtureAndDirection()
    {
        var ordinary = entityManager.CreateEntity();
        entityManager.AddComponentData(ordinary, new GridPosition { Value = int2.zero });

        Assert.That(RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, ordinary, RuntimeWorldEditorDirection.Right), Is.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.ApplyPortGameplayEffect(entityManager, ordinary, RuntimeWorldEditorDirection.None), Is.EqualTo(Entity.Null));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void ApplyRopeableGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var beforeGraphRequests = Count<GraphCreateRequest>();

        var request = RuntimeWorldEditorUtility.ApplyRopeableGameplayEffect(entityManager, actor);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        var apply = entityManager.GetComponentData<GameplayEffectApplyRequest>(request);
        Assert.That(apply.SpecId.Value, Is.EqualTo(GameplayEffectStaticIds.Ropeable.Value));
        Assert.That(apply.Target, Is.EqualTo(actor));
        Assert.That(apply.Source, Is.EqualTo(actor));
        Assert.That(apply.Instigator, Is.EqualTo(actor));
        Assert.That(entityManager.HasBuffer<OwnedGameplayTag>(actor), Is.False);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(beforeGraphRequests));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void RemoveRopeableGameplayEffect_CreatesRemoveRequestWithoutDeletingActiveEffect()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var active = CreateActiveGameplayEffect(actor, GameplayEffectStaticIds.Ropeable);

        var request = RuntimeWorldEditorUtility.RemoveRopeableGameplayEffect(entityManager, actor);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GameplayEffectRemoveRequest>(request).ActiveEffect, Is.EqualTo(active));
        Assert.That(entityManager.Exists(active), Is.True);
        Assert.That(entityManager.GetComponentData<ActiveGameplayEffect>(active).State, Is.EqualTo(ActiveGameplayEffectState.Active));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void CreateRopeEdge_CreatesGraphCreateRequestOnlyWhenSelectionIsRopeable()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        AddOwnedTag(actor, GameplayEffectStaticIds.RopeableTag);
        AddOwnedTag(box, GameplayEffectStaticIds.RopeableTag);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, actor, out var actorSnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, box, out var boxSnapshot);
        selection.Add(actorSnapshot);
        selection.Add(boxSnapshot);

        var request = RuntimeWorldEditorUtility.CreateFirstSelectedRopeEdgeRequest(
            entityManager,
            selection,
            BehaviorRopeDefinitionRegistry.LengthTwoId);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        var definition = entityManager.GetComponentData<RopeEdgeDefinitionRef>(request);
        Assert.That(create.A, Is.EqualTo(actor));
        Assert.That(create.B, Is.EqualTo(box));
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(request), Is.True);
        Assert.That(definition.DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void CreateRopeEdge_RejectsMissingRopeableWithoutGraphRequest()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        AddOwnedTag(actor, GameplayEffectStaticIds.RopeableTag);

        var request = RuntimeWorldEditorUtility.CreateRopeEdgeRequest(entityManager, actor, box);

        Assert.That(request, Is.EqualTo(Entity.Null));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void DeleteRopeEdge_CreatesGraphDestroyRequestOnly()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = actor, B = box });
        entityManager.AddComponentData(edge, new RopeEdgeTag());

        var request = RuntimeWorldEditorUtility.DeleteRopeEdgeRequest(entityManager, edge);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void CreateForcedAdjacencyEdge_CreatesGraphCreateRequestWithoutPorts()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);

        var request = RuntimeWorldEditorUtility.CreateForcedAdjacencyConstraintEdgeRequest(entityManager, endpointA, endpointB);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(create.A, Is.EqualTo(endpointA));
        Assert.That(create.B, Is.EqualTo(endpointB));
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(request), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBuffer<OwnedGameplayTag>(), Is.EqualTo(0));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void CreateForcedAdjacencyEdge_AllowsExistingEndpointNeighborWithoutGraphAuthority()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);
        var other = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-2, 0), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());

        var request = RuntimeWorldEditorUtility.CreateForcedAdjacencyConstraintEdgeRequest(entityManager, endpointA, other);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(create.A, Is.EqualTo(endpointA));
        Assert.That(create.B, Is.EqualTo(other));
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(request), Is.True);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void DeleteForcedAdjacencyEdge_CreatesGraphDestroyRequestOnly()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());

        var request = RuntimeWorldEditorUtility.DeleteForcedAdjacencyConstraintEdgeRequest(entityManager, edge);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void ForcedAdjacencyClickTool_ClickEndpointsCreatesRequest()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);
        var state = new RuntimeWorldEditorState();
        state.SelectSlot(RuntimeWorldEditorSlot.ForcedAdjacencyConstraint);

        var first = RuntimeWorldEditorUtility.ClickForcedAdjacencyConstraintTool(entityManager, state, endpointA);
        var second = RuntimeWorldEditorUtility.ClickForcedAdjacencyConstraintTool(entityManager, state, endpointB);

        Assert.That(first, Is.EqualTo(Entity.Null));
        Assert.That(state.PendingForcedAdjacencyEndpoint, Is.EqualTo(Entity.Null));
        Assert.That(state.SelectedEntity, Is.EqualTo(endpointA));
        Assert.That(second, Is.Not.EqualTo(Entity.Null));
        var create = entityManager.GetComponentData<GraphCreateRequest>(second);
        Assert.That(create.A, Is.EqualTo(endpointA));
        Assert.That(create.B, Is.EqualTo(endpointB));
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(second), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void ForcedAdjacencyClickTool_ClickExistingPairDeletesLink()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());
        var state = new RuntimeWorldEditorState();
        state.SelectSlot(RuntimeWorldEditorSlot.ForcedAdjacencyConstraint);

        RuntimeWorldEditorUtility.ClickForcedAdjacencyConstraintTool(entityManager, state, endpointB);
        var request = RuntimeWorldEditorUtility.ClickForcedAdjacencyConstraintTool(entityManager, state, endpointA);

        Assert.That(request, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GraphDestroyRequest>(request).Edge, Is.EqualTo(edge));
        Assert.That(entityManager.HasComponent<GraphEdge>(edge), Is.True);
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(edge), Is.True);
        Assert.That(state.PendingForcedAdjacencyEndpoint, Is.EqualTo(Entity.Null));
    }

    [Test]
    public void ForcedAdjacencyClickTool_CancelClearsPendingWithoutRequest()
    {
        var endpoint = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var state = new RuntimeWorldEditorState();
        state.SelectSlot(RuntimeWorldEditorSlot.ForcedAdjacencyConstraint);

        RuntimeWorldEditorUtility.ClickForcedAdjacencyConstraintTool(entityManager, state, endpoint);
        state.CancelTransient();

        Assert.That(state.PendingForcedAdjacencyEndpoint, Is.EqualTo(Entity.Null));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphDestroyRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void ForcedAdjacencyInspection_ReadsUndirectedFactsWithoutWritingAuthority()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(-1, 0), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());
        var beforeGraphEdges = Count<GraphEdge>();

        var aInspection = RuntimeWorldEditorUtility.InspectForcedAdjacencyConstraints(entityManager, endpointA);
        var bInspection = RuntimeWorldEditorUtility.InspectForcedAdjacencyConstraints(entityManager, endpointB);

        Assert.That(aInspection.LinkCount, Is.EqualTo(1));
        Assert.That(aInspection.FirstNeighbor, Is.EqualTo(endpointB));
        Assert.That(aInspection.FirstEdge, Is.EqualTo(edge));
        Assert.That(bInspection.LinkCount, Is.EqualTo(1));
        Assert.That(bInspection.FirstNeighbor, Is.EqualTo(endpointA));
        Assert.That(bInspection.FirstEdge, Is.EqualTo(edge));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void ForcedAdjacencyTestScene_CreatesRequestsWithoutGraphAuthority()
    {
        var count = RuntimeWorldEditorUtility.CreateForcedAdjacencyConstraintTestScene(entityManager, new int2(5, 5));

        Assert.That(count, Is.EqualTo(4));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(2));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBuffer<OwnedGameplayTag>(), Is.EqualTo(0));
        using (var createQuery = entityManager.CreateEntityQuery(typeof(GraphCreateRequest)))
        using (var requests = createQuery.ToEntityArray(Allocator.Temp))
        {
            Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(requests[0]), Is.True);
            Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(requests[1]), Is.True);
        }

        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
        Assert.That((tick.Flags & TickPipelineFlags.BehaviorVm) != 0, Is.True);
        Assert.That((tick.Flags & TickPipelineFlags.Commit) != 0, Is.True);
    }

    [Test]
    public void RopeInspection_ReadsRopeFactsWithoutWritingAuthority()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(2, 0), RuntimeWorldEditorDirection.Right);
        AddOwnedTag(actor, GameplayEffectStaticIds.RopeableTag);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = actor, B = box });
        entityManager.AddComponentData(edge, new RopeEdgeTag());
        entityManager.AddComponentData(edge, new RopeEdgeDefinitionRef { DefinitionId = BehaviorRopeDefinitionRegistry.LengthTwoId });
        var request = CreateMoveRequest(actor, RuntimeWorldEditorDirection.Right);
        entityManager.AddBuffer<BehaviorTraceRecord>(request).Add(new BehaviorTraceRecord
        {
            Kind = BehaviorTraceKind.Unresolved,
            Detail = new FixedString64Bytes("RopeUnstableWithinBudget")
        });
        var beforeGraphEdges = Count<GraphEdge>();
        var beforeApplyRequests = Count<GameplayEffectApplyRequest>();

        var inspection = RuntimeWorldEditorUtility.InspectRopes(entityManager, actor);

        Assert.That(inspection.SelectedHasRopeable, Is.True);
        Assert.That(inspection.RopeEdgeCount, Is.EqualTo(1));
        Assert.That(inspection.FirstEdge.Edge, Is.EqualTo(edge));
        Assert.That(inspection.FirstEdge.CurrentLengthCells, Is.EqualTo(2));
        Assert.That(inspection.FirstEdge.MaxLengthCells, Is.EqualTo(2));
        Assert.That(inspection.FirstEdge.DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(inspection.LatestRopeTraceKind, Is.EqualTo(BehaviorTraceKind.Unresolved));
        Assert.That(inspection.LatestRopeTraceDetail.ToString(), Is.EqualTo("RopeUnstableWithinBudget"));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeGraphEdges));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(beforeApplyRequests));
    }

    [Test]
    public void RopeTestScene_CreatesRequestsWithoutGraphOrTagAuthority()
    {
        var count = RuntimeWorldEditorUtility.CreateRopeTestScene(entityManager, new int2(5, 5));

        Assert.That(count, Is.EqualTo(4));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(3));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(2));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBuffer<OwnedGameplayTag>(), Is.EqualTo(0));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
        Assert.That((tick.Flags & TickPipelineFlags.BehaviorVm) != 0, Is.True);
        Assert.That((tick.Flags & TickPipelineFlags.Commit) != 0, Is.True);
    }

    [Test]
    public void LayoutRopeRelations_PlaceCreatesGeAndGraphRequestsOnly()
    {
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "rope-layout",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    OffsetX = 0,
                    OffsetY = 0,
                    ActiveSpecIds = new System.Collections.Generic.List<ulong> { GameplayEffectStaticIds.Ropeable.Value }
                },
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "PushBox",
                    OffsetX = 1,
                    OffsetY = 0,
                    ActiveSpecIds = new System.Collections.Generic.List<ulong> { GameplayEffectStaticIds.Ropeable.Value }
                }
            },
            RopeRelations = new System.Collections.Generic.List<RuntimeWorldEditorLayoutRopeRelationEntry>
            {
                new RuntimeWorldEditorLayoutRopeRelationEntry
                {
                    AOffsetX = 0,
                    AOffsetY = 0,
                    BOffsetX = 1,
                    BOffsetY = 0,
                    DefinitionId = BehaviorRopeDefinitionRegistry.LengthTwoId.Value
                }
            }
        };

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(3, 4));

        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(2));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        var request = GetSingleEntity<GraphCreateRequest>();
        Assert.That(entityManager.HasComponent<RopeEdgeTag>(request), Is.True);
        Assert.That(entityManager.GetComponentData<RopeEdgeDefinitionRef>(request).DefinitionId.Value, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void SaveLayout_PreservesSelectedRopeRelationDebugDataWithoutWritingAuthority()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 2), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(3, 2), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = actor, B = box });
        entityManager.AddComponentData(edge, new RopeEdgeTag());
        entityManager.AddComponentData(edge, new RopeEdgeDefinitionRef { DefinitionId = BehaviorRopeDefinitionRegistry.LengthTwoId });
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, actor, out var actorSnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, box, out var boxSnapshot);
        selection.Add(actorSnapshot);
        selection.Add(boxSnapshot);
        var directory = System.IO.Path.Combine(Application.temporaryCachePath, "runtime-world-editor-tests-rope-layouts");

        if (System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.Delete(directory, true);
        }

        var saved = RuntimeWorldEditorUtility.SaveLayout(entityManager, selection, directory, "rope", out var path, out var reason);
        var loaded = RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var loadReason);

        Assert.That(saved, Is.True, reason);
        Assert.That(loaded, Is.True, loadReason);
        Assert.That(document.RopeRelations.Count, Is.EqualTo(1));
        Assert.That(document.RopeRelations[0].DefinitionId, Is.EqualTo(BehaviorRopeDefinitionRegistry.LengthTwoId.Value));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void LayoutForcedAdjacencyRelations_PlaceCreatesGraphRequestsOnly()
    {
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "forced-adjacency-layout",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    OffsetX = 0,
                    OffsetY = 0
                },
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "PushBox",
                    OffsetX = -1,
                    OffsetY = 0
                }
            },
            ForcedAdjacencyRelations = new System.Collections.Generic.List<RuntimeWorldEditorLayoutForcedAdjacencyRelationEntry>
            {
                new RuntimeWorldEditorLayoutForcedAdjacencyRelationEntry
                {
                    AOffsetX = 0,
                    AOffsetY = 0,
                    BOffsetX = -1,
                    BOffsetY = 0
                }
            }
        };

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(5, 5));

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        var request = GetSingleEntity<GraphCreateRequest>();
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(request), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void LegacySnakeTendonRelations_PlaceCreatesForcedAdjacencyGraphRequestsOnly()
    {
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "legacy-forced-adjacency-layout",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    OffsetX = 0,
                    OffsetY = 0
                },
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "PushBox",
                    OffsetX = -1,
                    OffsetY = 0
                }
            },
            SnakeTendonRelations = new System.Collections.Generic.List<RuntimeWorldEditorLayoutSnakeTendonRelationEntry>
            {
                new RuntimeWorldEditorLayoutSnakeTendonRelationEntry
                {
                    LeaderOffsetX = 0,
                    LeaderOffsetY = 0,
                    FollowerOffsetX = -1,
                    FollowerOffsetY = 0
                }
            }
        };

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(5, 5));

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        var request = GetSingleEntity<GraphCreateRequest>();
        Assert.That(entityManager.HasComponent<ForcedAdjacencyConstraintEdgeTag>(request), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
    }

    [Test]
    public void SaveLayout_PreservesSelectedForcedAdjacencyRelationDebugDataWithoutWritingAuthority()
    {
        var endpointA = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 2), RuntimeWorldEditorDirection.Right);
        var endpointB = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 2), RuntimeWorldEditorDirection.Right);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = endpointA, B = endpointB });
        entityManager.AddComponentData(edge, new ForcedAdjacencyConstraintEdgeTag());
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, endpointA, out var endpointASnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, endpointB, out var endpointBSnapshot);
        selection.Add(endpointASnapshot);
        selection.Add(endpointBSnapshot);
        var directory = System.IO.Path.Combine(Application.temporaryCachePath, "runtime-world-editor-tests-forced-adjacency-layouts");

        if (System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.Delete(directory, true);
        }

        var saved = RuntimeWorldEditorUtility.SaveLayout(entityManager, selection, directory, "forced-adjacency", out var path, out var reason);
        var loaded = RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var loadReason);
        var json = System.IO.File.ReadAllText(path);

        Assert.That(saved, Is.True, reason);
        Assert.That(loaded, Is.True, loadReason);
        Assert.That(document.ForcedAdjacencyRelations.Count, Is.EqualTo(1));
        Assert.That(document.ForcedAdjacencyRelations[0].AOffsetX, Is.EqualTo(1));
        Assert.That(document.ForcedAdjacencyRelations[0].BOffsetX, Is.EqualTo(0));
        Assert.That(json.Contains("ForcedAdjacencyRelations"), Is.True);
        Assert.That(json.Contains("SnakeTendonRelations"), Is.False);
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void Inspection_ReadsOwnedPortTagsAndHardEdgesWithoutWritingFacts()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var box = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Left);
        var tags = entityManager.AddBuffer<OwnedGameplayTag>(actor);
        tags.Add(new OwnedGameplayTag { Tag = GameplayPortTagIds.Right, Count = 1 });
        tags.Add(new OwnedGameplayTag { Tag = GameplayPortTagIds.Up, Count = 1 });
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = actor, B = box });
        entityManager.AddComponentData(edge, new HardEdgeTag());
        var beforeRequests = Count<GameplayEffectApplyRequest>();
        var beforeEdges = Count<GraphEdge>();

        var inspection = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(inspection.Selected.OwnedPortDirections.ToString(), Is.EqualTo("Right,Up"));
        Assert.That(inspection.Selected.HardEdgeCount, Is.EqualTo(1));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(beforeRequests));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(beforeEdges));
    }

    [Test]
    public void LayoutPortDirectionPlacesApplyRequestWithoutGraphAuthority()
    {
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "port layout",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    ActiveSpecIds = new System.Collections.Generic.List<ulong> { GameplayPortEffectSpecIds.Right.Value }
                }
            }
        };

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, int2.zero);
        var actor = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, int2.zero);
        var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(actor);

        Assert.That(metadata.Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.Actor));

        var requestEntity = FindGameplayEffectApplyRequestFor(actor, GameplayPortEffectSpecIds.Right);
        Assert.That(requestEntity, Is.Not.EqualTo(Entity.Null));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        using var tickQuery = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var tick = entityManager.GetComponentData<TickDriverRequest>(tickQuery.GetSingletonEntity());
        Assert.That((tick.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
    }

    [Test]
    public void LayoutPortRoundTrip_RebuildsApplyRequestFromActiveGameplayEffect()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        CreateActiveGameplayEffect(actor, GameplayPortEffectSpecIds.Up);

        var selection = new RuntimeWorldEditorSelectionSet();
        Assert.That(RuntimeWorldEditorUtility.TrySnapshot(entityManager, actor, out var snapshot), Is.True);
        Assert.That(snapshot.ActiveSpecIds, Is.Not.Null);
        Assert.That(snapshot.ActiveSpecIds.Count, Is.EqualTo(1));
        Assert.That(snapshot.ActiveSpecIds[0].Value, Is.EqualTo(GameplayPortEffectSpecIds.Up.Value));
        selection.Add(snapshot);
        var document = selection.ToLayoutDocument("port-roundtrip");

        Assert.That(document.Entries.Count, Is.EqualTo(1));
        Assert.That(document.Entries[0].ActiveSpecIds, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Up.Value }));

        entityManager.DestroyEntity(actor);
        var beforeApply = Count<GameplayEffectApplyRequest>();

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(5, 5));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(5, 5));

        Assert.That(placed, Is.Not.EqualTo(Entity.Null));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Up), Is.Not.EqualTo(Entity.Null));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(beforeApply + 1));
    }

    [Test]
    public void LayoutMultiPortRoundTrip_PreservesAllActiveSpecIds()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        CreateActiveGameplayEffect(actor, GameplayPortEffectSpecIds.Right);
        CreateActiveGameplayEffect(actor, GameplayPortEffectSpecIds.Up);

        var selection = new RuntimeWorldEditorSelectionSet();
        Assert.That(RuntimeWorldEditorUtility.TrySnapshot(entityManager, actor, out var snapshot), Is.True);
        var snapshotSpecIdValues = new System.Collections.Generic.List<ulong>();
        for (var i = 0; i < snapshot.ActiveSpecIds.Count; i++)
        {
            snapshotSpecIdValues.Add(snapshot.ActiveSpecIds[i].Value);
        }
        Assert.That(snapshotSpecIdValues, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Right.Value, GameplayPortEffectSpecIds.Up.Value }));
        selection.Add(snapshot);
        var document = selection.ToLayoutDocument("multi-port");

        Assert.That(document.Entries.Count, Is.EqualTo(1));
        Assert.That(document.Entries[0].ActiveSpecIds, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Right.Value, GameplayPortEffectSpecIds.Up.Value }));

        entityManager.DestroyEntity(actor);
        var beforeApply = Count<GameplayEffectApplyRequest>();

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(5, 5));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(5, 5));

        Assert.That(placed, Is.Not.EqualTo(Entity.Null));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Right), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Up), Is.Not.EqualTo(Entity.Null));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(beforeApply + 2));
    }

    [Test]
    public void LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort()
    {
        var path = WriteLayoutJson("legacy-single-port", @"{
  ""Name"": ""legacy-port"",
  ""Entries"": [
    {
      ""Kind"": ""Actor"",
      ""EffectKind"": ""TemporaryPort"",
      ""PortDirection"": ""Down""
    }
  ]
}");
        Assert.That(RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var reason), Is.True, reason);
        Assert.That(document.Entries[0].ActiveSpecIds, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Down.Value }));

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(2, 3));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(2, 3));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Down), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void LayoutLegacyPortDirectionsListLoadsAsMultiPort()
    {
        var path = WriteLayoutJson("legacy-multi-port", @"{
  ""Name"": ""legacy-multi-port"",
  ""Entries"": [
    {
      ""Kind"": ""Actor"",
      ""EffectKind"": ""TemporaryPort"",
      ""PortDirections"": [""Right"", ""Up""]
    }
  ]
}");
        Assert.That(RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var reason), Is.True, reason);
        Assert.That(document.Entries[0].ActiveSpecIds, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Right.Value, GameplayPortEffectSpecIds.Up.Value }));

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(7, 8));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(7, 8));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Right), Is.Not.EqualTo(Entity.Null));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, GameplayPortEffectSpecIds.Up), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void LayoutLegacyKindFieldLoadsAsClassId()
    {
        var path = WriteLayoutJson("legacy-kind-field", @"{
  ""Name"": ""legacy-kind-field"",
  ""Entries"": [
    {
      ""Kind"": ""PushBox"",
      ""OffsetX"": 0,
      ""OffsetY"": 0,
      ""Direction"": ""Right""
    }
  ]
}");
        Assert.That(RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var reason), Is.True, reason);
        Assert.That(document.Entries[0].ClassId, Is.EqualTo("PushBox"));

        var placed = RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, int2.zero);
        var entity = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, int2.zero);

        Assert.That(placed, Is.EqualTo(1));
        Assert.That(entity, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.PushBox));
        Assert.That(entityManager.HasComponent<PushableTag>(entity), Is.True);
    }

    [Test]
    public void LayoutNonPortGameplayEffectSpecIdRoundTrip()
    {
        var testSpecId = new GameplayEffectSpecId { Value = 999001UL };
        GameplayEffectStaticSpecRegistry.Register(new GameplayEffectSpec
        {
            Id = testSpecId,
            DurationTicks = 0,
            Priority = 0,
            GrantedTags = null,
            Modifiers = null
        });

        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "non-port",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    ActiveSpecIds = new System.Collections.Generic.List<ulong> { testSpecId.Value }
                }
            }
        };

        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(3, 3));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(3, 3));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, testSpecId), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void LayoutSkipsUnregisteredSpecId()
    {
        var unregistered = new GameplayEffectSpecId { Value = 999999UL };
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "unregistered",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry
                {
                    ClassId = "Actor",
                    ActiveSpecIds = new System.Collections.Generic.List<ulong> { unregistered.Value }
                }
            }
        };

        var beforeApply = Count<GameplayEffectApplyRequest>();
        RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(4, 4));
        var placed = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(4, 4));

        Assert.That(placed, Is.Not.EqualTo(Entity.Null));
        Assert.That(FindGameplayEffectApplyRequestFor(placed, unregistered), Is.EqualTo(Entity.Null));
        Assert.That(Count<GameplayEffectApplyRequest>(), Is.EqualTo(beforeApply));
    }

    private Entity CreateActiveGameplayEffect(Entity target, GameplayEffectSpecId specId)
    {
        var active = entityManager.CreateEntity();
        entityManager.AddComponentData(active, new ActiveGameplayEffect
        {
            ActiveEffectId = unchecked((ulong)active.Index),
            SpecId = specId,
            Source = target,
            Instigator = target,
            Target = target,
            StartTick = 0u,
            ExpireTick = 0u,
            State = ActiveGameplayEffectState.Active
        });
        return active;
    }

    private void AddOwnedTag(Entity target, GameplayTagId tag)
    {
        var buffer = entityManager.HasBuffer<OwnedGameplayTag>(target)
            ? entityManager.GetBuffer<OwnedGameplayTag>(target)
            : entityManager.AddBuffer<OwnedGameplayTag>(target);
        buffer.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
    }

    private static string WriteLayoutJson(string name, string json)
    {
        var directory = System.IO.Path.Combine(Application.temporaryCachePath, "runtime-world-editor-tests-layouts");

        if (!System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.CreateDirectory(directory);
        }

        var path = System.IO.Path.Combine(directory, name + ".dgentitylayout.json");
        System.IO.File.WriteAllText(path, json);
        return path;
    }

    private Entity FindGameplayEffectApplyRequestFor(Entity target, GameplayEffectSpecId specId)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GameplayEffectApplyRequest));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var apply = entityManager.GetComponentData<GameplayEffectApplyRequest>(entities[i]);

            if (apply.Target == target && apply.SpecId.Value == specId.Value)
            {
                return entities[i];
            }
        }

        return Entity.Null;
    }

    [Test]
    public void PlaceLayout_LoadsLegacyBallAsPushBox()
    {
        var document = new RuntimeWorldEditorLayoutDocument
        {
            Name = "legacy",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry { ClassId = "Ball", OffsetX = 0, OffsetY = 0 }
            }
        };

        var placed = RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, int2.zero);
        var entity = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, int2.zero);

        Assert.That(placed, Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.PushBox));
        Assert.That(entityManager.HasComponent<GridBlockerTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<PushableTag>(entity), Is.True);
    }

    [Test]
    public void MovePushInspection_ReadsSelectedFactsAndRequestsWithoutWritingFacts()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var pushBox = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        var move = CreateMoveRequest(actor, RuntimeWorldEditorDirection.Right);
        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Succeeded,
            ReasonId = BehaviorMovePushResultReasons.PushRequestCreated,
            TerminalTick = 1
        });
        var push = CreatePushRequest(pushBox, move);
        var beforeGridPosition = Count<GridPosition>();
        var beforeBodyOwner = Count<BodyMemberOwner<RigidBodyScopeTag>>();
        var beforeBehaviorRequest = Count<BehaviorRequest>();

        var inspection = RuntimeWorldEditorUtility.InspectMovePush(entityManager, actor);

        Assert.That(inspection.Selected.Exists, Is.True);
        Assert.That(inspection.Selected.HasGridPosition, Is.True);
        Assert.That(inspection.Selected.HasGridBlocker, Is.True);
        Assert.That(inspection.Selected.HasRigidBodyMemberOwner, Is.True);
        Assert.That(inspection.LatestMove.Entity, Is.EqualTo(move));
        Assert.That(inspection.LatestMove.HasTerminal, Is.True);
        Assert.That(inspection.LatestMove.TerminalReason, Is.EqualTo(BehaviorMovePushResultReasons.PushRequestCreated));
        Assert.That(inspection.LatestPush.Entity, Is.EqualTo(push));
        Assert.That(inspection.LatestPush.HasReadyTick, Is.True);
        Assert.That(inspection.LatestPush.Direction, Is.EqualTo(new int2(1, 0)));
        Assert.That(Count<GridPosition>(), Is.EqualTo(beforeGridPosition));
        Assert.That(Count<BodyMemberOwner<RigidBodyScopeTag>>(), Is.EqualTo(beforeBodyOwner));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(beforeBehaviorRequest));
    }

    [Test]
    public void SelectRectangle_SelectsInclusiveGridRange()
    {
        var a = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var b = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 1), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(3, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();

        var count = RuntimeWorldEditorUtility.SelectRectangle(entityManager, selection, new int2(1, 1), new int2(0, 0), false);

        Assert.That(count, Is.EqualTo(2));
        Assert.That(selection.Entities, Does.Contain(a));
        Assert.That(selection.Entities, Does.Contain(b));
    }

    [Test]
    public void CopySelectionTo_RecreatesKindsAtTargetAnchor()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(4, 5), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(5, 5), RuntimeWorldEditorDirection.Up);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, first, out var firstSnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, second, out var secondSnapshot);
        selection.Add(firstSnapshot);
        selection.Add(secondSnapshot);

        var copied = RuntimeWorldEditorUtility.CopySelectionTo(entityManager, selection, new int2(10, 10));

        Assert.That(copied, Is.EqualTo(2));
        Assert.That(RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(10, 10)), Is.Not.EqualTo(Entity.Null));
        var copiedSecond = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(11, 10));
        Assert.That(copiedSecond, Is.Not.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(copiedSecond).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.PushBox));
    }

    [Test]
    public void MoveSelectionTo_MovesDebugFixturesAndUpdatesSelectionSnapshots()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(4, 5), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(5, 5), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, first, out var firstSnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, second, out var secondSnapshot);
        selection.Add(firstSnapshot);
        selection.Add(secondSnapshot);

        var moved = RuntimeWorldEditorUtility.MoveSelectionTo(entityManager, selection, new int2(1, 2));

        Assert.That(moved, Is.EqualTo(2));
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(1, 2)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(2, 2)));
        Assert.That(selection.Snapshots()[0].Cell.x, Is.EqualTo(1));
    }

    [Test]
    public void LayoutDocument_SavesLoadsAndPlacesStructure()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 2), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(3, 2), RuntimeWorldEditorDirection.Down);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, first, out var firstSnapshot);
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, second, out var secondSnapshot);
        selection.Add(firstSnapshot);
        selection.Add(secondSnapshot);
        var directory = System.IO.Path.Combine(Application.temporaryCachePath, "runtime-world-editor-tests");
        if (System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.Delete(directory, true);
        }

        var saved = RuntimeWorldEditorUtility.SaveLayout(entityManager, selection, directory, "sample layout", out var path, out var reason);
        var loaded = RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var loadReason);
        var placed = RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(8, 9));

        Assert.That(saved, Is.True, reason);
        Assert.That(loaded, Is.True, loadReason);
        Assert.That(placed, Is.EqualTo(2));
        Assert.That(RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(8, 9)), Is.Not.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(9, 9)), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void SaveLayout_RefreshesStaleSnapshotsBeforeSerialization()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);

        var selection = new RuntimeWorldEditorSelectionSet();
        Assert.That(RuntimeWorldEditorUtility.TrySnapshot(entityManager, actor, out var staleSnapshot), Is.True);
        Assert.That(staleSnapshot.ActiveSpecIds, Is.Not.Null);
        Assert.That(staleSnapshot.ActiveSpecIds.Count, Is.EqualTo(0));
        selection.Add(staleSnapshot);

        CreateActiveGameplayEffect(actor, GameplayPortEffectSpecIds.Down);

        var directory = System.IO.Path.Combine(Application.temporaryCachePath, "runtime-world-editor-tests-refresh");
        if (System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.Delete(directory, true);
        }

        var saved = RuntimeWorldEditorUtility.SaveLayout(entityManager, selection, directory, "refresh", out var path, out var reason);
        Assert.That(saved, Is.True, reason);
        var json = System.IO.File.ReadAllText(path);
        Assert.That(json.Contains("ActiveSpecIds"), Is.True);
        Assert.That(json.Contains("EffectKind"), Is.False);
        Assert.That(json.Contains("PortDirection"), Is.False);
        Assert.That(json.Contains("PortDirections"), Is.False);

        Assert.That(RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var loadReason), Is.True, loadReason);
        Assert.That(document.Entries.Count, Is.EqualTo(1));
        Assert.That(document.Entries[0].ActiveSpecIds, Is.EquivalentTo(new[] { GameplayPortEffectSpecIds.Down.Value }));
    }

    [Test]
    public void BuildGhostCells_ShowsBuildSelectionAndLoadedLayout()
    {
        var state = new RuntimeWorldEditorState();
        state.SetHoverCell(new int2(4, 2));
        state.SelectSlot(RuntimeWorldEditorSlot.PushBox);

        var buildGhosts = RuntimeWorldEditorUtility.BuildGhostCells(state);

        state.LoadLayout(new RuntimeWorldEditorLayoutDocument
        {
            Name = "sample",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry { ClassId = "Actor", OffsetX = 0, OffsetY = 0 },
                new RuntimeWorldEditorLayoutEntry { ClassId = "Ball", OffsetX = 1, OffsetY = 0 }
            }
        }, "sample");
        var layoutGhosts = RuntimeWorldEditorUtility.BuildGhostCells(state);

        Assert.That(buildGhosts.Count, Is.EqualTo(1));
        Assert.That(buildGhosts[0].Cell, Is.EqualTo(new int2(4, 2)));
        Assert.That(layoutGhosts.Count, Is.EqualTo(2));
        Assert.That(layoutGhosts.Exists(item => math.all(item.Cell == new int2(5, 2))), Is.True);
    }

    [Test]
    public void DeleteSelection_CreatesLifecycleRequestsWithoutDestroyingDirectly()
    {
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, entity, out var snapshot);
        selection.Add(snapshot);

        var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntity(entityManager, selection, Entity.Null);

        Assert.That(count, Is.EqualTo(1));
        Assert.That(entityManager.Exists(entity), Is.True);
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(1));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));

        destroySystem.Update();

        Assert.That(entityManager.Exists(entity), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(selection.Count, Is.EqualTo(0));
    }

    [Test]
    public void DeleteSelection_CanQueueCleanupRequestForKeyboardCrud()
    {
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, entity, out var snapshot);
        selection.Add(snapshot);

        var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntityAndRequestCleanup(entityManager, selection, Entity.Null);

        Assert.That(count, Is.EqualTo(1));
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(1));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var request = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That((request.Flags & TickPipelineFlags.Cleanup) != 0, Is.True);
        Assert.That((request.Flags & TickPipelineFlags.ActiveGameplay) != 0, Is.True);
        Assert.That(request.SourceId, Is.EqualTo(RuntimeWorldEditorUtility.DebugSourceId));
    }

    [Test]
    public void DeleteSelection_DoesNotQueueCleanupWhenNothingIsSelectedOrHovered()
    {
        var selection = new RuntimeWorldEditorSelectionSet();

        var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntityAndRequestCleanup(entityManager, selection, Entity.Null);

        Assert.That(count, Is.EqualTo(0));
        Assert.That(Count<RuntimeDebugDestroyEntityRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void DeleteSelection_CleanupRequestMarksPendingWithoutAdvancingTick()
    {
        var driverSystem = world.CreateSystemManaged<SimulationTickDriverSystem>();
        var tickSystem = world.CreateSystemManaged<SimulationTickSystem>();
        var commitGroup = world.GetOrCreateSystemManaged<TickCommitSystemGroup>();
        commitGroup.AddSystemToUpdateList(destroySystem);
        commitGroup.AddSystemToUpdateList(world.CreateSystemManaged<DeferredDestroySystem>());
        commitGroup.SortSystems();
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, entity, out var snapshot);
        selection.Add(snapshot);

        RuntimeWorldEditorUtility.DeleteSelectionOrEntityAndRequestCleanup(entityManager, selection, Entity.Null);
        driverSystem.Update();
        tickSystem.Update();
        commitGroup.Update();

        Assert.That(entityManager.Exists(entity), Is.True);
        Assert.That(entityManager.HasComponent<PendingDestroy>(entity), Is.True);
        Assert.That(entityManager.GetComponentData<PendingDestroy>(entity).RequestedTick, Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<DestroyOnTick>(entity).Value, Is.EqualTo(1));
        Assert.That(entityManager.GetComponentData<SimulationTick>(GetSingletonEntity<SimulationTick>()).Value, Is.EqualTo(0));
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private Entity GetSingletonEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.GetSingletonEntity();
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int CountBuffer<T>() where T : unmanaged, IBufferElementData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private bool HasPlayerControllerBodySource(Entity source)
    {
        using var query = entityManager.CreateEntityQuery(typeof(PlayerControllerBodySource));
        using var controls = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < controls.Length; i++)
        {
            if (entityManager.GetComponentData<PlayerControllerBodySource>(controls[i]).SourceEntity == source)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasRigidBodySourceDeclareRequest(Entity source)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodySourceGrantRequest<RigidBodyScopeTag>));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            if (entityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(requests[i]).Source == source)
            {
                return true;
            }
        }

        return false;
    }

    private Entity CreatePushRequest(Entity target, Entity source)
    {
        var sourceRequest = entityManager.GetComponentData<BehaviorRequest>(source);
        var push = entityManager.CreateEntity();
        entityManager.AddComponentData(push, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = RuntimeWorldEditorUtility.BehaviorRuntimeId },
                LocalSequence = sourceRequest.RequestId.LocalSequence + 1
            },
            Target = target,
            RequestTypeId = BehaviorMovePushRequestTypes.PushRequest,
            CreatedTick = 1
        });
        entityManager.AddComponentData(push, new BehaviorRequestReadyTick { ReadyTick = 2 });
        entityManager.AddComponentData(push, new BehaviorPushRequestInput
        {
            Direction = new int2(1, 0),
            SourceEntity = source,
            SourceRequestId = sourceRequest.RequestId
        });
        return push;
    }

    private Entity CreateMoveRequest(Entity actor, RuntimeWorldEditorDirection direction)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = RuntimeWorldEditorUtility.BehaviorRuntimeId },
                LocalSequence = 1
            },
            Actor = actor,
            Target = actor,
            RequestTypeId = BehaviorMovePushRequestTypes.MoveRequest,
            CreatedTick = 1,
            Priority = 1
        });
        entityManager.AddComponentData(request, new MoveDirection
        {
            Value = direction == RuntimeWorldEditorDirection.Left ? GridDirection.Left : GridDirection.Right
        });
        return request;
    }

    private static string ReadFile(string path)
    {
        return System.IO.File.ReadAllText(path);
    }
}
#endif
