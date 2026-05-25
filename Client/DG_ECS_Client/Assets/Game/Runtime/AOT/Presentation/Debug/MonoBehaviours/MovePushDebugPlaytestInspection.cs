#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public enum MovePushDebugScenarioKind : byte
{
    None = 0,
    EmptyMove = 1,
    PushBox = 2,
    Blocked = 3
}

public enum MovePushDebugPlaytestStep : byte
{
    SetupScenario = 0,
    CheckVisibleNodes = 1,
    CreateMoveRequest = 2,
    RunFirstTick = 3,
    RunSecondTick = 4,
    Passed = 5
}

public struct MovePushDebugEntitySnapshot
{
    public Entity Entity;
    public bool Exists;
    public bool HasGridPosition;
    public bool HasPushable;
    public bool HasNodeView;
    public bool HasPresentationNodeState;
    public int2 GridPosition;
}

public struct MovePushDebugRequestSnapshot
{
    public Entity Entity;
    public bool Exists;
    public bool IsMove;
    public bool IsPush;
    public bool HasReadyTick;
    public bool IsWaitingForReadyTick;
    public bool HasTerminal;
    public Entity Target;
    public Entity SourceEntity;
    public int2 Direction;
    public uint ReadyTick;
    public BehaviorResultKind ResultKind;
    public BehaviorRequestTerminalReason TerminalReason;
}

public struct MovePushDebugPlaytestInspection
{
    public MovePushDebugScenarioKind ScenarioKind;
    public MovePushDebugPlaytestStep NextStep;
    public uint Tick;
    public int RequestCount;
    public int PushRequestCount;
    public int PendingTickDriverRequestCount;
    public int PresentationNodeStateCount;
    public MovePushDebugEntitySnapshot Actor;
    public MovePushDebugEntitySnapshot Box;
    public MovePushDebugEntitySnapshot Blocker;
    public MovePushDebugRequestSnapshot LatestMove;
    public MovePushDebugRequestSnapshot LatestPush;
    public bool HasVisibleNodes;
    public bool HasMoveRequest;
    public bool HasPushCreated;
    public bool HasBoxMoved;
    public bool BoxStayedAtStart;
    public bool HasBlockedResult;
    public bool ActorStayedAtOrigin;
}

public static class MovePushDebugPlaytestInspectionUtility
{
    public static MovePushDebugPlaytestInspection Inspect(EntityManager entityManager)
    {
        var inspection = new MovePushDebugPlaytestInspection
        {
            Tick = ReadSimulationTick(entityManager),
            PendingTickDriverRequestCount = Count<TickDriverRequest>(entityManager),
            PresentationNodeStateCount = Count<PresentationNodeState>(entityManager)
        };

        inspection.Actor = InspectEntity(entityManager, MovePushDebugScenario.FindActor(entityManager));
        inspection.Box = InspectEntity(entityManager, MovePushDebugScenario.FindBox(entityManager));
        inspection.Blocker = InspectEntity(entityManager, MovePushDebugScenario.FindBlocker(entityManager));
        inspection.ScenarioKind = DetermineScenario(inspection);
        InspectRequests(entityManager, ref inspection);
        inspection.HasVisibleNodes = HasExpectedVisibleNodes(inspection);
        inspection.HasMoveRequest = inspection.LatestMove.Exists;
        inspection.HasPushCreated = inspection.LatestMove.HasTerminal
            && inspection.LatestMove.ResultKind == BehaviorResultKind.Succeeded
            && inspection.LatestMove.TerminalReason == BehaviorRequestTerminalReason.PushRequestCreated
            && inspection.LatestPush.Exists;
        inspection.HasBoxMoved = inspection.Box.Exists
            && inspection.Box.HasGridPosition
            && math.all(inspection.Box.GridPosition == new int2(2, 0));
        inspection.BoxStayedAtStart = inspection.Box.Exists
            && inspection.Box.HasGridPosition
            && math.all(inspection.Box.GridPosition == new int2(1, 0));
        inspection.HasBlockedResult = inspection.LatestMove.HasTerminal
            && inspection.LatestMove.ResultKind == BehaviorResultKind.Blocked
            && inspection.LatestMove.TerminalReason == BehaviorRequestTerminalReason.ConsequenceBlocked;
        inspection.ActorStayedAtOrigin = inspection.Actor.Exists
            && inspection.Actor.HasGridPosition
            && math.all(inspection.Actor.GridPosition == int2.zero);
        inspection.NextStep = DetermineNextStep(inspection);
        return inspection;
    }

    private static MovePushDebugEntitySnapshot InspectEntity(EntityManager entityManager, Entity entity)
    {
        var snapshot = new MovePushDebugEntitySnapshot
        {
            Entity = entity,
            Exists = entity != Entity.Null && entityManager.Exists(entity)
        };

        if (!snapshot.Exists)
        {
            return snapshot;
        }

        snapshot.HasGridPosition = entityManager.HasComponent<GridPosition>(entity);
        snapshot.HasPushable = entityManager.HasComponent<PushableTag>(entity);
        snapshot.HasNodeView = entityManager.HasComponent<BehaviorPresentationNodeView>(entity);
        snapshot.HasPresentationNodeState = HasPresentationNodeState(entityManager, entity);

        if (snapshot.HasGridPosition)
        {
            snapshot.GridPosition = entityManager.GetComponentData<GridPosition>(entity).Value;
        }

        return snapshot;
    }

    private static MovePushDebugScenarioKind DetermineScenario(MovePushDebugPlaytestInspection inspection)
    {
        if (inspection.Actor.Exists && inspection.Box.Exists)
        {
            return MovePushDebugScenarioKind.PushBox;
        }

        if (inspection.Actor.Exists && inspection.Blocker.Exists)
        {
            return MovePushDebugScenarioKind.Blocked;
        }

        return inspection.Actor.Exists ? MovePushDebugScenarioKind.EmptyMove : MovePushDebugScenarioKind.None;
    }

    private static void InspectRequests(EntityManager entityManager, ref MovePushDebugPlaytestInspection inspection)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = entityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (request.RequestId.RuntimeId.Value != MovePushDebugScenario.RuntimeId)
            {
                continue;
            }

            inspection.RequestCount++;
            var snapshot = InspectRequest(entityManager, requestEntity, request);

            if (snapshot.IsPush)
            {
                inspection.PushRequestCount++;
                if (!inspection.LatestPush.Exists || IsNewer(request, inspection.LatestPush, entityManager))
                {
                    inspection.LatestPush = snapshot;
                }
            }
            else if (snapshot.IsMove
                && (!inspection.LatestMove.Exists || IsNewer(request, inspection.LatestMove, entityManager)))
            {
                inspection.LatestMove = snapshot;
            }
        }
    }

    private static MovePushDebugRequestSnapshot InspectRequest(EntityManager entityManager, Entity requestEntity, BehaviorRequest request)
    {
        var snapshot = new MovePushDebugRequestSnapshot
        {
            Entity = requestEntity,
            Exists = true,
            IsMove = BehaviorMovePushRequestTypes.IsMove(request.RequestTypeId),
            IsPush = BehaviorMovePushRequestTypes.IsPush(request.RequestTypeId),
            Target = request.Target
        };

        if (entityManager.HasComponent<MoveDirection>(requestEntity))
        {
            snapshot.Direction = MoveDirectionToInt2(entityManager.GetComponentData<MoveDirection>(requestEntity).Value);
        }

        if (entityManager.HasComponent<BehaviorPushRequestInput>(requestEntity))
        {
            var input = entityManager.GetComponentData<BehaviorPushRequestInput>(requestEntity);
            snapshot.Direction = input.Direction;
            snapshot.SourceEntity = input.SourceEntity;
        }

        if (entityManager.HasComponent<BehaviorRequestReadyTick>(requestEntity))
        {
            snapshot.HasReadyTick = true;
            snapshot.ReadyTick = entityManager.GetComponentData<BehaviorRequestReadyTick>(requestEntity).ReadyTick;
        }

        snapshot.IsWaitingForReadyTick = entityManager.HasComponent<BehaviorRequestWaitingForReadyTick>(requestEntity);

        if (entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
        {
            var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(requestEntity);
            snapshot.HasTerminal = true;
            snapshot.ResultKind = terminal.ResultKind;
            snapshot.TerminalReason = terminal.Reason;
        }

        return snapshot;
    }

    private static bool IsNewer(BehaviorRequest candidate, MovePushDebugRequestSnapshot current, EntityManager entityManager)
    {
        if (!current.Exists || !entityManager.Exists(current.Entity))
        {
            return true;
        }

        var currentRequest = entityManager.GetComponentData<BehaviorRequest>(current.Entity);
        return candidate.RequestId.LocalSequence > currentRequest.RequestId.LocalSequence;
    }

    private static MovePushDebugPlaytestStep DetermineNextStep(MovePushDebugPlaytestInspection inspection)
    {
        if (inspection.ScenarioKind == MovePushDebugScenarioKind.None)
        {
            return MovePushDebugPlaytestStep.SetupScenario;
        }

        if (!inspection.HasVisibleNodes)
        {
            return MovePushDebugPlaytestStep.CheckVisibleNodes;
        }

        if (!inspection.HasMoveRequest)
        {
            return MovePushDebugPlaytestStep.CreateMoveRequest;
        }

        if (inspection.ScenarioKind == MovePushDebugScenarioKind.PushBox)
        {
            if (!inspection.HasPushCreated)
            {
                return MovePushDebugPlaytestStep.RunFirstTick;
            }

            return inspection.HasBoxMoved ? MovePushDebugPlaytestStep.Passed : MovePushDebugPlaytestStep.RunSecondTick;
        }

        if (inspection.ScenarioKind == MovePushDebugScenarioKind.Blocked)
        {
            return inspection.HasBlockedResult ? MovePushDebugPlaytestStep.Passed : MovePushDebugPlaytestStep.RunFirstTick;
        }

        return inspection.LatestMove.HasTerminal ? MovePushDebugPlaytestStep.Passed : MovePushDebugPlaytestStep.RunFirstTick;
    }

    private static bool HasExpectedVisibleNodes(MovePushDebugPlaytestInspection inspection)
    {
        if (!inspection.Actor.HasNodeView || !inspection.Actor.HasPresentationNodeState)
        {
            return false;
        }

        if (inspection.ScenarioKind == MovePushDebugScenarioKind.PushBox)
        {
            return inspection.Box.HasNodeView && inspection.Box.HasPresentationNodeState;
        }

        if (inspection.ScenarioKind == MovePushDebugScenarioKind.Blocked)
        {
            return inspection.Blocker.HasNodeView && inspection.Blocker.HasPresentationNodeState;
        }

        return true;
    }

    private static bool HasPresentationNodeState(EntityManager entityManager, Entity source)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<PresentationSource>(),
            ComponentType.ReadOnly<PresentationNodeState>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var presentationSource = entityManager.GetComponentData<PresentationSource>(entities[i]);

            if (presentationSource.Source == source)
            {
                return true;
            }
        }

        return false;
    }

    private static int Count<T>(EntityManager entityManager)
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));
        return query.IsEmptyIgnoreFilter ? 0 : entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }

    private static int2 MoveDirectionToInt2(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.Right:
                return new int2(1, 0);
            case GridDirection.Left:
                return new int2(-1, 0);
            case GridDirection.Up:
                return new int2(0, 1);
            case GridDirection.Down:
                return new int2(0, -1);
            case GridDirection.UpRight:
                return new int2(1, 1);
            case GridDirection.UpLeft:
                return new int2(-1, 1);
            case GridDirection.DownRight:
                return new int2(1, -1);
            case GridDirection.DownLeft:
                return new int2(-1, -1);
            default:
                return int2.zero;
        }
    }
}
#endif
