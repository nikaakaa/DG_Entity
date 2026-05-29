#if UNITY_EDITOR || DEVELOPMENT_BUILD
using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;

public sealed class MovePushDebugPlayerControlTests
{
    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("MovePushDebugPlayerControlTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void DirectionInput_MapsWasdAndArrowDirections()
    {
        AssertDirection(new MovePushDebugPlayerControlInputState { Right = true }, RuntimeWorldEditorDirection.Right);
        AssertDirection(new MovePushDebugPlayerControlInputState { Left = true }, RuntimeWorldEditorDirection.Left);
        AssertDirection(new MovePushDebugPlayerControlInputState { Up = true }, RuntimeWorldEditorDirection.Up);
        AssertDirection(new MovePushDebugPlayerControlInputState { Down = true }, RuntimeWorldEditorDirection.Down);
    }

    [Test]
    public void DirectionInput_ReturnsFalseWhenNoMoveKeyIsPressed()
    {
        var resolved = MovePushDebugPlayerControlUtility.TryResolveDirection(default, out var direction);

        Assert.That(resolved, Is.False);
        Assert.That(direction, Is.EqualTo(RuntimeWorldEditorDirection.None));
    }

    [Test]
    public void Diagnostics_AreDisabledByDefault()
    {
        var playerControl = new UnityEngine.GameObject("MovePushDebugPlayerControlTest").AddComponent<MovePushDebugPlayerControl>();

        try
        {
            Assert.That(playerControl.DebugEnabled, Is.True);
            Assert.That(playerControl.LogInputDiagnostics, Is.False);
            Assert.That(MovePushDebugPlayerControlUtility.LogDiagnostics, Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(playerControl.gameObject);
        }
    }

    [Test]
    public void DebugSwitch_IsEnabledByDefault()
    {
        var playerControl = new UnityEngine.GameObject("MovePushDebugPlayerControlTest").AddComponent<MovePushDebugPlayerControl>();

        try
        {
            Assert.That(playerControl.DebugEnabled, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(playerControl.gameObject);
        }
    }

    [Test]
    public void TryMove_WithoutPlayerControllerBodySourceCreatesNoRequests()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RemoveAllPlayerControllerBodySources();
        RemoveAllTickDriverRequests();

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, true);

        Assert.That(result.FoundActor, Is.False);
        Assert.That(result.FailureReason, Is.EqualTo(MovePushDebugPlayerControlFailureReason.NoPlayerControllerBodySource));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void TryMove_PlayerControllerBodySourceCreatesBehaviorStartRequestWithoutMovingActor()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);
        RemoveAllTickDriverRequests();

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, false);

        Assert.That(result.Actor, Is.EqualTo(actor));
        Assert.That(result.BehaviorStartRequest, Is.Not.EqualTo(Entity.Null));
        Assert.That(result.TickRequest, Is.EqualTo(Entity.Null));
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
        AssertBehaviorStartFor(result.BehaviorStartRequest, actor, GridDirection.Right);
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void TryMove_RepairsDebugActorBodyOwnerBeforeCreatingMoveRequest()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);
        entityManager.RemoveComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor);

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, false);

        Assert.That(result.Actor, Is.EqualTo(actor));
        Assert.That(result.BehaviorStartRequest, Is.Not.EqualTo(Entity.Null));
        Assert.That(result.FailureReason, Is.EqualTo(MovePushDebugPlayerControlFailureReason.None));
        Assert.That(entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor), Is.True);
        Assert.That(entityManager.GetComponentData<GridPosition>(actor).Value, Is.EqualTo(new int2(0, 0)));
    }

    [Test]
    public void TryMove_AutoFullTickCreatesOnlyTickDriverRequest()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Left, true);

        Assert.That(result.CreatedBehaviorStartRequest, Is.True);
        Assert.That(result.CreatedTickRequest, Is.True);
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var request = entityManager.GetComponentData<TickDriverRequest>(query.GetSingletonEntity());
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation));
        Assert.That(request.SourceId, Is.EqualTo(RuntimeWorldEditorUtility.DebugSourceId));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
    }

    [Test]
    public void TryMove_MultiplePlayerControllerBodySourcesCreateBehaviorStartForEachActor()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, first);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, second);

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Up, true);

        Assert.That(result.FoundActor, Is.True);
        Assert.That(result.BehaviorStartRequestCount, Is.EqualTo(2));
        Assert.That(result.CreatedTickRequest, Is.True);
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(2));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        AssertBehaviorStartFor(first, GridDirection.Up);
        AssertBehaviorStartFor(second, GridDirection.Up);
        Assert.That(entityManager.GetComponentData<GridPosition>(first).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(second).Value, Is.EqualTo(new int2(2, 0)));
    }

    [Test]
    public void TryMove_StableIdFilterMovesOnlyMatchingPlayerControllerBodySource()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(2, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, first);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, second);
        var stableId = entityManager.GetComponentData<StableEntityId>(second).Value;

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, stableId, RuntimeWorldEditorDirection.Left, true);

        Assert.That(result.Actor, Is.EqualTo(second));
        Assert.That(result.BehaviorStartRequestCount, Is.EqualTo(1));
        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        AssertBehaviorStartFor(second, GridDirection.Left);
    }

    [Test]
    public void PendingMovePushChainFullTick_ArmRunnerRecordsNextInterval()
    {
        var state = default(MovePushDebugPlayerControlChainTickState);

        MovePushDebugPlayerControlUtility.ArmPendingMovePushFullTickRunner(ref state, 1f, 0.5f);

        Assert.That(state.IsActive, Is.True);
        Assert.That(state.NextFullTickTime, Is.EqualTo(1.5f).Within(0.0001f));
    }

    [Test]
    public void PendingMovePushChainFullTick_WaitsForConfiguredInterval()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        CreateRequest(actor, BehaviorMovePushRequestTypes.MoveRequest);
        RemoveAllTickDriverRequests();
        var state = default(MovePushDebugPlayerControlChainTickState);
        MovePushDebugPlayerControlUtility.ArmPendingMovePushFullTickRunner(ref state, 1f, 0.5f);

        var created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
            entityManager,
            ref state,
            1.25f,
            0.5f,
            out var tickRequest,
            out var reason);

        Assert.That(created, Is.False);
        Assert.That(tickRequest, Is.EqualTo(Entity.Null));
        Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonWaitingForInterval));
        Assert.That(state.IsActive, Is.True);
        Assert.That(state.NextFullTickTime, Is.EqualTo(1.5f).Within(0.0001f));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void PendingMovePushChainFullTick_CreatesTickRequestWhileMovePushRequestIsPending()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var move = CreateRequest(actor, BehaviorMovePushRequestTypes.MoveRequest);
        var state = new MovePushDebugPlayerControlChainTickState
        {
            IsActive = true,
            NextFullTickTime = 1.5f
        };

        var created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
            entityManager,
            ref state,
            1.5f,
            0.5f,
            out var tickRequest,
            out var reason);

        Assert.That(created, Is.True);
        Assert.That(tickRequest, Is.Not.EqualTo(Entity.Null));
        Assert.That(state.IsActive, Is.True);
        Assert.That(state.NextFullTickTime, Is.EqualTo(2f).Within(0.0001f));
        Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonPendingMovePushWork));
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(move), Is.False);
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
        Assert.That(Count<TickPipelineEvent>(), Is.EqualTo(0));
        Assert.That(Count<SimulationTick>(), Is.EqualTo(0));
        var request = entityManager.GetComponentData<TickDriverRequest>(tickRequest);
        Assert.That(request.Flags, Is.EqualTo(TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation));
    }

    [Test]
    public void PendingMovePushChainFullTick_ContinuesAcrossMultipleIntervalsWithoutBudgetLimit()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        CreateRequest(actor, BehaviorMovePushRequestTypes.MoveRequest);
        var state = new MovePushDebugPlayerControlChainTickState
        {
            IsActive = true,
            NextFullTickTime = 1f
        };

        for (var i = 0; i < 4; i++)
        {
            var created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
                entityManager,
                ref state,
                1f + i,
                1f,
                out _,
                out var reason);

            Assert.That(created, Is.True);
            Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonPendingMovePushWork));
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.NextFullTickTime, Is.EqualTo(2f + i).Within(0.0001f));
        }

        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(1));
    }

    [Test]
    public void PendingMovePushChainFullTick_StopsWhenOnlyTerminalMovePushRequestsRemain()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var move = CreateRequest(actor, BehaviorMovePushRequestTypes.MoveRequest);
        RemoveAllTickDriverRequests();
        entityManager.AddComponentData(move, new BehaviorRequestTerminal
        {
            ResultClassId = BehaviorResultClasses.Succeeded,
            ReasonId = BehaviorResultReasons.None,
            TerminalTick = 1
        });
        var state = new MovePushDebugPlayerControlChainTickState
        {
            IsActive = true,
            NextFullTickTime = 1f
        };

        var created = MovePushDebugPlayerControlUtility.TryCreatePendingMovePushFullTickRequest(
            entityManager,
            ref state,
            1f,
            0.5f,
            out var tickRequest,
            out var reason);

        Assert.That(created, Is.False);
        Assert.That(tickRequest, Is.EqualTo(Entity.Null));
        Assert.That(state.IsActive, Is.False);
        Assert.That(reason, Is.EqualTo(MovePushDebugPlayerControlUtility.ChainTickReasonNoPendingMovePushWork));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void TryMove_DoesNotCreatePushRequest()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, actor);

        MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, false);

        Assert.That(Count<BehaviorStartRequest>(), Is.EqualTo(1));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void TryFindControlledActor_UsesPlayerControllerBodySourceStableIdWhenConfigured()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(3, 0), RuntimeWorldEditorDirection.Right);
        CreatePlayerControllerBodySource(first);
        CreatePlayerControllerBodySource(second);
        var stableId = entityManager.GetComponentData<StableEntityId>(second).Value;

        var found = MovePushDebugPlayerControlUtility.TryFindControlledActor(entityManager, stableId, out var actor);

        Assert.That(found, Is.True);
        Assert.That(actor, Is.EqualTo(second));
        Assert.That(actor, Is.Not.EqualTo(first));
    }

    [Test]
    public void TryFindControlledActor_DoesNotUseNonActorSource()
    {
        var pushBox = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PushBox, new int2(1, 0), RuntimeWorldEditorDirection.Right);
        var wall = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Wall, new int2(2, 0), RuntimeWorldEditorDirection.Right);
        CreatePlayerControllerBodySource(pushBox);
        CreatePlayerControllerBodySource(wall);

        var found = MovePushDebugPlayerControlUtility.TryFindControlledActor(entityManager, 0UL, out var actor);
        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, true);

        Assert.That(found, Is.False);
        Assert.That(actor, Is.EqualTo(Entity.Null));
        Assert.That(result.FailureReason, Is.EqualTo(MovePushDebugPlayerControlFailureReason.NoUsableControlledActor));
    }

    [Test]
    public void TryFindControlledActor_DoesNotUsePendingDestroySource()
    {
        var actor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        CreatePlayerControllerBodySource(actor);
        RemoveAllTickDriverRequests();
        entityManager.AddComponentData(actor, new PendingDestroy());

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, 0UL, RuntimeWorldEditorDirection.Right, true);

        Assert.That(result.FoundActor, Is.False);
        Assert.That(result.FailureReason, Is.EqualTo(MovePushDebugPlayerControlFailureReason.NoUsableControlledActor));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<TickDriverRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void TryFindControlledActor_ChoosesDeterministicLowestStableIdSource()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(10, 0), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Actor, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        entityManager.SetComponentData(first, new StableEntityId { Value = 200UL });
        entityManager.SetComponentData(second, new StableEntityId { Value = 100UL });
        CreatePlayerControllerBodySource(first);
        CreatePlayerControllerBodySource(second);

        var found = MovePushDebugPlayerControlUtility.TryFindControlledActor(entityManager, 0UL, out var actor);

        Assert.That(found, Is.True);
        Assert.That(actor, Is.EqualTo(second));
    }

    private static void AssertDirection(MovePushDebugPlayerControlInputState input, RuntimeWorldEditorDirection expected)
    {
        var resolved = MovePushDebugPlayerControlUtility.TryResolveDirection(input, out var direction);

        Assert.That(resolved, Is.True);
        Assert.That(direction, Is.EqualTo(expected));
    }

    private int Count<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private Entity CreatePlayerControllerBodySource(Entity source)
    {
        var control = entityManager.CreateEntity();
        entityManager.AddComponentData(control, new PlayerControllerBodySource { SourceEntity = source });
        return control;
    }

    private Entity CreateRequest(Entity target, BehaviorRequestTypeId requestTypeId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = new BehaviorRequestId
            {
                RuntimeId = new BehaviorRuntimeId { Value = RuntimeWorldEditorUtility.BehaviorRuntimeId },
                LocalSequence = 1
            },
            Actor = target,
            Target = target,
            RequestTypeId = requestTypeId,
            CreatedTick = 1,
            Priority = 1
        });
        return request;
    }

    private void AssertMoveRequestFor(Entity actor, GridDirection direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest), typeof(MoveDirection));
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorRequest>(requests[i]);
            var moveDirection = entityManager.GetComponentData<MoveDirection>(requests[i]);

            if (request.Actor == actor
                && request.Target == actor
                && request.RequestTypeId.Value == BehaviorMovePushRequestTypes.Move
                && moveDirection.Value.Equals(direction))
            {
                return;
            }
        }

        Assert.Fail("Missing Move request for actor " + actor + " direction " + direction);
    }

    private void AssertBehaviorStartFor(Entity actor, GridDirection direction)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorStartRequest), typeof(BehaviorRuntimeRequestInputTarget), typeof(MoveDirection));
        using var requests = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var start = entityManager.GetComponentData<BehaviorStartRequest>(requests[i]);
            var target = entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(requests[i]);
            var moveDirection = entityManager.GetComponentData<MoveDirection>(requests[i]);

            Assert.That(RuntimeWorldEditorUtility.TryGetMoveCommandBinding(out var binding), Is.True);

            if (start.Owner == actor
                && start.Anchor == actor
                && start.DefinitionId.Value == binding.DefinitionId.Value
                && target.RequestTypeId.Value == binding.RequestTypeId.Value
                && target.Target == actor
                && moveDirection.Value.Equals(direction))
            {
                return;
            }
        }

        Assert.Fail("Missing behavior start for actor " + actor + " direction " + direction);
    }

    private void AssertBehaviorStartFor(Entity requestEntity, Entity actor, GridDirection direction)
    {
        var start = entityManager.GetComponentData<BehaviorStartRequest>(requestEntity);
        var target = entityManager.GetComponentData<BehaviorRuntimeRequestInputTarget>(requestEntity);
        var moveDirection = entityManager.GetComponentData<MoveDirection>(requestEntity);

        Assert.That(start.Owner, Is.EqualTo(actor));
        Assert.That(start.Anchor, Is.EqualTo(actor));
        Assert.That(RuntimeWorldEditorUtility.TryGetMoveCommandBinding(out var binding), Is.True);
        Assert.That(start.DefinitionId.Value, Is.EqualTo(binding.DefinitionId.Value));
        Assert.That(target.RequestTypeId.Value, Is.EqualTo(binding.RequestTypeId.Value));
        Assert.That(target.Target, Is.EqualTo(actor));
        Assert.That(moveDirection.Value, Is.EqualTo(direction));
    }

    private void RemoveAllPlayerControllerBodySources()
    {
        using var query = entityManager.CreateEntityQuery(typeof(PlayerControllerBodySource));
        entityManager.DestroyEntity(query);
    }

    private void RemoveAllTickDriverRequests()
    {
        using var query = entityManager.CreateEntityQuery(typeof(TickDriverRequest));
        entityManager.DestroyEntity(query);
    }
}
#endif
