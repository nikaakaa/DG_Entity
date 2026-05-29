#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public enum RuntimeWorldEditorSlot : byte
{
    Select = 0,
    Actor = 1,
    PushBox = 2,
    Wall = 3,
    Drag = 4,
    Delete = 5
}

public enum RuntimeWorldEditorPaletteKind : byte
{
    None = 0,
    BaseEntity = 1,
    SavedStructure = 2
}

public enum RuntimeWorldEditorToolState : byte
{
    SingleCellTool = 0,
    Selecting = 1,
    SelectionPreview = 2,
    DraggingSelection = 3,
    StructureGhostPlacement = 4,
    SubmittingBatch = 5
}

public enum RuntimeWorldEditorGridPlane : byte
{
    XY = 0,
    XZ = 1
}

public enum RuntimeWorldEditorEntityKind : byte
{
    Wall = 0,
    PushBox = 1,
    Actor = 2
}

public enum RuntimeWorldEditorDirection : byte
{
    None = 0,
    Right = 1,
    Down = 2,
    Left = 3,
    Up = 4
}

public struct RuntimeWorldEditorEntityMetadata : IComponentData
{
    public RuntimeWorldEditorEntityKind Kind;
    public RuntimeWorldEditorDirection Direction;
}

public struct RuntimeWorldEditorBoxSelection
{
    public bool IsDragging;
    public int2 StartCell;
    public int2 CurrentCell;
}

public struct RuntimeWorldEditorEntitySnapshot
{
    public Entity Entity;
    public RuntimeWorldEditorEntityKind Kind;
    public int2 Cell;
    public ulong StableId;
    public RuntimeWorldEditorDirection Direction;
    public byte HasGridBlocker;
    public byte HasPushable;
    public byte HasRuntimeDebugFixture;
    public byte HasRigidBodyMemberOwner;
    public List<GameplayEffectSpecId> ActiveSpecIds;
}

public struct RuntimeWorldEditorGhostCell
{
    public int2 Cell;
    public Color Fill;
    public Color Border;
}

public struct RuntimeWorldEditorMovePushEntityFacts
{
    public Entity Entity;
    public bool Exists;
    public bool HasGridPosition;
    public bool HasGridBlocker;
    public bool HasPushable;
    public bool HasRigidBodyMemberOwner;
    public int2 GridPosition;
    public Entity Body;
    public FixedString64Bytes OwnedPortDirections;
    public int HardEdgeCount;
}

public struct RuntimeWorldEditorMovePushRequestSnapshot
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
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonId TerminalReason;
    public int TraceCount;
    public RuntimeWorldEditorTraceSnapshot LatestTrace;
}

public struct RuntimeWorldEditorTraceSnapshot
{
    public bool Exists;
    public uint Tick;
    public BehaviorTraceStage Stage;
    public BehaviorTraceKind Kind;
    public BehaviorModuleId ModuleId;
    public BehaviorTraceStageId StageId;
    public BehaviorTraceKindId KindId;
    public BehaviorResultReasonId Reason;
    public BehaviorRequestId RelatedRequestId;
    public Entity RelatedRequestEntity;
    public BehaviorConsequencePlanId PlanId;
    public Entity TargetEntity;
    public int2 Cell;
    public FixedString64Bytes Detail;
    public FixedString64Bytes Label;
}

public struct RuntimeWorldEditorMovePushInspection
{
    public RuntimeWorldEditorMovePushEntityFacts Selected;
    public RuntimeWorldEditorMovePushRequestSnapshot LatestMove;
    public RuntimeWorldEditorMovePushRequestSnapshot LatestPush;
    public int MovePushRequestCount;
    public int PushRequestCount;
    public uint Tick;
}

[Serializable]
public sealed class RuntimeWorldEditorLayoutDocument
{
    public string Name = "";
    public List<RuntimeWorldEditorLayoutEntry> Entries = new List<RuntimeWorldEditorLayoutEntry>();
}

[Serializable]
public sealed class RuntimeWorldEditorLayoutEntry
{
    public string ClassId = "";
    public string Kind = "";
    public int OffsetX;
    public int OffsetY;
    public string Direction = "";
    public List<ulong> ActiveSpecIds = new List<ulong>();

    public string EffectClassId = "";
    public string EffectKind = "";
    public string PortDirection = "";
    public List<string> PortDirections = new List<string>();

    public bool ShouldSerializeEffectKind()
    {
        return false;
    }

    public bool ShouldSerializeKind()
    {
        return false;
    }

    public bool ShouldSerializePortDirection()
    {
        return false;
    }

    public bool ShouldSerializePortDirections()
    {
        return false;
    }
}

public sealed class RuntimeWorldEditorSelectionSet
{
    private readonly Dictionary<Entity, RuntimeWorldEditorEntitySnapshot> snapshots = new Dictionary<Entity, RuntimeWorldEditorEntitySnapshot>();
    private readonly List<Entity> entities = new List<Entity>();

    public int Count => snapshots.Count;

    public IReadOnlyList<Entity> Entities
    {
        get
        {
            entities.Clear();
            entities.AddRange(snapshots.Keys);
            entities.Sort((left, right) => left.Index.CompareTo(right.Index));
            return entities;
        }
    }

    public bool Add(RuntimeWorldEditorEntitySnapshot snapshot)
    {
        if (snapshot.Entity == Entity.Null)
        {
            return false;
        }

        var existed = snapshots.ContainsKey(snapshot.Entity);
        snapshots[snapshot.Entity] = snapshot;
        return !existed;
    }

    public void Clear()
    {
        snapshots.Clear();
    }

    public IReadOnlyList<RuntimeWorldEditorEntitySnapshot> Snapshots()
    {
        return snapshots.Values.OrderBy(item => item.Entity.Index).ToArray();
    }

    public int2 Anchor()
    {
        if (snapshots.Count == 0)
        {
            return int2.zero;
        }

        var minX = int.MaxValue;
        var minY = int.MaxValue;

        foreach (var snapshot in snapshots.Values)
        {
            minX = math.min(minX, snapshot.Cell.x);
            minY = math.min(minY, snapshot.Cell.y);
        }

        return new int2(minX, minY);
    }

    public int RemoveMissing(EntityManager entityManager)
    {
        var removed = new List<Entity>();
        var updated = new List<RuntimeWorldEditorEntitySnapshot>();

        foreach (var pair in snapshots)
        {
            if (!RuntimeWorldEditorUtility.TrySnapshot(entityManager, pair.Key, out var snapshot))
            {
                removed.Add(pair.Key);
                continue;
            }

            updated.Add(snapshot);
        }

        for (var i = 0; i < removed.Count; i++)
        {
            snapshots.Remove(removed[i]);
        }

        for (var i = 0; i < updated.Count; i++)
        {
            snapshots[updated[i].Entity] = updated[i];
        }

        return removed.Count;
    }

    public RuntimeWorldEditorLayoutDocument ToLayoutDocument(string name)
    {
        var anchor = Anchor();
        var document = new RuntimeWorldEditorLayoutDocument { Name = name ?? "" };
        var values = Snapshots();

        for (var i = 0; i < values.Count; i++)
        {
            var snapshot = values[i];
            var activeSpecIds = new List<ulong>();

            if (snapshot.ActiveSpecIds != null)
            {
                for (var j = 0; j < snapshot.ActiveSpecIds.Count; j++)
                {
                    activeSpecIds.Add(snapshot.ActiveSpecIds[j].Value);
                }

                activeSpecIds.Sort();
            }

            document.Entries.Add(new RuntimeWorldEditorLayoutEntry
            {
                ClassId = snapshot.Kind.ToString(),
                OffsetX = snapshot.Cell.x - anchor.x,
                OffsetY = snapshot.Cell.y - anchor.y,
                Direction = snapshot.Direction.ToString(),
                ActiveSpecIds = activeSpecIds
            });
        }

        return document;
    }
}

public sealed class RuntimeWorldEditorState
{
    public RuntimeWorldEditorSlot CurrentSlot = RuntimeWorldEditorSlot.Select;
    public RuntimeWorldEditorPaletteKind PaletteClassId = RuntimeWorldEditorPaletteKind.None;
    public RuntimeWorldEditorToolState ToolState = RuntimeWorldEditorToolState.SingleCellTool;
    public RuntimeWorldEditorDirection BuildDirection = RuntimeWorldEditorDirection.Right;
    public bool HasHoverCell;
    public int2 HoverCell;
    public Entity SelectedEntity = Entity.Null;
    public Entity DraggingEntity = Entity.Null;
    public bool IsDraggingEntity;
    public int2 DragStartCell;
    public RuntimeWorldEditorBoxSelection BoxSelection;
    public string LastResult = "Runtime World Editor ready";
    public RuntimeWorldEditorLayoutDocument LoadedLayout;
    public string LoadedLayoutPath = "";
    public readonly RuntimeWorldEditorSelectionSet Selection = new RuntimeWorldEditorSelectionSet();

    public void SelectSlot(RuntimeWorldEditorSlot slot)
    {
        CurrentSlot = slot;
        LastResult = "tool: " + slot;

        if (RuntimeWorldEditorUtility.IsBuildSlot(slot))
        {
            PaletteClassId = RuntimeWorldEditorPaletteKind.BaseEntity;
            LoadedLayout = null;
            LoadedLayoutPath = "";
            ToolState = RuntimeWorldEditorToolState.SingleCellTool;
            IsDraggingEntity = false;
            return;
        }

        PaletteClassId = RuntimeWorldEditorPaletteKind.None;

        if (slot == RuntimeWorldEditorSlot.Drag)
        {
            ToolState = RuntimeWorldEditorToolState.DraggingSelection;
        }
        else
        {
            IsDraggingEntity = false;
            ToolState = Selection.Count > 0 ? RuntimeWorldEditorToolState.SelectionPreview : RuntimeWorldEditorToolState.SingleCellTool;
        }
    }

    public void RotateDirection()
    {
        BuildDirection = BuildDirection switch
        {
            RuntimeWorldEditorDirection.Right => RuntimeWorldEditorDirection.Down,
            RuntimeWorldEditorDirection.Down => RuntimeWorldEditorDirection.Left,
            RuntimeWorldEditorDirection.Left => RuntimeWorldEditorDirection.Up,
            _ => RuntimeWorldEditorDirection.Right
        };
        LastResult = "direction: " + BuildDirection;
    }

    public void SetHoverCell(int2 cell)
    {
        HoverCell = cell;
        HasHoverCell = true;
    }

    public void ClearHoverCell()
    {
        HasHoverCell = false;
    }

    public void BeginBoxSelection(int2 cell)
    {
        BoxSelection = new RuntimeWorldEditorBoxSelection { IsDragging = true, StartCell = cell, CurrentCell = cell };
        ToolState = RuntimeWorldEditorToolState.Selecting;
    }

    public void UpdateBoxSelection(int2 cell)
    {
        if (BoxSelection.IsDragging)
        {
            BoxSelection.CurrentCell = cell;
        }
    }

    public void CancelTransient()
    {
        BoxSelection.IsDragging = false;
        IsDraggingEntity = false;
        DraggingEntity = Entity.Null;
        ToolState = Selection.Count > 0 ? RuntimeWorldEditorToolState.SelectionPreview : RuntimeWorldEditorToolState.SingleCellTool;
    }

    public void LoadLayout(RuntimeWorldEditorLayoutDocument document, string path)
    {
        LoadedLayout = document;
        LoadedLayoutPath = path ?? "";
        PaletteClassId = RuntimeWorldEditorPaletteKind.SavedStructure;
        ToolState = RuntimeWorldEditorToolState.StructureGhostPlacement;
        LastResult = "loaded layout: " + Path.GetFileName(path);
    }
}

public static class RuntimeWorldEditorUtility
{
    public const uint DebugSourceId = 9201;
    public const ulong BehaviorRuntimeId = 9201UL;
    public const ulong DebugMoveCommandId = 4001UL;
    public const ulong StableIdBase = 3000000UL;
    public const string LayoutExtension = ".dgentitylayout.json";
    public static bool LogDiagnostics;
    private static readonly BodySourceGrantKey StaticRigidBodySourceGrantKey = new BodySourceGrantKey { Value = 9201001 };

    public static bool IsBuildSlot(RuntimeWorldEditorSlot slot)
    {
        return slot == RuntimeWorldEditorSlot.Actor
            || slot == RuntimeWorldEditorSlot.PushBox
            || slot == RuntimeWorldEditorSlot.Wall;
    }

    public static RuntimeWorldEditorEntityKind KindForSlot(RuntimeWorldEditorSlot slot)
    {
        return slot switch
        {
            RuntimeWorldEditorSlot.Actor => RuntimeWorldEditorEntityKind.Actor,
            RuntimeWorldEditorSlot.PushBox => RuntimeWorldEditorEntityKind.PushBox,
            _ => RuntimeWorldEditorEntityKind.Wall
        };
    }

    public static bool TryScreenToGridCell(Camera camera, Vector2 screenPosition, RuntimeWorldEditorGridPlane gridPlane, float cellSize, out int2 cell)
    {
        cell = default;

        if (camera == null)
        {
            return false;
        }

        cellSize = Mathf.Max(0.0001f, cellSize);

        if (gridPlane == RuntimeWorldEditorGridPlane.XY)
        {
            var depth = Mathf.Abs(camera.transform.position.z);
            var world = camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            cell = WorldToGridCell(world, gridPlane, cellSize);
            return true;
        }

        var ray = camera.ScreenPointToRay(screenPosition);
        var plane = new Plane(Vector3.up, Vector3.zero);

        if (!plane.Raycast(ray, out var distance))
        {
            return false;
        }

        cell = WorldToGridCell(ray.GetPoint(distance), gridPlane, cellSize);
        return true;
    }

    public static int2 WorldToGridCell(Vector3 world, RuntimeWorldEditorGridPlane gridPlane, float cellSize)
    {
        cellSize = Mathf.Max(0.0001f, cellSize);
        return gridPlane == RuntimeWorldEditorGridPlane.XY
            ? new int2(Mathf.FloorToInt(world.x / cellSize), Mathf.FloorToInt(world.y / cellSize))
            : new int2(Mathf.FloorToInt(world.x / cellSize + 0.5f), Mathf.FloorToInt(world.z / cellSize + 0.5f));
    }

    public static Vector3 GridCellToWorldCorner(int2 cell, RuntimeWorldEditorGridPlane gridPlane, float cellSize)
    {
        cellSize = Mathf.Max(0.0001f, cellSize);
        return gridPlane == RuntimeWorldEditorGridPlane.XY
            ? new Vector3(cell.x * cellSize, cell.y * cellSize, 0f)
            : new Vector3(cell.x * cellSize - cellSize * 0.5f, 0f, cell.y * cellSize - cellSize * 0.5f);
    }

    public static Vector3 GridCellToWorldCenter(int2 cell, RuntimeWorldEditorGridPlane gridPlane, float cellSize)
    {
        cellSize = Mathf.Max(0.0001f, cellSize);
        return gridPlane == RuntimeWorldEditorGridPlane.XY
            ? new Vector3(cell.x * cellSize + cellSize * 0.5f, cell.y * cellSize + cellSize * 0.5f, 0f)
            : new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);
    }

    public static Entity FindGridEntityAt(EntityManager entityManager, int2 cell)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<GridPosition>(), ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if (EntityLifecycle.CanUse(entityManager, entity)
                && math.all(entityManager.GetComponentData<GridPosition>(entity).Value == cell))
            {
                return entity;
            }
        }

        return Entity.Null;
    }

    public static bool TrySnapshot(EntityManager entityManager, Entity entity, out RuntimeWorldEditorEntitySnapshot snapshot)
    {
        snapshot = default;

        if (entity == Entity.Null || !entityManager.Exists(entity) || !EntityLifecycle.CanUse(entityManager, entity)
            || !entityManager.HasComponent<GridPosition>(entity))
        {
            return false;
        }

        snapshot.Entity = entity;
        snapshot.Cell = entityManager.GetComponentData<GridPosition>(entity).Value;
        snapshot.Kind = ResolveKind(entityManager, entity);
        snapshot.HasGridBlocker = entityManager.HasComponent<GridBlockerTag>(entity) ? (byte)1 : (byte)0;
        snapshot.HasPushable = entityManager.HasComponent<PushableTag>(entity) ? (byte)1 : (byte)0;
        snapshot.HasRuntimeDebugFixture = entityManager.HasComponent<RuntimeDebugFixtureTag>(entity) ? (byte)1 : (byte)0;
        snapshot.HasRigidBodyMemberOwner = entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(entity) ? (byte)1 : (byte)0;

        if (entityManager.HasComponent<StableEntityId>(entity))
        {
            snapshot.StableId = entityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        if (entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(entity))
        {
            var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity);
            snapshot.Kind = metadata.Kind;
            snapshot.Direction = metadata.Direction;
        }

        snapshot.ActiveSpecIds = ResolveActiveSpecIds(entityManager, entity);

        return true;
    }

    private static List<GameplayEffectSpecId> ResolveActiveSpecIds(EntityManager entityManager, Entity entity)
    {
        var list = new List<GameplayEffectSpecId>();
        using var query = entityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        using var actives = query.ToEntityArray(Allocator.Temp);
        var seen = new HashSet<ulong>();

        for (var i = 0; i < actives.Length; i++)
        {
            var active = entityManager.GetComponentData<ActiveGameplayEffect>(actives[i]);

            if (active.Target != entity || active.State != ActiveGameplayEffectState.Active)
            {
                continue;
            }

            if (seen.Add(active.SpecId.Value))
            {
                list.Add(active.SpecId);
            }
        }

        list.Sort((left, right) => left.Value.CompareTo(right.Value));
        return list;
    }

    private static bool TryEnsurePortSpecRegistered(GameplayEffectSpecId specId)
    {
        if (specId.Value == GameplayPortEffectSpecIds.Right.Value
            || specId.Value == GameplayPortEffectSpecIds.Down.Value
            || specId.Value == GameplayPortEffectSpecIds.Left.Value
            || specId.Value == GameplayPortEffectSpecIds.Up.Value)
        {
            PortEffectSpecRegistration.Register();
            return true;
        }

        return false;
    }

    public static int SelectRectangle(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, int2 a, int2 b, bool append)
    {
        if (!append)
        {
            selection.Clear();
        }

        var min = math.min(a, b);
        var max = math.max(a, b);
        var added = 0;
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<GridPosition>(), ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            if (!TrySnapshot(entityManager, entities[i], out var snapshot))
            {
                continue;
            }

            if (snapshot.Cell.x < min.x || snapshot.Cell.x > max.x || snapshot.Cell.y < min.y || snapshot.Cell.y > max.y)
            {
                continue;
            }

            if (selection.Add(snapshot))
            {
                added++;
            }
        }

        return added;
    }

    public static Entity CreateEntity(EntityManager entityManager, RuntimeWorldEditorEntityKind kind, int2 cell, RuntimeWorldEditorDirection direction)
    {
        var entity = entityManager.CreateEntity();
        Log("CreateEntity begin: entity=" + FormatEntityForLog(entity) + " ClassId =" + kind + " cell=(" + cell.x + "," + cell.y + ") direction=" + direction);
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = NextStableId(entityManager) });
        entityManager.AddComponentData(entity, new RuntimeDebugFixtureTag { SourceId = DebugSourceId });
        entityManager.AddComponentData(entity, new RuntimeWorldEditorEntityMetadata
        {
            Kind = kind,
            Direction = direction
        });
        entityManager.AddComponentData(entity, new GridBlockerTag());

        if (kind == RuntimeWorldEditorEntityKind.PushBox)
        {
            entityManager.AddComponentData(entity, new PushableTag());
        }

        CreateRigidBody(entityManager, entity);
        AddOrUpdateNodeView(entityManager, entity);

        if (kind == RuntimeWorldEditorEntityKind.Actor)
        {
            EnsurePlayerControllerBodySource(entityManager, entity);
        }

        Log("CreateEntity result: entity=" + FormatEntityForLog(entity) + " candidate=" + MovePushDebugPlayerControlUtility.DescribeControlledCandidate(entityManager, entity, 0UL));
        return entity;
    }

    public static Entity EnsurePlayerControllerBodySource(EntityManager entityManager, Entity source)
    {
        Log("EnsurePlayerControllerBodySource begin: source=" + FormatEntityForLog(source)
            + " candidate=" + MovePushDebugPlayerControlUtility.DescribeControlledCandidate(entityManager, source, 0UL)
            + " sourcesBefore=" + MovePushDebugPlayerControlUtility.BuildControlSourceDiagnostics(entityManager, 0UL));

        if (!CanSetPlayerControllerBodySource(entityManager, source))
        {
            Log("EnsurePlayerControllerBodySource skipped: source=" + FormatEntityForLog(source)
                + " candidate=" + MovePushDebugPlayerControlUtility.DescribeControlledCandidate(entityManager, source, 0UL));
            return Entity.Null;
        }

        var body = CreateRigidBody(entityManager, source);
        AddOrUpdateNodeView(entityManager, source);

        var selected = FindPlayerControllerBodySource(entityManager, source);
        var data = new PlayerControllerBodySource { SourceEntity = source };

        if (selected != Entity.Null)
        {
            entityManager.SetComponentData(selected, data);
            Log("EnsurePlayerControllerBodySource updated: control=" + FormatEntityForLog(selected)
                + " source=" + FormatEntityForLog(source)
                + " body=" + FormatEntityForLog(body)
                + " sourcesAfter=" + MovePushDebugPlayerControlUtility.BuildControlSourceDiagnostics(entityManager, 0UL));
            return selected;
        }

        selected = entityManager.CreateEntity();
        entityManager.AddComponentData(selected, data);
        entityManager.AddComponentData(selected, new RuntimeDebugFixtureTag { SourceId = DebugSourceId });
        Log("EnsurePlayerControllerBodySource created: control=" + FormatEntityForLog(selected)
            + " source=" + FormatEntityForLog(source)
            + " body=" + FormatEntityForLog(body)
            + " sourcesAfter=" + MovePushDebugPlayerControlUtility.BuildControlSourceDiagnostics(entityManager, 0UL));
        return selected;
    }

    public static int CopySelectionTo(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, int2 targetAnchor)
    {
        var snapshots = selection.Snapshots();

        if (snapshots.Count == 0)
        {
            return 0;
        }

        var anchor = selection.Anchor();
        var created = 0;

        for (var i = 0; i < snapshots.Count; i++)
        {
            var source = snapshots[i];
            var targetCell = targetAnchor + source.Cell - anchor;
            var entity = CreateEntity(entityManager, source.Kind, targetCell, source.Direction);
            ApplyActiveSpecIds(entityManager, entity, source.ActiveSpecIds, "copy");
            created++;
        }

        return created;
    }

    public static int MoveSelectionTo(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, int2 targetAnchor)
    {
        var snapshots = selection.Snapshots();

        if (snapshots.Count == 0)
        {
            return 0;
        }

        var anchor = selection.Anchor();
        var moved = 0;

        for (var i = 0; i < snapshots.Count; i++)
        {
            if (!CanWriteDebugPosition(entityManager, snapshots[i].Entity))
            {
                continue;
            }

            entityManager.SetComponentData(snapshots[i].Entity, new GridPosition { Value = targetAnchor + snapshots[i].Cell - anchor });
            AddOrUpdateNodeView(entityManager, snapshots[i].Entity);
            moved++;
        }

        selection.RemoveMissing(entityManager);
        return moved;
    }

    public static int DeleteSelectionOrEntity(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, Entity fallbackTarget)
    {
        selection.RemoveMissing(entityManager);
        var targets = selection.Entities.ToArray();

        if (targets.Length == 0 && CanDeleteTarget(entityManager, fallbackTarget))
        {
            targets = new[] { fallbackTarget };
        }

        for (var i = 0; i < targets.Length; i++)
        {
            RuntimeDebugUtility.CreateDestroyEntityRequest(entityManager, targets[i]);
        }

        if (targets.Length > 0)
        {
            selection.Clear();
        }

        return targets.Length;
    }

    public static int DeleteSelectionOrEntityAndRequestCleanup(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, Entity fallbackTarget)
    {
        var count = DeleteSelectionOrEntity(entityManager, selection, fallbackTarget);

        if (count > 0)
        {
            CreateCleanupRequest(entityManager);
        }

        return count;
    }

    public static bool CanDeleteTarget(EntityManager entityManager, Entity target)
    {
        return target != Entity.Null
            && entityManager.Exists(target)
            && EntityLifecycle.CanUse(entityManager, target);
    }

    public static Entity CreateCleanupRequest(EntityManager entityManager)
    {
        return CreateOrMergeDebugTickRequest(entityManager, TickPipelineFlags.Cleanup);
    }

    public static Entity CreateFullTickRequest(EntityManager entityManager)
    {
        return CreateOrMergeDebugTickRequest(
            entityManager,
            TickPipelineFlags.ActiveGameplay | TickPipelineFlags.BehaviorVm | TickPipelineFlags.Commit | TickPipelineFlags.AdvanceSimulation);
    }

    public static Entity CreatePresentationTickRequest(EntityManager entityManager)
    {
        return CreateOrMergeDebugTickRequest(
            entityManager,
            TickPipelineFlags.ActiveGameplay | TickPipelineFlags.AdvanceSimulation);
    }

    public static bool CanApplyPortGameplayEffect(EntityManager entityManager, Entity target)
    {
        return target != Entity.Null
            && entityManager.Exists(target)
            && EntityLifecycle.CanUse(entityManager, target)
            && entityManager.HasComponent<RuntimeDebugFixtureTag>(target)
            && entityManager.HasComponent<GridPosition>(target);
    }

    public static Entity ApplyPortGameplayEffect(EntityManager entityManager, Entity target, RuntimeWorldEditorDirection direction)
    {
        if (!TryGetPortSpec(direction, out var specId))
        {
            GameplayPortDiagnostics.Log("RWE apply skipped: unknown direction=" + direction
                + " target=" + GameplayPortDiagnostics.Format(target));
            return Entity.Null;
        }

        PortEffectSpecRegistration.Register();
        return ApplyGameplayEffect(entityManager, target, specId, direction.ToString());
    }

    public static Entity ApplyGameplayEffect(EntityManager entityManager, Entity target, GameplayEffectSpecId specId, string label)
    {
        if (!CanApplyPortGameplayEffect(entityManager, target))
        {
            GameplayPortDiagnostics.Log("RWE apply skipped: target=" + GameplayPortDiagnostics.Format(target)
                + " label=" + label
                + " exists=" + (target != Entity.Null && entityManager.Exists(target))
                + " usable=" + EntityLifecycle.CanUse(entityManager, target)
                + " fixture=" + (target != Entity.Null && entityManager.Exists(target) && entityManager.HasComponent<RuntimeDebugFixtureTag>(target))
                + " grid=" + (target != Entity.Null && entityManager.Exists(target) && entityManager.HasComponent<GridPosition>(target)));
            return Entity.Null;
        }

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectApplyRequest
        {
            SpecId = specId,
            Source = target,
            Instigator = target,
            Target = target
        });
        var tickRequest = CreateOrMergeDebugTickRequest(entityManager, TickPipelineFlags.ActiveGameplay);
        GameplayPortDiagnostics.Log("RWE apply request: request=" + GameplayPortDiagnostics.Format(request)
            + " target=" + GameplayPortDiagnostics.Format(target)
            + " label=" + label
            + " spec=" + GameplayPortDiagnostics.Format(specId)
            + " tickRequest=" + GameplayPortDiagnostics.Format(tickRequest));
        return request;
    }

    public static Entity CreateMoveBehaviorStartRequest(EntityManager entityManager, Entity actor, RuntimeWorldEditorDirection direction)
    {
        if (!TryGetMoveCommandBinding(out var binding) || !CanCreateMoveBehaviorStartRequest(entityManager, actor))
        {
            Log("CreateMoveBehaviorStartRequest skipped: actor=" + FormatEntityForLog(actor)
                + " direction=" + direction
                + " candidate=" + MovePushDebugPlayerControlUtility.DescribeControlledCandidate(entityManager, actor, 0UL));
            return Entity.Null;
        }

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorStartRequest
        {
            Owner = actor,
            Anchor = actor,
            RuntimeId = CreateRuntimeId(NextRuntimeSequence(entityManager)),
            DefinitionId = binding.DefinitionId
        });
        entityManager.AddComponentData(request, new BehaviorRuntimeRequestInputTarget
        {
            RequestTypeId = binding.RequestTypeId,
            Target = ResolveCommandTarget(binding, actor)
        });
        entityManager.AddComponentData(request, new MoveDirection
        {
            Value = ToGridDirection(direction)
        });
        Log("CreateMoveBehaviorStartRequest created: request=" + FormatEntityForLog(request)
            + " actor=" + FormatEntityForLog(actor)
            + " direction=" + direction
            + " gridDirection=" + ToGridDirection(direction));
        return request;
    }

    public static bool TryGetMoveCommandBinding(out BehaviorStaticCommandBinding binding)
    {
        return BehaviorGeneratedCommandBindingCatalog.TryGetBinding(
            new BehaviorCommandId { Value = DebugMoveCommandId },
            out binding);
    }

    private static Entity ResolveCommandTarget(BehaviorStaticCommandBinding binding, Entity owner)
    {
        return binding.TargetBindingId.Value == BehaviorCommandTargetBindings.Owner.Value ? owner : Entity.Null;
    }

    public static bool CanCreateMoveBehaviorStartRequest(EntityManager entityManager, Entity actor)
    {
        if (actor == Entity.Null
            || !entityManager.Exists(actor)
            || !EntityLifecycle.CanUse(entityManager, actor)
            || !entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(actor))
        {
            return false;
        }

        var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(actor);
        return metadata.Kind == RuntimeWorldEditorEntityKind.Actor
            && entityManager.HasComponent<GridPosition>(actor)
            && entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(actor);
    }

    public static bool CanSetPlayerControllerBodySource(EntityManager entityManager, Entity source)
    {
        if (source == Entity.Null
            || !entityManager.Exists(source)
            || !EntityLifecycle.CanUse(entityManager, source)
            || !entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(source)
            || !entityManager.HasComponent<GridPosition>(source)
            || !entityManager.HasComponent<StableEntityId>(source))
        {
            return false;
        }

        var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(source);
        return metadata.Kind == RuntimeWorldEditorEntityKind.Actor
            && entityManager.HasComponent<RuntimeDebugFixtureTag>(source);
    }

    public static Entity FindPlayerControllerBodySource(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerControllerBodySource>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var selected = Entity.Null;
        ulong selectedStableId = ulong.MaxValue;

        for (var i = 0; i < entities.Length; i++)
        {
            var candidate = entities[i];

            if (!EntityLifecycle.CanUse(entityManager, candidate))
            {
                continue;
            }

            var candidateStableId = entityManager.HasComponent<StableEntityId>(candidate)
                ? entityManager.GetComponentData<StableEntityId>(candidate).Value
                : ulong.MaxValue;

            if (selected == Entity.Null
                || candidateStableId < selectedStableId
                || (candidateStableId == selectedStableId && candidate.Index < selected.Index))
            {
                selected = candidate;
                selectedStableId = candidateStableId;
            }
        }

        return selected;
    }

    public static Entity FindPlayerControllerBodySource(EntityManager entityManager, Entity source)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerControllerBodySource>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var control = entities[i];

            if (!EntityLifecycle.CanUse(entityManager, control))
            {
                continue;
            }

            if (entityManager.GetComponentData<PlayerControllerBodySource>(control).SourceEntity == source)
            {
                return control;
            }
        }

        return Entity.Null;
    }

    public static RuntimeWorldEditorMovePushInspection InspectMovePush(EntityManager entityManager, Entity selected)
    {
        var inspection = new RuntimeWorldEditorMovePushInspection
        {
            Tick = ReadSimulationTick(entityManager),
            Selected = InspectMovePushEntity(entityManager, selected)
        };

        InspectRequests(entityManager, ref inspection);
        return inspection;
    }

    public static bool SaveLayout(EntityManager entityManager, RuntimeWorldEditorSelectionSet selection, string directory, string name, out string path, out string reason)
    {
        path = "";
        reason = "";

        selection.RemoveMissing(entityManager);

        if (selection.Count == 0)
        {
            reason = "selection is empty";
            return false;
        }

        var normalized = NormalizeLayoutName(name);

        if (string.IsNullOrWhiteSpace(normalized))
        {
            reason = "name is empty";
            return false;
        }

        Directory.CreateDirectory(directory);
        path = Path.Combine(directory, normalized + LayoutExtension);
        var json = JsonConvert.SerializeObject(selection.ToLayoutDocument(normalized), Formatting.Indented);
        File.WriteAllText(path, json);
        return true;
    }

    public static bool TryLoadLayout(string path, out RuntimeWorldEditorLayoutDocument document, out string reason)
    {
        document = null;
        reason = "";

        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            reason = "missing file";
            return false;
        }

        try
        {
            document = JsonConvert.DeserializeObject<RuntimeWorldEditorLayoutDocument>(File.ReadAllText(path));
        }
        catch (Exception exception)
        {
            reason = "parse failed: " + exception.Message;
            return false;
        }

        if (document == null)
        {
            reason = "invalid json";
            return false;
        }

        if (document.Entries == null)
        {
            document.Entries = new List<RuntimeWorldEditorLayoutEntry>();
        }

        for (var i = 0; i < document.Entries.Count; i++)
        {
            var entry = document.Entries[i];

            if (string.IsNullOrEmpty(entry.ClassId) && !string.IsNullOrEmpty(entry.Kind))
            {
                entry.ClassId = entry.Kind;
            }

            if (string.IsNullOrEmpty(entry.EffectClassId) && !string.IsNullOrEmpty(entry.EffectKind))
            {
                entry.EffectClassId = entry.EffectKind;
            }

            if (entry.PortDirections == null)
            {
                entry.PortDirections = new List<string>();
            }

            if (entry.ActiveSpecIds == null)
            {
                entry.ActiveSpecIds = new List<ulong>();
            }

            if (entry.ActiveSpecIds.Count == 0)
            {
                var migrated = ResolveActiveSpecIdsFromEntry(entry);

                for (var j = 0; j < migrated.Count; j++)
                {
                    entry.ActiveSpecIds.Add(migrated[j].Value);
                }
            }
        }

        return true;
    }

    public static IReadOnlyList<string> ListLayoutFiles(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return Array.Empty<string>();
        }

        var files = Directory.GetFiles(directory, "*" + LayoutExtension);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        return files;
    }

    public static int PlaceLayout(EntityManager entityManager, RuntimeWorldEditorLayoutDocument document, int2 anchor)
    {
        if (document == null || document.Entries == null)
        {
            return 0;
        }

        var count = 0;

        for (var i = 0; i < document.Entries.Count; i++)
        {
            var entry = document.Entries[i];
            var kind = ParseEntityKind(entry.ClassId);
            var direction = ParseEnum(entry.Direction, RuntimeWorldEditorDirection.Right);
            var entity = CreateEntity(entityManager, kind, anchor + new int2(entry.OffsetX, entry.OffsetY), direction);
            ApplyActiveSpecIds(entityManager, entity, ResolveActiveSpecIdsFromEntry(entry), "layout");
            count++;
        }

        return count;
    }

    public static List<RuntimeWorldEditorGhostCell> BuildGhostCells(RuntimeWorldEditorState state)
    {
        var cells = new List<RuntimeWorldEditorGhostCell>();

        if (state.BoxSelection.IsDragging)
        {
            AddBoxSelectionGhost(cells, state.BoxSelection.StartCell, state.BoxSelection.CurrentCell);
            return cells;
        }

        if (!state.HasHoverCell)
        {
            return cells;
        }

        if (state.ToolState == RuntimeWorldEditorToolState.StructureGhostPlacement && state.LoadedLayout != null)
        {
            for (var i = 0; i < state.LoadedLayout.Entries.Count; i++)
            {
                var entry = state.LoadedLayout.Entries[i];
                cells.Add(CreateGhostCell(state.HoverCell + new int2(entry.OffsetX, entry.OffsetY), new Color(0.3f, 0.75f, 1f, 0.22f), new Color(0.3f, 0.75f, 1f, 0.95f)));
            }

            return cells;
        }

        cells.Add(CreateGhostCell(state.HoverCell, ColorForSlot(state.CurrentSlot, 0.22f), ColorForSlot(state.CurrentSlot, 0.92f)));
        return cells;
    }

    public static List<GameplayEffectSpecId> ResolveActiveSpecIdsFromEntry(RuntimeWorldEditorLayoutEntry entry)
    {
        var list = new List<GameplayEffectSpecId>();

        if (entry == null)
        {
            return list;
        }

        if (entry.ActiveSpecIds != null && entry.ActiveSpecIds.Count > 0)
        {
            for (var i = 0; i < entry.ActiveSpecIds.Count; i++)
            {
                list.Add(new GameplayEffectSpecId { Value = entry.ActiveSpecIds[i] });
            }

            return list;
        }

        if (string.Equals(entry.EffectClassId, "TemporaryPort", StringComparison.OrdinalIgnoreCase))
        {
            AppendLegacyPortDirectionAsSpecId(entry.PortDirection, list);

            if (entry.PortDirections != null)
            {
                for (var i = 0; i < entry.PortDirections.Count; i++)
                {
                    AppendLegacyPortDirectionAsSpecId(entry.PortDirections[i], list);
                }
            }
        }

        return list;
    }

    private static void AppendLegacyPortDirectionAsSpecId(string direction, List<GameplayEffectSpecId> output)
    {
        if (string.IsNullOrEmpty(direction))
        {
            return;
        }

        var parsed = ParseEnum(direction, RuntimeWorldEditorDirection.None);
        var specId = LegacyPortDirectionToSpecId(parsed);

        if (specId.Value == 0UL)
        {
            return;
        }

        for (var i = 0; i < output.Count; i++)
        {
            if (output[i].Value == specId.Value)
            {
                return;
            }
        }

        output.Add(specId);
    }

    private static GameplayEffectSpecId LegacyPortDirectionToSpecId(RuntimeWorldEditorDirection direction)
    {
        switch (direction)
        {
            case RuntimeWorldEditorDirection.Right:
                return GameplayPortEffectSpecIds.Right;
            case RuntimeWorldEditorDirection.Down:
                return GameplayPortEffectSpecIds.Down;
            case RuntimeWorldEditorDirection.Left:
                return GameplayPortEffectSpecIds.Left;
            case RuntimeWorldEditorDirection.Up:
                return GameplayPortEffectSpecIds.Up;
            default:
                return new GameplayEffectSpecId { Value = 0UL };
        }
    }

    public static void ApplyActiveSpecIds(EntityManager entityManager, Entity entity, IReadOnlyList<GameplayEffectSpecId> specIds, string label)
    {
        if (specIds == null || specIds.Count == 0)
        {
            return;
        }

        for (var i = 0; i < specIds.Count; i++)
        {
            var specId = specIds[i];
            TryEnsurePortSpecRegistered(specId);

            if (!GameplayEffectStaticSpecRegistry.TryGet(specId, out _))
            {
                GameplayPortDiagnostics.Log("layout apply skipped: spec=" + GameplayPortDiagnostics.Format(specId)
                    + " target=" + GameplayPortDiagnostics.Format(entity)
                    + " ReasonId =unregistered label=" + (label ?? "")
                    + "/" + specId.Value);
                continue;
            }

            ApplyGameplayEffect(entityManager, entity, specId, (label ?? "") + "/" + specId.Value);
        }
    }

    public static Color ColorForSlot(RuntimeWorldEditorSlot slot, float alpha)
    {
        return slot switch
        {
            RuntimeWorldEditorSlot.Actor => new Color(0.35f, 0.9f, 1f, alpha),
            RuntimeWorldEditorSlot.PushBox => new Color(1f, 0.86f, 0.18f, alpha),
            RuntimeWorldEditorSlot.Wall => new Color(1f, 0.35f, 0.2f, alpha),
            RuntimeWorldEditorSlot.Delete => new Color(1f, 0.2f, 0.2f, alpha),
            RuntimeWorldEditorSlot.Select => new Color(0.95f, 1f, 0.45f, alpha),
            RuntimeWorldEditorSlot.Drag => new Color(0.6f, 0.8f, 1f, alpha),
            _ => new Color(0.9f, 0.9f, 0.9f, alpha)
        };
    }

    public static string NormalizeLayoutName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var chars = value.Trim().ToCharArray();
        var invalid = Path.GetInvalidFileNameChars();

        for (var i = 0; i < chars.Length; i++)
        {
            if (char.IsWhiteSpace(chars[i]) || invalid.Contains(chars[i]))
            {
                chars[i] = '_';
            }
        }

        return new string(chars).Trim('_', '.');
    }

    public static string LayoutDirectory()
    {
        return Path.Combine(Application.dataPath, "DebugLayouts");
    }

    private static RuntimeWorldEditorEntityKind ResolveKind(EntityManager entityManager, Entity entity)
    {
        if (entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(entity))
        {
            return entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity).Kind;
        }

        if (entityManager.HasComponent<PushableTag>(entity))
        {
            return RuntimeWorldEditorEntityKind.PushBox;
        }

        return RuntimeWorldEditorEntityKind.Wall;
    }

    private static bool CanWriteDebugPosition(EntityManager entityManager, Entity entity)
    {
        return entityManager.Exists(entity)
            && entityManager.HasComponent<RuntimeDebugFixtureTag>(entity)
            && entityManager.HasComponent<GridPosition>(entity);
    }

    private static void AddOrUpdateNodeView(EntityManager entityManager, Entity source)
    {
        var view = new BehaviorPresentationNodeView
        {
            Source = source,
            Body = Entity.Null,
            TreeRoot = Entity.Null,
            GridPosition = entityManager.GetComponentData<GridPosition>(source).Value,
            StableId = entityManager.GetComponentData<StableEntityId>(source).Value,
            Tick = ReadSimulationTick(entityManager)
        };

        if (entityManager.HasComponent<BehaviorPresentationNodeView>(source))
        {
            entityManager.SetComponentData(source, view);
            return;
        }

        entityManager.AddComponentData(source, view);
    }

    private static Entity CreateRigidBody(EntityManager entityManager, Entity member)
    {
        Log("CreateRigidBody begin: member=" + FormatEntityForLog(member)
            + " hasOwner=" + entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member));
        EnsureRigidBodySourceGrant(entityManager, member);
        CreateOrMergeDebugTickRequest(entityManager, TickPipelineFlags.ActiveGameplay);

        if (entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member))
        {
            var owner = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(member);

            if (owner.Body != Entity.Null && entityManager.Exists(owner.Body))
            {
                Log("CreateRigidBody reuse: member=" + FormatEntityForLog(member) + " body=" + FormatEntityForLog(owner.Body));
                return owner.Body;
            }

            Log("CreateRigidBody stale owner: member=" + FormatEntityForLog(member) + " oldBody=" + FormatEntityForLog(owner.Body));
        }

        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new BodyTag<RigidBodyScopeTag>());
        var members = entityManager.AddBuffer<BodyMember>(body);
        members.Add(new BodyMember { Member = member });

        if (entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(member))
        {
            entityManager.SetComponentData(member, new BodyMemberOwner<RigidBodyScopeTag>
            {
                Body = body,
                IsAmbiguous = 0
            });
        }
        else
        {
            entityManager.AddComponentData(member, new BodyMemberOwner<RigidBodyScopeTag>
            {
                Body = body,
                IsAmbiguous = 0
            });
        }

        Log("CreateRigidBody created: member=" + FormatEntityForLog(member) + " body=" + FormatEntityForLog(body));
        return body;
    }

    private static void EnsureRigidBodySourceGrant(EntityManager entityManager, Entity member)
    {
        if (member == Entity.Null
            || !entityManager.Exists(member)
            || !EntityLifecycle.CanUse(entityManager, member)
            || HasRigidBodySourceGrant(entityManager, member)
            || HasPendingRigidBodySourceGrantRequest(entityManager, member))
        {
            return;
        }

        new RelationCrud(entityManager).GrantBodySource<RigidBodyScopeTag>(member, StaticRigidBodySourceGrantKey);
    }

    private static bool HasRigidBodySourceGrant(EntityManager entityManager, Entity member)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrant<RigidBodyScopeTag>>());
        using var grants = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < grants.Length; i++)
        {
            var grant = entityManager.GetComponentData<BodySourceGrant<RigidBodyScopeTag>>(grants[i]);

            if (grant.Source == member && grant.Key.Value == StaticRigidBodySourceGrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasPendingRigidBodySourceGrantRequest(EntityManager entityManager, Entity member)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BodySourceGrantRequest<RigidBodyScopeTag>>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var request = entityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Source == member && request.Key.Value == StaticRigidBodySourceGrantKey.Value)
            {
                return true;
            }
        }

        return false;
    }

    private static Entity CreateOrMergeDebugTickRequest(EntityManager entityManager, TickPipelineFlags flags)
    {
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadWrite<TickDriverRequest>());
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = entityManager.GetComponentData<TickDriverRequest>(requestEntity);

            if (request.SourceId != DebugSourceId)
            {
                continue;
            }

            var before = request.Flags;
            request.Flags |= flags;
            entityManager.SetComponentData(requestEntity, request);
            GameplayPortDiagnostics.Log("TickRequest merge: request=" + GameplayPortDiagnostics.Format(requestEntity)
                + " before=" + before + " add=" + flags + " after=" + request.Flags);
            return requestEntity;
        }

        var created = RuntimeDebugUtility.CreateTickDriverRequest(entityManager, flags, DebugSourceId);
        GameplayPortDiagnostics.Log("TickRequest create: request=" + GameplayPortDiagnostics.Format(created)
            + " flags=" + flags);
        return created;
    }

    private static RuntimeWorldEditorMovePushEntityFacts InspectMovePushEntity(EntityManager entityManager, Entity entity)
    {
        var facts = new RuntimeWorldEditorMovePushEntityFacts
        {
            Entity = entity,
            Exists = entity != Entity.Null && entityManager.Exists(entity)
        };

        if (!facts.Exists)
        {
            return facts;
        }

        facts.HasGridPosition = entityManager.HasComponent<GridPosition>(entity);
        facts.HasGridBlocker = entityManager.HasComponent<GridBlockerTag>(entity);
        facts.HasPushable = entityManager.HasComponent<PushableTag>(entity);
        facts.HasRigidBodyMemberOwner = entityManager.HasComponent<BodyMemberOwner<RigidBodyScopeTag>>(entity);

        if (facts.HasGridPosition)
        {
            facts.GridPosition = entityManager.GetComponentData<GridPosition>(entity).Value;
        }

        if (facts.HasRigidBodyMemberOwner)
        {
            facts.Body = entityManager.GetComponentData<BodyMemberOwner<RigidBodyScopeTag>>(entity).Body;
        }

        facts.OwnedPortDirections = BuildOwnedPortDirections(entityManager, entity);
        facts.HardEdgeCount = CountHardEdges(entityManager, entity);
        return facts;
    }

    private static FixedString64Bytes BuildOwnedPortDirections(EntityManager entityManager, Entity entity)
    {
        return BuildOwnedPortDirectionsLabel(entityManager, entity);
    }

    public static FixedString64Bytes BuildOwnedPortDirectionsLabel(EntityManager entityManager, Entity entity)
    {
        var builder = new FixedString64Bytes();
        AppendOwnedPortDirection(entityManager, entity, GameplayPortTagIds.Right, "Right", ref builder);
        AppendOwnedPortDirection(entityManager, entity, GameplayPortTagIds.Down, "Down", ref builder);
        AppendOwnedPortDirection(entityManager, entity, GameplayPortTagIds.Left, "Left", ref builder);
        AppendOwnedPortDirection(entityManager, entity, GameplayPortTagIds.Up, "Up", ref builder);
        return builder;
    }

    public static int CountHardEdgesPublic(EntityManager entityManager, Entity entity)
    {
        return CountHardEdges(entityManager, entity);
    }

    private static void AppendOwnedPortDirection(
        EntityManager entityManager,
        Entity entity,
        GameplayTagId tag,
        string label,
        ref FixedString64Bytes builder)
    {
        if (!new GameplayTagViewQuery(entityManager).HasTag(entity, tag))
        {
            return;
        }

        if (builder.Length > 0)
        {
            builder.Append(",");
        }

        builder.Append(label);
    }

    private static int CountHardEdges(EntityManager entityManager, Entity entity)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphEdge>(),
            ComponentType.ReadOnly<HardEdgeTag>());
        using var edges = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (var i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(entityManager, edge))
            {
                continue;
            }

            var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);

            if ((graphEdge.A == entity || graphEdge.B == entity)
                && EntityLifecycle.CanUse(entityManager, graphEdge.A)
                && EntityLifecycle.CanUse(entityManager, graphEdge.B))
            {
                count++;
            }
        }

        return count;
    }

    private static void InspectRequests(EntityManager entityManager, ref RuntimeWorldEditorMovePushInspection inspection)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = entityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (!BehaviorMovePushRequestTypes.IsMoveOrPush(request.RequestTypeId))
            {
                continue;
            }

            inspection.MovePushRequestCount++;
            var snapshot = InspectRequest(entityManager, requestEntity, request);

            if (snapshot.IsPush)
            {
                inspection.PushRequestCount++;

                if (!inspection.LatestPush.Exists || IsNewer(request, inspection.LatestPush, entityManager))
                {
                    inspection.LatestPush = snapshot;
                }
            }
            else if (snapshot.IsMove && (!inspection.LatestMove.Exists || IsNewer(request, inspection.LatestMove, entityManager)))
            {
                inspection.LatestMove = snapshot;
            }
        }
    }

    private static RuntimeWorldEditorMovePushRequestSnapshot InspectRequest(EntityManager entityManager, Entity requestEntity, BehaviorRequest request)
    {
        var snapshot = new RuntimeWorldEditorMovePushRequestSnapshot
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
            snapshot.ResultClassId = terminal.ResultClassId;
            snapshot.TerminalReason = terminal.ReasonId;
        }

        if (entityManager.HasBuffer<BehaviorTraceRecord>(requestEntity))
        {
            var traces = entityManager.GetBuffer<BehaviorTraceRecord>(requestEntity);
            snapshot.TraceCount = traces.Length;

            if (traces.Length > 0)
            {
                var trace = traces[traces.Length - 1];
                snapshot.LatestTrace = new RuntimeWorldEditorTraceSnapshot
                {
                    Exists = true,
                    Tick = trace.Tick,
                    Stage = trace.Stage,
                    Kind = trace.Kind,
                    ModuleId = trace.ModuleId,
                    StageId = trace.StageId,
                    KindId = trace.KindId,
                    Reason = trace.ReasonId,
                    RelatedRequestId = trace.RelatedRequestId,
                    RelatedRequestEntity = trace.RelatedRequestEntity,
                    PlanId = trace.PlanId,
                    TargetEntity = trace.TargetEntity,
                    Cell = trace.Cell,
                    Detail = trace.Detail,
                    Label = trace.Label
                };
            }
        }

        return snapshot;
    }

    private static bool IsNewer(BehaviorRequest candidate, RuntimeWorldEditorMovePushRequestSnapshot current, EntityManager entityManager)
    {
        if (!current.Exists || !entityManager.Exists(current.Entity))
        {
            return true;
        }

        var currentRequest = entityManager.GetComponentData<BehaviorRequest>(current.Entity);
        return candidate.RequestId.LocalSequence > currentRequest.RequestId.LocalSequence
            || candidate.CreatedTick > currentRequest.CreatedTick;
    }

    private static ulong NextStableId(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(StableEntityId));
        using var entities = query.ToEntityArray(Allocator.Temp);
        var stableId = StableIdBase;

        for (var i = 0; i < entities.Length; i++)
        {
            var current = entityManager.GetComponentData<StableEntityId>(entities[i]).Value;

            if (current >= stableId)
            {
                stableId = current + 1UL;
            }
        }

        return stableId;
    }

    private static uint NextRuntimeSequence(EntityManager entityManager)
    {
        using var runtimeQuery = entityManager.CreateEntityQuery(typeof(BehaviorRuntimeId));
        using var runtimeEntities = runtimeQuery.ToEntityArray(Allocator.Temp);
        using var startQuery = entityManager.CreateEntityQuery(typeof(BehaviorStartRequest));
        using var startRequests = startQuery.ToEntityArray(Allocator.Temp);
        uint sequence = 1;

        for (var i = 0; i < runtimeEntities.Length; i++)
        {
            var runtimeId = entityManager.GetComponentData<BehaviorRuntimeId>(runtimeEntities[i]).Value;
            sequence = math.max(sequence, NextRuntimeSequenceAfter(runtimeId));
        }

        for (var i = 0; i < startRequests.Length; i++)
        {
            var request = entityManager.GetComponentData<BehaviorStartRequest>(startRequests[i]);
            sequence = math.max(sequence, NextRuntimeSequenceAfter(request.RuntimeId.Value));
        }

        return sequence;
    }

    private static uint NextRuntimeSequenceAfter(ulong runtimeId)
    {
        if (runtimeId < BehaviorRuntimeId
            || runtimeId >= BehaviorRuntimeId + uint.MaxValue)
        {
            return 1;
        }

        return (uint)(runtimeId - BehaviorRuntimeId + 2UL);
    }

    private static BehaviorRuntimeId CreateRuntimeId(uint sequence)
    {
        return new BehaviorRuntimeId { Value = BehaviorRuntimeId + sequence - 1UL };
    }

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));
        return query.IsEmptyIgnoreFilter ? 0 : entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }

    private static GridDirection ToGridDirection(RuntimeWorldEditorDirection direction)
    {
        switch (direction)
        {
            case RuntimeWorldEditorDirection.Left:
                return GridDirection.Left;
            case RuntimeWorldEditorDirection.Up:
                return GridDirection.Up;
            case RuntimeWorldEditorDirection.Down:
                return GridDirection.Down;
            default:
                return GridDirection.Right;
        }
    }

    private static bool TryGetPortSpec(RuntimeWorldEditorDirection direction, out GameplayEffectSpecId specId)
    {
        switch (direction)
        {
            case RuntimeWorldEditorDirection.Right:
                specId = GameplayPortEffectSpecIds.Right;
                return true;
            case RuntimeWorldEditorDirection.Down:
                specId = GameplayPortEffectSpecIds.Down;
                return true;
            case RuntimeWorldEditorDirection.Left:
                specId = GameplayPortEffectSpecIds.Left;
                return true;
            case RuntimeWorldEditorDirection.Up:
                specId = GameplayPortEffectSpecIds.Up;
                return true;
            default:
                specId = default;
                return false;
        }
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

    private static void AddBoxSelectionGhost(List<RuntimeWorldEditorGhostCell> cells, int2 a, int2 b)
    {
        var min = math.min(a, b);
        var max = math.max(a, b);

        for (var x = min.x; x <= max.x; x++)
        {
            for (var y = min.y; y <= max.y; y++)
            {
                cells.Add(CreateGhostCell(new int2(x, y), new Color(1f, 0.82f, 0.15f, 0.18f), new Color(1f, 0.85f, 0.2f, 0.85f)));
            }
        }
    }

    private static RuntimeWorldEditorGhostCell CreateGhostCell(int2 cell, Color fill, Color border)
    {
        return new RuntimeWorldEditorGhostCell { Cell = cell, Fill = fill, Border = border };
    }

    private static T ParseEnum<T>(string value, T fallback)
        where T : struct
    {
        return Enum.TryParse(value, out T parsed) ? parsed : fallback;
    }

    private static RuntimeWorldEditorEntityKind ParseEntityKind(string value)
    {
        if (string.Equals(value, "Ball", StringComparison.OrdinalIgnoreCase))
        {
            return RuntimeWorldEditorEntityKind.PushBox;
        }

        if (string.Equals(value, "Blocker", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "Conveyor", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "PortConnector", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "RotatePivot", StringComparison.OrdinalIgnoreCase))
        {
            return RuntimeWorldEditorEntityKind.Wall;
        }

        return ParseEnum(value, RuntimeWorldEditorEntityKind.Wall);
    }

    private static string FormatEntityForLog(Entity entity)
    {
        return MovePushDebugPlayerControlUtility.FormatEntity(entity);
    }

    private static void Log(string message)
    {
        if (LogDiagnostics)
        {
            Debug.Log(MovePushDebugPlayerControlUtility.LogPrefix + " " + message);
        }
    }
}

public sealed class RuntimeWorldEditor : MonoBehaviour
{
    private readonly RuntimeWorldEditorState state = new RuntimeWorldEditorState();
    private Rect windowRect = new Rect(980f, 16f, 520f, 680f);
    private Rect contextMenuRect = new Rect(700f, 280f, 280f, 340f);
    private Vector2 scroll;
    private Vector2 layoutScroll;
    private string saveName = "debug-selection";
    private bool contextMenuOpen;

    public bool DebugEnabled = true;
    public bool Visible = true;
    public bool LogInputDiagnostics;
    public KeyCode ToggleKey = KeyCode.F4;
    public RuntimeWorldEditorGridPlane GridPlane = RuntimeWorldEditorGridPlane.XZ;
    public float CellSize = 1f;

    public RuntimeWorldEditorState State => state;

    private void Update()
    {
        if (!DebugEnabled)
        {
            state.ClearHoverCell();
            contextMenuOpen = false;
            return;
        }

        if (Input.GetKeyDown(ToggleKey))
        {
            Visible = !Visible;
        }

        if (!Visible)
        {
            return;
        }

        HandleKeyboard();
        HandlePointer();
    }

    private void OnGUI()
    {
        if (!DebugEnabled)
        {
            return;
        }

        if (!Visible)
        {
            return;
        }

        DrawGhostOverlay();
        windowRect = GUI.Window(5051, windowRect, DrawWindow, "Runtime World Editor");

        if (contextMenuOpen)
        {
            contextMenuRect = GUI.Window(5052, contextMenuRect, DrawContextMenu, "Selection");
        }
    }

    private void DrawWindow(int id)
    {
        var world = World.DefaultGameObjectInjectionWorld;
        GUILayout.Label("Mode: Layout  Tool: " + state.CurrentSlot + "  Palette: " + state.PaletteClassId);
        GUILayout.Label("Coord: " + (state.HasHoverCell ? FormatInt2(state.HoverCell) : "-") + "  Dir: " + state.BuildDirection + "  Selected: " + FormatEntity(state.SelectedEntity));
        GUILayout.Label("State: " + state.ToolState + "  Selection: " + state.Selection.Count);
        GUILayout.Label(state.LastResult);
        GUILayout.Space(6f);

        if (world == null || !world.IsCreated)
        {
            GUILayout.Label("World: none");
            GUI.DragWindow();
            return;
        }

        scroll = GUILayout.BeginScrollView(scroll);
        DrawPalette();
        DrawMovePushControls(world.EntityManager);
        DrawSelectionPanel(world.EntityManager);
        DrawLayoutPanel(world.EntityManager);
        DrawWorldSnapshot(world.EntityManager);
        GUILayout.EndScrollView();
        GUI.DragWindow(new Rect(0f, 0f, windowRect.width, 24f));
    }

    private void DrawPalette()
    {
        GUILayout.Label("Base");
        GUILayout.BeginHorizontal();
        DrawSlotButton(RuntimeWorldEditorSlot.Select, "Q Select");
        DrawSlotButton(RuntimeWorldEditorSlot.Drag, "Drag");
        DrawSlotButton(RuntimeWorldEditorSlot.Delete, "Delete");
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        DrawSlotButton(RuntimeWorldEditorSlot.Actor, "1 Actor");
        DrawSlotButton(RuntimeWorldEditorSlot.PushBox, "2 PushBox");
        DrawSlotButton(RuntimeWorldEditorSlot.Wall, "3 Wall");

        if (GUILayout.Button("R Rotate: " + state.BuildDirection, GUILayout.Height(28f)))
        {
            state.RotateDirection();
        }

        GUILayout.EndHorizontal();
    }

    private void DrawMovePushControls(EntityManager entityManager)
    {
        GUILayout.Space(8f);
        GUILayout.Label("Move / Push");
        GUILayout.BeginHorizontal();
        GUI.enabled = RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, state.SelectedEntity);

        if (GUILayout.Button("Move Left"))
        {
            SubmitMove(entityManager, RuntimeWorldEditorDirection.Left);
        }

        if (GUILayout.Button("Move Right"))
        {
            SubmitMove(entityManager, RuntimeWorldEditorDirection.Right);
        }

        if (GUILayout.Button("Move Up"))
        {
            SubmitMove(entityManager, RuntimeWorldEditorDirection.Up);
        }

        if (GUILayout.Button("Move Down"))
        {
            SubmitMove(entityManager, RuntimeWorldEditorDirection.Down);
        }

        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUI.enabled = RuntimeWorldEditorUtility.CanSetPlayerControllerBodySource(entityManager, state.SelectedEntity);

        if (GUILayout.Button("Set Player"))
        {
            SubmitSetPlayer(entityManager);
        }

        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Full Tick"))
        {
            RuntimeWorldEditorUtility.CreateFullTickRequest(entityManager);
            state.LastResult = "tick: full";
        }

        if (GUILayout.Button("Presentation Tick"))
        {
            RuntimeWorldEditorUtility.CreatePresentationTickRequest(entityManager);
            state.LastResult = "tick: presentation";
        }

        if (GUILayout.Button("Cleanup Tick"))
        {
            RuntimeWorldEditorUtility.CreateCleanupRequest(entityManager);
            state.LastResult = "tick: cleanup";
        }

        GUILayout.EndHorizontal();
        DrawMovePushInspection(entityManager);
    }

    private void DrawSelectionPanel(EntityManager entityManager)
    {
        GUILayout.Space(8f);
        GUILayout.Label("Selection");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Add Selected"))
        {
            AddSelectedToSelection(entityManager);
        }

        if (GUILayout.Button("Clear"))
        {
            state.Selection.Clear();
            state.ToolState = RuntimeWorldEditorToolState.SingleCellTool;
            state.LastResult = "selection cleared";
        }

        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();

        GUI.enabled = state.Selection.Count > 0 || RuntimeWorldEditorUtility.CanDeleteTarget(entityManager, state.SelectedEntity);

        if (GUILayout.Button("Delete Selection (" + state.Selection.Count + ")"))
        {
            SubmitDelete(entityManager, state.SelectedEntity);
        }

        GUI.enabled = true;
        GUILayout.EndHorizontal();

        var snapshots = state.Selection.Snapshots();

        for (var i = 0; i < snapshots.Count; i++)
        {
            var snapshot = snapshots[i];
            var ports = RuntimeWorldEditorUtility.BuildOwnedPortDirectionsLabel(entityManager, snapshot.Entity);
            var hardEdges = RuntimeWorldEditorUtility.CountHardEdgesPublic(entityManager, snapshot.Entity);
            GUILayout.Label(FormatEntity(snapshot.Entity) + " " + snapshot.Kind + " cell=" + FormatInt2(snapshot.Cell)
                + " ports=" + (ports.Length > 0 ? ports.ToString() : "none")
                + " edges=" + hardEdges);
        }
    }

    private void DrawMovePushInspection(EntityManager entityManager)
    {
        var inspection = RuntimeWorldEditorUtility.InspectMovePush(entityManager, state.SelectedEntity);
        var selected = inspection.Selected;

        GUILayout.Label("Tick: " + inspection.Tick + "  Move/Push Requests: " + inspection.MovePushRequestCount);

        if (selected.Exists)
        {
            GUILayout.Label("Selected facts: grid=" + (selected.HasGridPosition ? FormatInt2(selected.GridPosition) : "none")
                + " blocker=" + YesNo(selected.HasGridBlocker)
                + " pushable=" + YesNo(selected.HasPushable)
                + " body=" + (selected.HasRigidBodyMemberOwner ? FormatEntity(selected.Body) : "none")
                + " ports=" + (selected.OwnedPortDirections.Length > 0 ? selected.OwnedPortDirections.ToString() : "none")
                + " hardEdges=" + selected.HardEdgeCount);
        }
        else
        {
            GUILayout.Label("Selected facts: none");
        }

        DrawRequestSnapshot("Move", inspection.LatestMove);
        DrawRequestSnapshot("Push", inspection.LatestPush);
    }

    private void DrawRequestSnapshot(string label, RuntimeWorldEditorMovePushRequestSnapshot snapshot)
    {
        if (!snapshot.Exists)
        {
            GUILayout.Label(label + ": none");
            return;
        }

        GUILayout.Label(label + ": " + FormatEntity(snapshot.Entity)
            + " target=" + FormatEntity(snapshot.Target)
            + " dir=" + FormatInt2(snapshot.Direction)
            + " ready=" + (snapshot.HasReadyTick ? snapshot.ReadyTick.ToString() : "none")
            + " waiting=" + YesNo(snapshot.IsWaitingForReadyTick)
            + " terminal=" + (snapshot.HasTerminal ? snapshot.ResultClassId + "/" + snapshot.TerminalReason : "none")
            + " trace=" + snapshot.TraceCount);

        if (snapshot.LatestTrace.Exists)
        {
            var trace = snapshot.LatestTrace;
            GUILayout.Label("  last trace: " + trace.Tick
                + " " + trace.Stage + "/" + trace.Kind
                + " module=" + trace.ModuleId.Value
                + " ids=" + trace.StageId.Value + "/" + trace.KindId.Value
                + " ReasonId =" + trace.Reason
                + " related=" + FormatEntity(trace.RelatedRequestEntity)
                + "#" + trace.RelatedRequestId.LocalSequence
                + " plan=" + FormatPlanId(trace.PlanId)
                + " entity=" + FormatEntity(trace.TargetEntity)
                + " cell=" + FormatInt2(trace.Cell)
                + " detail=" + trace.Detail
                + " label=" + trace.Label);
        }
    }

    private void DrawLayoutPanel(EntityManager entityManager)
    {
        GUILayout.Space(8f);
        GUILayout.Label("Layouts");
        GUILayout.BeginHorizontal();
        saveName = GUILayout.TextField(saveName);

        if (GUILayout.Button("Save", GUILayout.Width(80f)))
        {
            if (RuntimeWorldEditorUtility.SaveLayout(entityManager, state.Selection, RuntimeWorldEditorUtility.LayoutDirectory(), saveName, out var path, out var reason))
            {
                state.LastResult = "saved " + path;
            }
            else
            {
                state.LastResult = "save failed: " + reason;
            }
        }

        GUILayout.EndHorizontal();

        if (state.HasHoverCell)
        {
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Copy Here"))
            {
                state.LastResult = "copied: " + RuntimeWorldEditorUtility.CopySelectionTo(entityManager, state.Selection, state.HoverCell);
            }

            if (GUILayout.Button("Move Here"))
            {
                var count = RuntimeWorldEditorUtility.MoveSelectionTo(entityManager, state.Selection, state.HoverCell);
                state.LastResult = count == 0 ? "move skipped: only debug fixtures can move directly" : "moved: " + count;
            }

            if (GUILayout.Button("Place Loaded"))
            {
                state.LastResult = "placed layout: " + RuntimeWorldEditorUtility.PlaceLayout(entityManager, state.LoadedLayout, state.HoverCell);
            }

            GUILayout.EndHorizontal();
        }

        var files = RuntimeWorldEditorUtility.ListLayoutFiles(RuntimeWorldEditorUtility.LayoutDirectory());
        GUILayout.Label("layout files: " + files.Count);
        layoutScroll = GUILayout.BeginScrollView(layoutScroll, GUILayout.Height(120f));

        for (var i = 0; i < files.Count; i++)
        {
            var file = files[i];

            if (GUILayout.Button(Path.GetFileNameWithoutExtension(file), GUILayout.Height(24f)))
            {
                if (RuntimeWorldEditorUtility.TryLoadLayout(file, out var document, out var reason))
                {
                    state.LoadLayout(document, file);
                }
                else
                {
                    state.LastResult = "load failed: " + reason;
                }
            }
        }

        GUILayout.EndScrollView();
    }

    private void DrawWorldSnapshot(EntityManager entityManager)
    {
        GUILayout.Space(8f);
        GUILayout.Label("World Snapshots");
        using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<GridPosition>(), ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            if (!RuntimeWorldEditorUtility.TrySnapshot(entityManager, entities[i], out var snapshot))
            {
                continue;
            }

            GUILayout.Label(FormatEntity(snapshot.Entity) + " " + snapshot.Kind + " cell=" + FormatInt2(snapshot.Cell)
                + " dir=" + snapshot.Direction + " blocker=" + YesNo(snapshot.HasGridBlocker != 0)
                + " pushable=" + YesNo(snapshot.HasPushable != 0));
        }
    }

    private void DrawContextMenu(int id)
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            GUILayout.Label("World unavailable");
            GUI.DragWindow();
            return;
        }

        var entityManager = world.EntityManager;
        DrawContextMenuHeader(entityManager);
        DrawContextMenuGameplayEffects(entityManager);

        GUILayout.Space(6f);
        GUILayout.Label("Selection ops");

        if (GUILayout.Button("Delete selection/entity"))
        {
            SubmitDelete(entityManager, state.SelectedEntity);
            contextMenuOpen = false;
        }

        if (GUILayout.Button("Copy Here"))
        {
            var count = RuntimeWorldEditorUtility.CopySelectionTo(entityManager, state.Selection, state.HoverCell);
            state.LastResult = "copied: " + count;
            contextMenuOpen = false;
        }

        if (GUILayout.Button("Move Here"))
        {
            var count = RuntimeWorldEditorUtility.MoveSelectionTo(entityManager, state.Selection, state.HoverCell);
            state.LastResult = count == 0 ? "move skipped: only debug fixtures can move directly" : "moved: " + count;
            contextMenuOpen = false;
        }

        if (GUILayout.Button("Close"))
        {
            contextMenuOpen = false;
        }

        GUI.DragWindow(new Rect(0f, 0f, contextMenuRect.width, 24f));
    }

    private void DrawContextMenuHeader(EntityManager entityManager)
    {
        var targets = ResolveContextMenuTargets(entityManager);
        var hoverEntity = state.HasHoverCell
            ? RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, state.HoverCell)
            : Entity.Null;

        GUILayout.Label("Hover: " + (state.HasHoverCell ? FormatInt2(state.HoverCell) : "-")
            + "  hoverEntity=" + FormatEntity(hoverEntity));
        GUILayout.Label("Targets: " + targets.Count + " (selection=" + state.Selection.Count + ")");
    }

    private void DrawContextMenuGameplayEffects(EntityManager entityManager)
    {
        GUILayout.Space(4f);
        GUILayout.Label("Apply Gameplay Effect");

        var targets = ResolveContextMenuTargets(entityManager);
        GUI.enabled = targets.Count > 0;

        var lastCategory = "";
        for (var i = 0; i < GameplayEffectMenuCatalog.Count; i++)
        {
            var entry = GameplayEffectMenuCatalog.Get(i);

            if (entry.Category != lastCategory)
            {
                if (lastCategory.Length > 0)
                {
                    GUILayout.EndHorizontal();
                }

                GUILayout.Label(entry.Category);
                GUILayout.BeginHorizontal();
                lastCategory = entry.Category;
            }

            if (GUILayout.Button(entry.Label))
            {
                ApplyGameplayEffectToTargets(entityManager, entry, targets);
                contextMenuOpen = false;
            }
        }

        if (lastCategory.Length > 0)
        {
            GUILayout.EndHorizontal();
        }

        GUI.enabled = true;
    }

    private List<Entity> ResolveContextMenuTargets(EntityManager entityManager)
    {
        var targets = new List<Entity>();

        if (state.Selection.Count > 0)
        {
            var snapshots = state.Selection.Snapshots();
            for (var i = 0; i < snapshots.Count; i++)
            {
                targets.Add(snapshots[i].Entity);
            }
            return targets;
        }

        if (state.HasHoverCell)
        {
            var hovered = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, state.HoverCell);
            if (hovered != Entity.Null)
            {
                targets.Add(hovered);
                return targets;
            }
        }

        if (state.SelectedEntity != Entity.Null)
        {
            targets.Add(state.SelectedEntity);
        }

        return targets;
    }

    private void ApplyGameplayEffectToTargets(EntityManager entityManager, GameplayEffectMenuEntry entry, List<Entity> targets)
    {
        entry.EnsureRegistered?.Invoke();

        var applied = 0;
        var skipped = 0;
        for (var i = 0; i < targets.Count; i++)
        {
            var request = RuntimeWorldEditorUtility.ApplyGameplayEffect(entityManager, targets[i], entry.SpecId, entry.Category + "/" + entry.Label);
            if (request == Entity.Null)
            {
                skipped++;
            }
            else
            {
                applied++;
            }
        }

        state.LastResult = "GE " + entry.Category + "/" + entry.Label + ": applied=" + applied + " skipped=" + skipped;
        GameplayPortDiagnostics.Log("RWE menu apply: entry=" + entry.Category + "/" + entry.Label
            + " applied=" + applied + " skipped=" + skipped + " targetCount=" + targets.Count);
    }

    private void DrawSlotButton(RuntimeWorldEditorSlot slot, string label)
    {
        var previous = GUI.color;
        GUI.color = state.CurrentSlot == slot ? new Color(0.8f, 1f, 0.5f, 1f) : Color.white;

        if (GUILayout.Button(label, GUILayout.Height(28f)))
        {
            state.SelectSlot(slot);
        }

        GUI.color = previous;
    }

    private void DrawGhostOverlay()
    {
        var camera = Camera.main;

        if (camera == null)
        {
            return;
        }

        var ghosts = RuntimeWorldEditorUtility.BuildGhostCells(state);

        for (var i = 0; i < ghosts.Count; i++)
        {
            if (TryGetCellScreenRect(camera, ghosts[i].Cell, out var rect))
            {
                DrawRect(rect, ghosts[i].Fill);
                DrawRectBorder(rect, ghosts[i].Border, 2f);
            }
        }

        DrawPortAndEdgeOverlay(camera);
    }

    private void DrawPortAndEdgeOverlay(Camera camera)
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            return;
        }

        var entityManager = world.EntityManager;
        DrawOwnedPortArrows(camera, entityManager);
        DrawHardEdgeLines(camera, entityManager);
    }

    private void DrawOwnedPortArrows(Camera camera, EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<OwnedGameplayTag>(),
            ComponentType.ReadOnly<GridPosition>(),
            ComponentType.ReadOnly<GridPresenceTag>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var tagQuery = new GameplayTagViewQuery(entityManager);

        for (var i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if (!EntityLifecycle.CanUse(entityManager, entity))
            {
                continue;
            }

            if (!TryGetCellScreenRect(camera, entityManager.GetComponentData<GridPosition>(entity).Value, out var rect))
            {
                continue;
            }

            if (tagQuery.HasTag(entity, GameplayPortTagIds.Right))
            {
                DrawPortArrow(rect, RuntimeWorldEditorDirection.Right);
            }

            if (tagQuery.HasTag(entity, GameplayPortTagIds.Left))
            {
                DrawPortArrow(rect, RuntimeWorldEditorDirection.Left);
            }

            if (tagQuery.HasTag(entity, GameplayPortTagIds.Up))
            {
                DrawPortArrow(rect, RuntimeWorldEditorDirection.Up);
            }

            if (tagQuery.HasTag(entity, GameplayPortTagIds.Down))
            {
                DrawPortArrow(rect, RuntimeWorldEditorDirection.Down);
            }
        }
    }

    private void DrawHardEdgeLines(Camera camera, EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphEdge>(),
            ComponentType.ReadOnly<HardEdgeTag>());
        using var edges = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];

            if (!EntityLifecycle.CanUse(entityManager, edge))
            {
                continue;
            }

            var graphEdge = entityManager.GetComponentData<GraphEdge>(edge);

            if (!EntityLifecycle.CanUse(entityManager, graphEdge.A)
                || !EntityLifecycle.CanUse(entityManager, graphEdge.B)
                || !entityManager.HasComponent<GridPosition>(graphEdge.A)
                || !entityManager.HasComponent<GridPosition>(graphEdge.B))
            {
                continue;
            }

            if (!TryGetCellScreenRect(camera, entityManager.GetComponentData<GridPosition>(graphEdge.A).Value, out var rectA)
                || !TryGetCellScreenRect(camera, entityManager.GetComponentData<GridPosition>(graphEdge.B).Value, out var rectB))
            {
                continue;
            }

            DrawHardEdgeBetween(rectA, rectB);
        }
    }

    private static void DrawPortArrow(Rect cellRect, RuntimeWorldEditorDirection direction)
    {
        var color = new Color(0.4f, 1f, 0.5f, 0.95f);
        var thickness = Mathf.Max(3f, cellRect.height * 0.12f);
        var inset = thickness * 0.6f;

        switch (direction)
        {
            case RuntimeWorldEditorDirection.Right:
                DrawRect(new Rect(cellRect.xMax - thickness - inset, cellRect.yMin + cellRect.height * 0.35f,
                    thickness, cellRect.height * 0.30f), color);
                break;
            case RuntimeWorldEditorDirection.Left:
                DrawRect(new Rect(cellRect.xMin + inset, cellRect.yMin + cellRect.height * 0.35f,
                    thickness, cellRect.height * 0.30f), color);
                break;
            case RuntimeWorldEditorDirection.Up:
                DrawRect(new Rect(cellRect.xMin + cellRect.width * 0.35f, cellRect.yMin + inset,
                    cellRect.width * 0.30f, thickness), color);
                break;
            case RuntimeWorldEditorDirection.Down:
                DrawRect(new Rect(cellRect.xMin + cellRect.width * 0.35f, cellRect.yMax - thickness - inset,
                    cellRect.width * 0.30f, thickness), color);
                break;
        }
    }

    private static void DrawHardEdgeBetween(Rect a, Rect b)
    {
        var color = new Color(0.95f, 0.55f, 0.95f, 0.85f);
        var thickness = Mathf.Max(3f, Mathf.Min(a.height, b.height) * 0.12f);
        var ax = a.xMin + a.width * 0.5f;
        var ay = a.yMin + a.height * 0.5f;
        var bx = b.xMin + b.width * 0.5f;
        var by = b.yMin + b.height * 0.5f;

        if (Mathf.Abs(ax - bx) < 0.5f)
        {
            var minY = Mathf.Min(ay, by);
            var maxY = Mathf.Max(ay, by);
            DrawRect(new Rect(ax - thickness * 0.5f, minY, thickness, maxY - minY), color);
            return;
        }

        if (Mathf.Abs(ay - by) < 0.5f)
        {
            var minX = Mathf.Min(ax, bx);
            var maxX = Mathf.Max(ax, bx);
            DrawRect(new Rect(minX, ay - thickness * 0.5f, maxX - minX, thickness), color);
            return;
        }

        var midX = (ax + bx) * 0.5f;
        var minXX = Mathf.Min(ax, bx);
        var maxXX = Mathf.Max(ax, bx);
        var minYY = Mathf.Min(ay, by);
        var maxYY = Mathf.Max(ay, by);
        DrawRect(new Rect(minXX, ay - thickness * 0.5f, midX - minXX, thickness), color);
        DrawRect(new Rect(maxXX - (maxXX - midX), by - thickness * 0.5f, maxXX - midX, thickness), color);
        DrawRect(new Rect(midX - thickness * 0.5f, minYY, thickness, maxYY - minYY), color);
    }

    private void HandleKeyboard()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Select);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Actor);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.PushBox);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Wall);
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            state.RotateDirection();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            contextMenuOpen = false;
            state.CancelTransient();
        }

        if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
        {
            DeleteSelectionOrHoveredEntity();
        }
    }

    private void HandlePointer()
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated || IsPointerOverDebugUi(Input.mousePosition))
        {
            state.ClearHoverCell();
            return;
        }

        if (!RuntimeWorldEditorUtility.TryScreenToGridCell(Camera.main, Input.mousePosition, GridPlane, CellSize, out var cell))
        {
            state.ClearHoverCell();
            return;
        }

        state.SetHoverCell(cell);
        var entityManager = world.EntityManager;

        if (Input.GetMouseButtonDown(1))
        {
            contextMenuOpen = true;
            contextMenuRect.position = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            HandlePointerDown(entityManager, cell);
        }

        if (Input.GetMouseButton(0) && state.BoxSelection.IsDragging)
        {
            state.UpdateBoxSelection(cell);
        }

        if (Input.GetMouseButtonUp(0) && state.BoxSelection.IsDragging)
        {
            var added = RuntimeWorldEditorUtility.SelectRectangle(entityManager, state.Selection, state.BoxSelection.StartCell, cell, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            state.BoxSelection.IsDragging = false;
            state.ToolState = RuntimeWorldEditorToolState.SelectionPreview;
            state.LastResult = "box selected: " + added;
        }
    }

    private void HandlePointerDown(EntityManager entityManager, int2 cell)
    {
        if (state.ToolState == RuntimeWorldEditorToolState.StructureGhostPlacement && state.LoadedLayout != null)
        {
            state.LastResult = "placed layout: " + RuntimeWorldEditorUtility.PlaceLayout(entityManager, state.LoadedLayout, cell);
            return;
        }

        if (RuntimeWorldEditorUtility.IsBuildSlot(state.CurrentSlot))
        {
            var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorUtility.KindForSlot(state.CurrentSlot), cell, state.BuildDirection);
            state.SelectedEntity = entity;
            state.Selection.Clear();
            if (RuntimeWorldEditorUtility.TrySnapshot(entityManager, entity, out var snapshot))
            {
                state.Selection.Add(snapshot);
            }
            state.LastResult = "spawned " + FormatEntity(entity);
            return;
        }

        var target = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, cell);

        if (state.CurrentSlot == RuntimeWorldEditorSlot.Delete)
        {
            SubmitDelete(entityManager, target);
            return;
        }

        if (state.CurrentSlot == RuntimeWorldEditorSlot.Drag)
        {
            if (state.IsDraggingEntity && state.DraggingEntity != Entity.Null)
            {
                var selection = new RuntimeWorldEditorSelectionSet();

                if (RuntimeWorldEditorUtility.TrySnapshot(entityManager, state.DraggingEntity, out var snapshot))
                {
                    selection.Add(snapshot);
                }

                var count = RuntimeWorldEditorUtility.MoveSelectionTo(entityManager, selection, cell);
                state.LastResult = count == 0 ? "move skipped: only debug fixtures can move directly" : "moved " + FormatEntity(state.DraggingEntity);
                state.IsDraggingEntity = false;
                state.DraggingEntity = Entity.Null;
                return;
            }

            if (target != Entity.Null)
            {
                state.SelectedEntity = target;
                state.DraggingEntity = target;
                state.DragStartCell = cell;
                state.IsDraggingEntity = true;
                state.LastResult = "dragging " + FormatEntity(target);
                return;
            }
        }

        if (state.CurrentSlot == RuntimeWorldEditorSlot.Select)
        {
            if (target == Entity.Null)
            {
                state.BeginBoxSelection(cell);
                return;
            }

            state.SelectedEntity = target;
            if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            {
                state.Selection.Clear();
            }

            if (RuntimeWorldEditorUtility.TrySnapshot(entityManager, target, out var snapshot))
            {
                state.Selection.Add(snapshot);
            }

            state.ToolState = RuntimeWorldEditorToolState.SelectionPreview;
            state.LastResult = "selected " + FormatEntity(target);
        }
    }

    private void AddSelectedToSelection(EntityManager entityManager)
    {
        if (RuntimeWorldEditorUtility.TrySnapshot(entityManager, state.SelectedEntity, out var snapshot))
        {
            state.Selection.Add(snapshot);
            state.ToolState = RuntimeWorldEditorToolState.SelectionPreview;
            state.LastResult = "selection count: " + state.Selection.Count;
            return;
        }

        state.LastResult = "select entity first";
    }

    private void SubmitMove(EntityManager entityManager, RuntimeWorldEditorDirection direction)
    {
        var request = RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest(entityManager, state.SelectedEntity, direction);
        state.LastResult = request == Entity.Null ? "move skipped: select Actor" : "move behavior: " + direction + " " + FormatEntity(request);
    }

    private void SubmitSetPlayer(EntityManager entityManager)
    {
        Log("Set Player clicked: selected=" + FormatEntity(state.SelectedEntity)
            + " candidate=" + MovePushDebugPlayerControlUtility.DescribeControlledCandidate(entityManager, state.SelectedEntity, 0UL));
        var control = RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource(entityManager, state.SelectedEntity);
        state.LastResult = control == Entity.Null ? "player skipped: select Actor" : "player source: " + FormatEntity(state.SelectedEntity);
        Log("Set Player result: control=" + FormatEntity(control)
            + " selected=" + FormatEntity(state.SelectedEntity)
            + " canMove=" + RuntimeWorldEditorUtility.CanCreateMoveBehaviorStartRequest(entityManager, state.SelectedEntity)
            + " sources=" + MovePushDebugPlayerControlUtility.BuildControlSourceDiagnostics(entityManager, 0UL));
    }


    private void DeleteSelectionOrHoveredEntity()
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            state.LastResult = "delete skipped: world unavailable";
            return;
        }

        var entityManager = world.EntityManager;
        var target = Entity.Null;

        if (state.Selection.Count == 0 && state.HasHoverCell)
        {
            target = RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, state.HoverCell);
        }

        SubmitDelete(entityManager, target);
    }

    private void SubmitDelete(EntityManager entityManager, Entity fallbackTarget)
    {
        var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntityAndRequestCleanup(entityManager, state.Selection, fallbackTarget);
        state.SelectedEntity = Entity.Null;
        state.ToolState = state.Selection.Count > 0 ? RuntimeWorldEditorToolState.SelectionPreview : RuntimeWorldEditorToolState.SingleCellTool;
        state.LastResult = count == 0 ? "delete skipped: no selected or hovered entity" : "delete requests: " + count;
    }

    public bool IsPointerOverDebugUi(Vector3 screenPosition)
    {
        var guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        return windowRect.Contains(guiPosition) || (contextMenuOpen && contextMenuRect.Contains(guiPosition));
    }

    private bool TryGetCellScreenRect(Camera camera, int2 cell, out Rect rect)
    {
        var a = camera.WorldToScreenPoint(RuntimeWorldEditorUtility.GridCellToWorldCorner(cell, GridPlane, CellSize));
        var b = camera.WorldToScreenPoint(RuntimeWorldEditorUtility.GridCellToWorldCorner(cell + new int2(1, 0), GridPlane, CellSize));
        var c = camera.WorldToScreenPoint(RuntimeWorldEditorUtility.GridCellToWorldCorner(cell + new int2(0, 1), GridPlane, CellSize));
        var d = camera.WorldToScreenPoint(RuntimeWorldEditorUtility.GridCellToWorldCorner(cell + new int2(1, 1), GridPlane, CellSize));

        if (a.z < 0f || b.z < 0f || c.z < 0f || d.z < 0f)
        {
            rect = default;
            return false;
        }

        var minX = Mathf.Min(a.x, b.x, c.x, d.x);
        var maxX = Mathf.Max(a.x, b.x, c.x, d.x);
        var minY = Mathf.Min(a.y, b.y, c.y, d.y);
        var maxY = Mathf.Max(a.y, b.y, c.y, d.y);
        rect = Rect.MinMaxRect(minX, Screen.height - maxY, maxX, Screen.height - minY);
        return rect.width > 1f && rect.height > 1f;
    }

    private static void DrawRect(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static void DrawRectBorder(Rect rect, Color color, float thickness)
    {
        DrawRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);
        DrawRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);
        DrawRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);
        DrawRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color);
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + ", " + value.y + ")";
    }

    private static string FormatPlanId(BehaviorConsequencePlanId planId)
    {
        return planId.RequestId.LocalSequence + ":" + planId.LocalSequence;
    }

    private static string YesNo(bool value)
    {
        return value ? "yes" : "no";
    }

    private void Log(string message)
    {
        if (LogInputDiagnostics)
        {
            Debug.Log(MovePushDebugPlayerControlUtility.LogPrefix + " " + message, this);
        }
    }

}
#endif
