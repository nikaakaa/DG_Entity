#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public struct MovePushDebugPlayerControlInputState
{
    public bool Right;
    public bool Left;
    public bool Up;
    public bool Down;
}

public struct MovePushDebugPlayerControlResult
{
    public Entity Actor;
    public Entity MoveRequest;
    public Entity TickRequest;
    public RuntimeWorldEditorDirection Direction;
    public MovePushDebugPlayerControlFailureReason FailureReason;
    public int SourceCount;
    public int ActorCount;
    public int MoveRequestCount;

    public bool FoundActor => ActorCount > 0;
    public bool CreatedMoveRequest => MoveRequestCount > 0;
    public bool CreatedTickRequest => TickRequest != Entity.Null;
}

public enum MovePushDebugPlayerControlFailureReason : byte
{
    None = 0,
    NoDirection = 1,
    NoPlayerControllerBodySource = 2,
    NoUsableControlledActor = 3,
    MoveRequestSkipped = 4
}

public static class MovePushDebugPlayerControlUtility
{
    public const string DebugLogPrefix = "[DEBUG-MPPC-7C4D]";

    public static bool TryResolveDirection(MovePushDebugPlayerControlInputState input, out RuntimeWorldEditorDirection direction)
    {
        if (input.Right)
        {
            direction = RuntimeWorldEditorDirection.Right;
            return true;
        }

        if (input.Left)
        {
            direction = RuntimeWorldEditorDirection.Left;
            return true;
        }

        if (input.Up)
        {
            direction = RuntimeWorldEditorDirection.Up;
            return true;
        }

        if (input.Down)
        {
            direction = RuntimeWorldEditorDirection.Down;
            return true;
        }

        direction = RuntimeWorldEditorDirection.None;
        return false;
    }

    public static bool TryFindControlledActor(EntityManager entityManager, ulong controlledStableId, out Entity actor)
    {
        return TryFindControlledActor(entityManager, controlledStableId, out actor, out _);
    }

    public static bool TryFindControlledActor(
        EntityManager entityManager,
        ulong controlledStableId,
        out Entity actor,
        out int sourceCount)
    {
        actor = Entity.Null;

        using var actors = new NativeList<Entity>(Allocator.Temp);
        CollectControlledActors(entityManager, controlledStableId, actors, out sourceCount);
        ulong selectedStableId = ulong.MaxValue;

        for (var i = 0; i < actors.Length; i++)
        {
            var candidate = actors[i];
            var candidateStableId = entityManager.HasComponent<StableEntityId>(candidate)
                ? entityManager.GetComponentData<StableEntityId>(candidate).Value
                : ulong.MaxValue;

            if (actor == Entity.Null
                || candidateStableId < selectedStableId
                || (candidateStableId == selectedStableId && candidate.Index < actor.Index))
            {
                actor = candidate;
                selectedStableId = candidateStableId;
            }
        }

        return actor != Entity.Null;
    }

    public static int CollectControlledActors(
        EntityManager entityManager,
        ulong controlledStableId,
        NativeList<Entity> actors,
        out int sourceCount)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerControllerBodySource>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        sourceCount = entities.Length;

        for (var i = 0; i < entities.Length; i++)
        {
            var sourceEntity = entities[i];

            if (!EntityLifecycle.CanUse(entityManager, sourceEntity))
            {
                continue;
            }

            var source = entityManager.GetComponentData<PlayerControllerBodySource>(sourceEntity);
            var candidate = source.SourceEntity;

            if (!RuntimeWorldEditorUtility.CanCreateMoveRequest(entityManager, candidate)
                && RuntimeWorldEditorUtility.CanSetPlayerControllerBodySource(entityManager, candidate))
            {
                Debug.Log(DebugLogPrefix + " TryFindControlledActor repair candidate before: source=" + FormatEntity(sourceEntity)
                    + " candidate=" + FormatEntity(candidate)
                    + " detail=" + DescribeControlledCandidate(entityManager, candidate, controlledStableId));
                RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, candidate);
                Debug.Log(DebugLogPrefix + " TryFindControlledActor repair candidate after: source=" + FormatEntity(sourceEntity)
                    + " candidate=" + FormatEntity(candidate)
                    + " detail=" + DescribeControlledCandidate(entityManager, candidate, controlledStableId));
            }

            if (!RuntimeWorldEditorUtility.CanCreateMoveRequest(entityManager, candidate))
            {
                continue;
            }

            if (controlledStableId != 0UL
                && (!entityManager.HasComponent<StableEntityId>(candidate)
                    || entityManager.GetComponentData<StableEntityId>(candidate).Value != controlledStableId))
            {
                continue;
            }

            if (!Contains(actors, candidate))
            {
                actors.Add(candidate);
            }
        }

        return actors.Length;
    }

    public static string BuildControlSourceDiagnostics(EntityManager entityManager, ulong controlledStableId)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerControllerBodySource>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var builder = new StringBuilder();
        builder.Append("sources=").Append(entities.Length);

        for (var i = 0; i < entities.Length; i++)
        {
            var sourceEntity = entities[i];
            builder.Append(" | source[").Append(i).Append("]=").Append(FormatEntity(sourceEntity));
            builder.Append(" sourceCanUse=").Append(EntityLifecycle.CanUse(entityManager, sourceEntity));

            if (!EntityLifecycle.CanUse(entityManager, sourceEntity))
            {
                builder.Append(" reason=source-not-usable");
                continue;
            }

            var source = entityManager.GetComponentData<PlayerControllerBodySource>(sourceEntity);
            builder.Append(" candidate=").Append(FormatEntity(source.SourceEntity));
            builder.Append(" ").Append(DescribeControlledCandidate(entityManager, source.SourceEntity, controlledStableId));
        }

        return builder.ToString();
    }

    public static string DescribeControlledCandidate(EntityManager entityManager, Entity candidate, ulong controlledStableId)
    {
        var builder = new StringBuilder();

        if (candidate == Entity.Null)
        {
            return "exists=False reason=null-candidate";
        }

        if (!entityManager.Exists(candidate))
        {
            return "exists=False reason=missing-candidate";
        }

        var canUse = EntityLifecycle.CanUse(entityManager, candidate);
        var hasMetadata = entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(candidate);
        var hasGrid = entityManager.HasComponent<GridPosition>(candidate);
        var hasBody = entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(candidate);
        var hasStableId = entityManager.HasComponent<StableEntityId>(candidate);
        var hasDebugFixture = entityManager.HasComponent<RuntimeDebugFixtureTag>(candidate);
        var canMove = RuntimeWorldEditorUtility.CanCreateMoveRequest(entityManager, candidate);
        var canSetPlayer = RuntimeWorldEditorUtility.CanSetPlayerControllerBodySource(entityManager, candidate);

        builder.Append("exists=True");
        builder.Append(" canUse=").Append(canUse);
        builder.Append(" metadata=").Append(hasMetadata);

        if (hasMetadata)
        {
            builder.Append(" kind=").Append(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(candidate).Kind);
        }

        builder.Append(" grid=").Append(hasGrid);

        if (hasGrid)
        {
            var cell = entityManager.GetComponentData<GridPosition>(candidate).Value;
            builder.Append("(").Append(cell.x).Append(",").Append(cell.y).Append(")");
        }

        builder.Append(" body=").Append(hasBody);
        builder.Append(" stableId=").Append(hasStableId);

        if (hasStableId)
        {
            var stableId = entityManager.GetComponentData<StableEntityId>(candidate).Value;
            builder.Append("(").Append(stableId).Append(")");
            builder.Append(" stableMatch=").Append(controlledStableId == 0UL || stableId == controlledStableId);
        }
        else
        {
            builder.Append(" stableMatch=").Append(controlledStableId == 0UL);
        }

        builder.Append(" debugFixture=").Append(hasDebugFixture);
        builder.Append(" canSetPlayer=").Append(canSetPlayer);
        builder.Append(" canMove=").Append(canMove);
        builder.Append(" reason=").Append(ResolveCandidateFailureReason(entityManager, candidate, controlledStableId));
        return builder.ToString();
    }

    public static MovePushDebugPlayerControlResult TryMove(
        EntityManager entityManager,
        ulong controlledStableId,
        RuntimeWorldEditorDirection direction,
        bool autoFullTickAfterMove)
    {
        var result = new MovePushDebugPlayerControlResult
        {
            Direction = direction
        };

        if (direction == RuntimeWorldEditorDirection.None)
        {
            result.FailureReason = MovePushDebugPlayerControlFailureReason.NoDirection;
            return result;
        }

        using var actors = new NativeList<Entity>(Allocator.Temp);
        result.ActorCount = CollectControlledActors(entityManager, controlledStableId, actors, out var sourceCount);
        result.SourceCount = sourceCount;

        if (result.ActorCount == 0)
        {
            result.FailureReason = sourceCount == 0
                ? MovePushDebugPlayerControlFailureReason.NoPlayerControllerBodySource
                : MovePushDebugPlayerControlFailureReason.NoUsableControlledActor;
            return result;
        }

        for (var i = 0; i < actors.Length; i++)
        {
            var moveRequest = RuntimeWorldEditorUtility.CreateMoveRequest(entityManager, actors[i], direction);

            if (moveRequest == Entity.Null)
            {
                continue;
            }

            if (result.Actor == Entity.Null)
            {
                result.Actor = actors[i];
            }

            if (result.MoveRequest == Entity.Null)
            {
                result.MoveRequest = moveRequest;
            }

            result.MoveRequestCount++;
        }

        if (result.MoveRequestCount == 0)
        {
            result.FailureReason = MovePushDebugPlayerControlFailureReason.MoveRequestSkipped;
            return result;
        }

        if (autoFullTickAfterMove)
        {
            result.TickRequest = RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        }

        return result;
    }

    public static bool TryCreateFollowUpFullTickRequest(
        EntityManager entityManager,
        ref int remainingFollowUpFullTicks,
        out Entity tickRequest,
        out string reason)
    {
        tickRequest = Entity.Null;

        if (remainingFollowUpFullTicks <= 0)
        {
            reason = "no-follow-up-budget";
            return false;
        }

        if (!HasPendingMovePushWork(entityManager))
        {
            remainingFollowUpFullTicks = 0;
            reason = "no-pending-move-push-work";
            return false;
        }

        tickRequest = RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
        remainingFollowUpFullTicks--;
        reason = "pending-move-push-work";
        return true;
    }

    public static bool HasPendingMovePushWork(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BehaviorRequest>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];

            if (!EntityLifecycle.CanUse(entityManager, requestEntity)
                || entityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            var request = entityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId))
            {
                return true;
            }
        }

        return false;
    }

    public static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "null" : entity.Index + ":" + entity.Version;
    }

    private static string ResolveCandidateFailureReason(EntityManager entityManager, Entity candidate, ulong controlledStableId)
    {
        if (candidate == Entity.Null)
        {
            return "null-candidate";
        }

        if (!entityManager.Exists(candidate))
        {
            return "missing-candidate";
        }

        if (!EntityLifecycle.CanUse(entityManager, candidate))
        {
            return "candidate-not-usable";
        }

        if (!entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(candidate))
        {
            return "missing-runtime-world-editor-metadata";
        }

        var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(candidate);

        if (metadata.Kind != RuntimeWorldEditorEntityKind.Actor)
        {
            return "not-actor";
        }

        if (!entityManager.HasComponent<GridPosition>(candidate))
        {
            return "missing-grid-position";
        }

        if (!entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(candidate))
        {
            return "missing-rigid-body-owner";
        }

        if (controlledStableId != 0UL
            && (!entityManager.HasComponent<StableEntityId>(candidate)
                || entityManager.GetComponentData<StableEntityId>(candidate).Value != controlledStableId))
        {
            return "controlled-stable-id-mismatch";
        }

        return "usable";
    }

    private static bool Contains(NativeList<Entity> entities, Entity target)
    {
        for (var i = 0; i < entities.Length; i++)
        {
            if (entities[i] == target)
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class MovePushDebugPlayerControl : MonoBehaviour
{
    public bool AutoFullTickAfterMove = true;
    public int AutoFollowUpFullTicksAfterMove = 3;
    public bool LogInputDiagnostics = true;
    public ulong ControlledStableId;
    public KeyCode RightKey = KeyCode.D;
    public KeyCode RightAltKey = KeyCode.RightArrow;
    public KeyCode LeftKey = KeyCode.A;
    public KeyCode LeftAltKey = KeyCode.LeftArrow;
    public KeyCode UpKey = KeyCode.W;
    public KeyCode UpAltKey = KeyCode.UpArrow;
    public KeyCode DownKey = KeyCode.S;
    public KeyCode DownAltKey = KeyCode.DownArrow;
    public string LastResult = "Debug PlayerControl ready";

    private int queuedFollowUpFullTicks;

    private void Update()
    {
        if (!TryGetEntityManager(out var entityManager))
        {
            LastResult = "no ecs world";
            Log("Update skipped: no ecs world");
            return;
        }

        var input = ReadInput();
        if (!MovePushDebugPlayerControlUtility.TryResolveDirection(input, out var direction))
        {
            TryRunQueuedFollowUpTick(entityManager);
            return;
        }

        Log("Input resolved: direction=" + direction
            + " controlledStableId=" + ControlledStableId
            + " autoFullTick=" + AutoFullTickAfterMove);
        Log("Source scan: " + MovePushDebugPlayerControlUtility.BuildControlSourceDiagnostics(entityManager, ControlledStableId));

        var result = MovePushDebugPlayerControlUtility.TryMove(entityManager, ControlledStableId, direction, AutoFullTickAfterMove);
        LastResult = FormatResult(result);
        Log("Move result: " + LastResult
            + " actor=" + FormatEntity(result.Actor)
            + " moveRequest=" + FormatEntity(result.MoveRequest)
            + " tickRequest=" + FormatEntity(result.TickRequest)
            + " sourceCount=" + result.SourceCount
            + " actorCount=" + result.ActorCount
            + " moveRequestCount=" + result.MoveRequestCount
            + " failure=" + result.FailureReason);

        if (result.CreatedTickRequest && AutoFollowUpFullTicksAfterMove > 0)
        {
            queuedFollowUpFullTicks = AutoFollowUpFullTicksAfterMove;
            Log("Follow-up queue armed: remaining=" + queuedFollowUpFullTicks);
        }
    }

    private MovePushDebugPlayerControlInputState ReadInput()
    {
        return new MovePushDebugPlayerControlInputState
        {
            Right = Input.GetKeyDown(RightKey) || Input.GetKeyDown(RightAltKey),
            Left = Input.GetKeyDown(LeftKey) || Input.GetKeyDown(LeftAltKey),
            Up = Input.GetKeyDown(UpKey) || Input.GetKeyDown(UpAltKey),
            Down = Input.GetKeyDown(DownKey) || Input.GetKeyDown(DownAltKey)
        };
    }

    private static bool TryGetEntityManager(out EntityManager entityManager)
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            entityManager = default;
            return false;
        }

        entityManager = world.EntityManager;
        return true;
    }

    private static string FormatResult(MovePushDebugPlayerControlResult result)
    {
        if (!result.FoundActor)
        {
            return "no controlled Actors";
        }

        if (!result.CreatedMoveRequest)
        {
            return "move requests skipped";
        }

        var countSuffix = result.MoveRequestCount > 1 ? " x" + result.MoveRequestCount : "";
        return result.CreatedTickRequest
            ? "move " + result.Direction + countSuffix + " + full tick"
            : "move " + result.Direction + countSuffix;
    }

    private void Log(string message)
    {
        if (LogInputDiagnostics)
        {
            Debug.Log(MovePushDebugPlayerControlUtility.DebugLogPrefix + " " + message, this);
        }
    }

    private void TryRunQueuedFollowUpTick(EntityManager entityManager)
    {
        if (queuedFollowUpFullTicks <= 0)
        {
            return;
        }

        var before = queuedFollowUpFullTicks;
        var created = MovePushDebugPlayerControlUtility.TryCreateFollowUpFullTickRequest(
            entityManager,
            ref queuedFollowUpFullTicks,
            out var tickRequest,
            out var reason);

        if (!created)
        {
            Log("Follow-up tick skipped: before=" + before
                + " remaining=" + queuedFollowUpFullTicks
                + " reason=" + reason);
            return;
        }

        LastResult = "follow-up full tick";
        Log("Follow-up tick created: tickRequest=" + FormatEntity(tickRequest)
            + " before=" + before
            + " remaining=" + queuedFollowUpFullTicks
            + " reason=" + reason);
    }

    private static string FormatEntity(Entity entity)
    {
        return MovePushDebugPlayerControlUtility.FormatEntity(entity);
    }
}
#endif
