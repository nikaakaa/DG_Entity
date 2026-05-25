#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public enum RuntimeWorldEditorSlot : byte
{
    Select = 0,
    Blocker = 1,
    Ball = 2,
    Conveyor = 3,
    PortConnector = 4,
    RotatePivot = 5,
    Drag = 6,
    Delete = 7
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
    Blocker = 0,
    Ball = 1,
    Conveyor = 2,
    PortConnector = 3,
    RotatePivot = 4
}

public enum RuntimeWorldEditorDirection : byte
{
    None = 0,
    Right = 1,
    Down = 2,
    Left = 3,
    Up = 4
}

public enum RuntimeWorldEditorRuntimeEffectKind : byte
{
    None = 0,
    TemporaryAutoMove = 1,
    TemporaryPushable = 2,
    TemporaryPort = 3,
    TemporaryImmobile = 4
}

public struct RuntimeWorldEditorEntityMetadata : IComponentData
{
    public RuntimeWorldEditorEntityKind Kind;
    public RuntimeWorldEditorDirection Direction;
    public RuntimeWorldEditorRuntimeEffectKind RuntimeEffectKind;
    public RuntimeWorldEditorDirection PortDirection;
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
    public byte HasAutoMove;
    public byte HasPort;
    public byte HasImmobile;
    public RuntimeWorldEditorDirection PortDirection;
}

public struct RuntimeWorldEditorGhostCell
{
    public int2 Cell;
    public Color Fill;
    public Color Border;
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
    public string Kind = "";
    public int OffsetX;
    public int OffsetY;
    public string Direction = "";
    public string EffectKind = "";
    public string PortDirection = "";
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
            document.Entries.Add(new RuntimeWorldEditorLayoutEntry
            {
                Kind = snapshot.Kind.ToString(),
                OffsetX = snapshot.Cell.x - anchor.x,
                OffsetY = snapshot.Cell.y - anchor.y,
                Direction = snapshot.Direction.ToString(),
                EffectKind = RuntimeWorldEditorUtility.ResolveRuntimeEffectKind(snapshot).ToString(),
                PortDirection = snapshot.PortDirection.ToString()
            });
        }

        return document;
    }
}

public sealed class RuntimeWorldEditorState
{
    public RuntimeWorldEditorSlot CurrentSlot = RuntimeWorldEditorSlot.Select;
    public RuntimeWorldEditorPaletteKind PaletteKind = RuntimeWorldEditorPaletteKind.None;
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
            PaletteKind = RuntimeWorldEditorPaletteKind.BaseEntity;
            LoadedLayout = null;
            LoadedLayoutPath = "";
            ToolState = RuntimeWorldEditorToolState.SingleCellTool;
            IsDraggingEntity = false;
            return;
        }

        PaletteKind = RuntimeWorldEditorPaletteKind.None;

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
        PaletteKind = RuntimeWorldEditorPaletteKind.SavedStructure;
        ToolState = RuntimeWorldEditorToolState.StructureGhostPlacement;
        LastResult = "loaded layout: " + Path.GetFileName(path);
    }
}

public static class RuntimeWorldEditorUtility
{
    public const uint DebugSourceId = 9201;
    public const ulong StableIdBase = 3000000UL;
    public const string LayoutExtension = ".dgentitylayout.json";

    public static bool IsBuildSlot(RuntimeWorldEditorSlot slot)
    {
        return slot == RuntimeWorldEditorSlot.Blocker
            || slot == RuntimeWorldEditorSlot.Ball
            || slot == RuntimeWorldEditorSlot.Conveyor
            || slot == RuntimeWorldEditorSlot.PortConnector
            || slot == RuntimeWorldEditorSlot.RotatePivot;
    }

    public static RuntimeWorldEditorEntityKind KindForSlot(RuntimeWorldEditorSlot slot)
    {
        return slot switch
        {
            RuntimeWorldEditorSlot.Ball => RuntimeWorldEditorEntityKind.Ball,
            RuntimeWorldEditorSlot.Conveyor => RuntimeWorldEditorEntityKind.Conveyor,
            RuntimeWorldEditorSlot.PortConnector => RuntimeWorldEditorEntityKind.PortConnector,
            RuntimeWorldEditorSlot.RotatePivot => RuntimeWorldEditorEntityKind.RotatePivot,
            _ => RuntimeWorldEditorEntityKind.Blocker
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
            : new int2(Mathf.FloorToInt(world.x / cellSize), Mathf.FloorToInt(world.z / cellSize));
    }

    public static Vector3 GridCellToWorldCorner(int2 cell, RuntimeWorldEditorGridPlane gridPlane, float cellSize)
    {
        return gridPlane == RuntimeWorldEditorGridPlane.XY
            ? new Vector3(cell.x * cellSize, cell.y * cellSize, 0f)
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

        if (entityManager.HasComponent<StableEntityId>(entity))
        {
            snapshot.StableId = entityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        if (entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(entity))
        {
            var metadata = entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity);
            snapshot.Kind = metadata.Kind;
            snapshot.Direction = metadata.Direction;
            snapshot.HasAutoMove = metadata.RuntimeEffectKind == RuntimeWorldEditorRuntimeEffectKind.TemporaryAutoMove ? (byte)1 : (byte)0;
            snapshot.HasPort = metadata.RuntimeEffectKind == RuntimeWorldEditorRuntimeEffectKind.TemporaryPort ? (byte)1 : (byte)0;
            snapshot.HasImmobile = metadata.RuntimeEffectKind == RuntimeWorldEditorRuntimeEffectKind.TemporaryImmobile ? (byte)1 : (byte)0;
            snapshot.PortDirection = metadata.PortDirection;
        }

        return true;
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
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = NextStableId(entityManager) });
        entityManager.AddComponentData(entity, new RuntimeDebugFixtureTag { SourceId = DebugSourceId });
        entityManager.AddComponentData(entity, new RuntimeWorldEditorEntityMetadata
        {
            Kind = kind,
            Direction = direction,
            RuntimeEffectKind = RuntimeWorldEditorRuntimeEffectKind.None,
            PortDirection = RuntimeWorldEditorDirection.None
        });

        if (kind != RuntimeWorldEditorEntityKind.Ball)
        {
            entityManager.AddComponentData(entity, new GridBlockerTag());
        }

        if (kind == RuntimeWorldEditorEntityKind.Ball || kind == RuntimeWorldEditorEntityKind.RotatePivot)
        {
            entityManager.AddComponentData(entity, new PushableTag());
        }

        if (kind == RuntimeWorldEditorEntityKind.Conveyor)
        {
            SetRuntimeEffect(entityManager, entity, RuntimeWorldEditorRuntimeEffectKind.TemporaryAutoMove, direction);
        }

        if (kind == RuntimeWorldEditorEntityKind.PortConnector)
        {
            SetRuntimeEffect(entityManager, entity, RuntimeWorldEditorRuntimeEffectKind.TemporaryPort, direction);
        }

        AddOrUpdateNodeView(entityManager, entity);
        return entity;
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
            var effect = ResolveRuntimeEffectKind(source);

            if (effect != RuntimeWorldEditorRuntimeEffectKind.None)
            {
                SetRuntimeEffect(entityManager, entity, effect, source.PortDirection);
            }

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
        var targets = selection.Entities.ToArray();

        if (targets.Length == 0 && fallbackTarget != Entity.Null)
        {
            targets = new[] { fallbackTarget };
        }

        for (var i = 0; i < targets.Length; i++)
        {
            RuntimeDebugImGuiConsole.CreateDestroyEntityRequest(entityManager, targets[i]);
        }

        selection.Clear();
        return targets.Length;
    }

    public static bool SaveLayout(RuntimeWorldEditorSelectionSet selection, string directory, string name, out string path, out string reason)
    {
        path = "";
        reason = "";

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
        File.WriteAllText(path, JsonUtility.ToJson(selection.ToLayoutDocument(normalized), true));
        return true;
    }

    public static bool TryLoadLayout(string path, out RuntimeWorldEditorLayoutDocument document, out string reason)
    {
        document = null;
        reason = "";

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            reason = "file missing";
            return false;
        }

        try
        {
            document = JsonUtility.FromJson<RuntimeWorldEditorLayoutDocument>(File.ReadAllText(path));
        }
        catch (Exception ex)
        {
            reason = ex.Message;
            return false;
        }

        if (document == null || document.Entries == null)
        {
            reason = "invalid document";
            return false;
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
            var kind = ParseEnum(entry.Kind, RuntimeWorldEditorEntityKind.Blocker);
            var direction = ParseEnum(entry.Direction, RuntimeWorldEditorDirection.Right);
            var entity = CreateEntity(entityManager, kind, anchor + new int2(entry.OffsetX, entry.OffsetY), direction);
            var effect = ParseEnum(entry.EffectKind, RuntimeWorldEditorRuntimeEffectKind.None);

            if (effect != RuntimeWorldEditorRuntimeEffectKind.None)
            {
                SetRuntimeEffect(entityManager, entity, effect, ParseEnum(entry.PortDirection, RuntimeWorldEditorDirection.None));
            }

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

    public static RuntimeWorldEditorRuntimeEffectKind ResolveRuntimeEffectKind(RuntimeWorldEditorEntitySnapshot snapshot)
    {
        if (snapshot.HasAutoMove != 0)
        {
            return RuntimeWorldEditorRuntimeEffectKind.TemporaryAutoMove;
        }

        if (snapshot.HasPort != 0)
        {
            return RuntimeWorldEditorRuntimeEffectKind.TemporaryPort;
        }

        if (snapshot.HasImmobile != 0)
        {
            return RuntimeWorldEditorRuntimeEffectKind.TemporaryImmobile;
        }

        if (snapshot.HasPushable != 0 && snapshot.Kind == RuntimeWorldEditorEntityKind.Ball)
        {
            return RuntimeWorldEditorRuntimeEffectKind.TemporaryPushable;
        }

        return RuntimeWorldEditorRuntimeEffectKind.None;
    }

    public static Color ColorForSlot(RuntimeWorldEditorSlot slot, float alpha)
    {
        return slot switch
        {
            RuntimeWorldEditorSlot.Ball => new Color(1f, 0.88f, 0.18f, alpha),
            RuntimeWorldEditorSlot.Conveyor => new Color(0.35f, 1f, 0.45f, alpha),
            RuntimeWorldEditorSlot.PortConnector => new Color(0.5f, 0.65f, 1f, alpha),
            RuntimeWorldEditorSlot.RotatePivot => new Color(1f, 0.55f, 0.95f, alpha),
            RuntimeWorldEditorSlot.Delete => new Color(1f, 0.2f, 0.2f, alpha),
            RuntimeWorldEditorSlot.Select => new Color(0.95f, 1f, 0.45f, alpha),
            RuntimeWorldEditorSlot.Drag => new Color(0.6f, 0.8f, 1f, alpha),
            _ => new Color(1f, 0.35f, 0.2f, alpha)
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
            return RuntimeWorldEditorEntityKind.Ball;
        }

        return RuntimeWorldEditorEntityKind.Blocker;
    }

    private static bool CanWriteDebugPosition(EntityManager entityManager, Entity entity)
    {
        return entityManager.Exists(entity)
            && entityManager.HasComponent<RuntimeDebugFixtureTag>(entity)
            && entityManager.HasComponent<GridPosition>(entity);
    }

    private static void SetRuntimeEffect(EntityManager entityManager, Entity entity, RuntimeWorldEditorRuntimeEffectKind effectKind, RuntimeWorldEditorDirection direction)
    {
        var metadata = entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(entity)
            ? entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity)
            : new RuntimeWorldEditorEntityMetadata { Kind = ResolveKind(entityManager, entity) };
        metadata.RuntimeEffectKind = effectKind;
        metadata.PortDirection = effectKind == RuntimeWorldEditorRuntimeEffectKind.TemporaryPort ? direction : RuntimeWorldEditorDirection.None;

        if (entityManager.HasComponent<RuntimeWorldEditorEntityMetadata>(entity))
        {
            entityManager.SetComponentData(entity, metadata);
        }
        else
        {
            entityManager.AddComponentData(entity, metadata);
        }

        if (effectKind == RuntimeWorldEditorRuntimeEffectKind.TemporaryPushable && !entityManager.HasComponent<PushableTag>(entity))
        {
            entityManager.AddComponentData(entity, new PushableTag());
        }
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

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));
        return query.IsEmptyIgnoreFilter ? 0 : entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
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

    public bool Visible = true;
    public KeyCode ToggleKey = KeyCode.F4;
    public RuntimeWorldEditorGridPlane GridPlane = RuntimeWorldEditorGridPlane.XZ;
    public float CellSize = 1f;

    public RuntimeWorldEditorState State => state;

    private void Update()
    {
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
        GUILayout.Label("Mode: Layout  Tool: " + state.CurrentSlot + "  Palette: " + state.PaletteKind);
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
        DrawSlotButton(RuntimeWorldEditorSlot.Blocker, "1 Blocker");
        DrawSlotButton(RuntimeWorldEditorSlot.Ball, "2 Ball");
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        DrawSlotButton(RuntimeWorldEditorSlot.Conveyor, "3 Conveyor");
        DrawSlotButton(RuntimeWorldEditorSlot.PortConnector, "4 Port");
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        DrawSlotButton(RuntimeWorldEditorSlot.RotatePivot, "5 Pivot");

        if (GUILayout.Button("R Rotate: " + state.BuildDirection, GUILayout.Height(28f)))
        {
            state.RotateDirection();
        }

        GUILayout.EndHorizontal();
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

        var snapshots = state.Selection.Snapshots();

        for (var i = 0; i < snapshots.Count; i++)
        {
            GUILayout.Label(FormatEntity(snapshots[i].Entity) + " " + snapshots[i].Kind + " cell=" + FormatInt2(snapshots[i].Cell));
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
            if (RuntimeWorldEditorUtility.SaveLayout(state.Selection, RuntimeWorldEditorUtility.LayoutDirectory(), saveName, out var path, out var reason))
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

        if (GUILayout.Button("Delete selection/entity"))
        {
            var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntity(entityManager, state.Selection, state.SelectedEntity);
            state.LastResult = "delete requests: " + count;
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
    }

    private void HandleKeyboard()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Select);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Blocker);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Ball);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.Conveyor);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.PortConnector);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            state.SelectSlot(RuntimeWorldEditorSlot.RotatePivot);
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
            state.LastResult = "delete requests: " + RuntimeWorldEditorUtility.DeleteSelectionOrEntity(entityManager, state.Selection, target);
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

    private static string YesNo(bool value)
    {
        return value ? "yes" : "no";
    }
}
#endif
