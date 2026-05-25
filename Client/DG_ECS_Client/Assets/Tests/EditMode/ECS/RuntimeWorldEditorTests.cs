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
    public void State_SelectSlotMatchesLegacyPaletteModes()
    {
        var state = new RuntimeWorldEditorState();

        state.SelectSlot(RuntimeWorldEditorSlot.Blocker);

        Assert.That(state.CurrentSlot, Is.EqualTo(RuntimeWorldEditorSlot.Blocker));
        Assert.That(state.PaletteKind, Is.EqualTo(RuntimeWorldEditorPaletteKind.BaseEntity));
        Assert.That(state.ToolState, Is.EqualTo(RuntimeWorldEditorToolState.SingleCellTool));

        state.SelectSlot(RuntimeWorldEditorSlot.Drag);

        Assert.That(state.PaletteKind, Is.EqualTo(RuntimeWorldEditorPaletteKind.None));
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
            var cell = RuntimeWorldEditorUtility.WorldToGridCell(new Vector3(3.9f, 0f, 5.1f), editor.GridPlane, 2f);
            var corner = RuntimeWorldEditorUtility.GridCellToWorldCorner(new int2(1, 2), editor.GridPlane, 2f);

            Assert.That(editor.GridPlane, Is.EqualTo(RuntimeWorldEditorGridPlane.XZ));
            Assert.That(cell, Is.EqualTo(new int2(1, 2)));
            Assert.That(corner, Is.EqualTo(new Vector3(2f, 0f, 4f)));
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
    public void CreateEntity_BlockerCreatesVisibleDebugBlocker()
    {
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(2, 3), RuntimeWorldEditorDirection.Right);

        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(new int2(2, 3)));
        Assert.That(entityManager.HasComponent<GridPresenceTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<GridBlockerTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<RuntimeDebugFixtureTag>(entity), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorPresentationNodeView>(entity), Is.True);
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(entity).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.Blocker));
    }

    [Test]
    public void CreateEntity_PaletteKindsMapToMetadataAndTags()
    {
        var ball = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Ball, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var conveyor = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Conveyor, new int2(1, 0), RuntimeWorldEditorDirection.Down);
        var port = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PortConnector, new int2(2, 0), RuntimeWorldEditorDirection.Left);

        Assert.That(entityManager.HasComponent<PushableTag>(ball), Is.True);
        Assert.That(entityManager.HasComponent<GridBlockerTag>(ball), Is.False);
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(conveyor).RuntimeEffectKind, Is.EqualTo(RuntimeWorldEditorRuntimeEffectKind.TemporaryAutoMove));
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(port).RuntimeEffectKind, Is.EqualTo(RuntimeWorldEditorRuntimeEffectKind.TemporaryPort));
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(port).PortDirection, Is.EqualTo(RuntimeWorldEditorDirection.Left));
    }

    [Test]
    public void SelectRectangle_SelectsInclusiveGridRange()
    {
        var a = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var b = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Ball, new int2(1, 1), RuntimeWorldEditorDirection.Right);
        RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Conveyor, new int2(3, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();

        var count = RuntimeWorldEditorUtility.SelectRectangle(entityManager, selection, new int2(1, 1), new int2(0, 0), false);

        Assert.That(count, Is.EqualTo(2));
        Assert.That(selection.Entities, Does.Contain(a));
        Assert.That(selection.Entities, Does.Contain(b));
    }

    [Test]
    public void CopySelectionTo_RecreatesKindsAtTargetAnchor()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(4, 5), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.PortConnector, new int2(5, 5), RuntimeWorldEditorDirection.Up);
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
        Assert.That(entityManager.GetComponentData<RuntimeWorldEditorEntityMetadata>(copiedSecond).Kind, Is.EqualTo(RuntimeWorldEditorEntityKind.PortConnector));
    }

    [Test]
    public void MoveSelectionTo_MovesDebugFixturesAndUpdatesSelectionSnapshots()
    {
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(4, 5), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Ball, new int2(5, 5), RuntimeWorldEditorDirection.Right);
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
        var first = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(2, 2), RuntimeWorldEditorDirection.Right);
        var second = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Conveyor, new int2(3, 2), RuntimeWorldEditorDirection.Down);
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

        var saved = RuntimeWorldEditorUtility.SaveLayout(selection, directory, "sample layout", out var path, out var reason);
        var loaded = RuntimeWorldEditorUtility.TryLoadLayout(path, out var document, out var loadReason);
        var placed = RuntimeWorldEditorUtility.PlaceLayout(entityManager, document, new int2(8, 9));

        Assert.That(saved, Is.True, reason);
        Assert.That(loaded, Is.True, loadReason);
        Assert.That(placed, Is.EqualTo(2));
        Assert.That(RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(8, 9)), Is.Not.EqualTo(Entity.Null));
        Assert.That(RuntimeWorldEditorUtility.FindGridEntityAt(entityManager, new int2(9, 9)), Is.Not.EqualTo(Entity.Null));
    }

    [Test]
    public void BuildGhostCells_ShowsBuildSelectionAndLoadedLayout()
    {
        var state = new RuntimeWorldEditorState();
        state.SetHoverCell(new int2(4, 2));
        state.SelectSlot(RuntimeWorldEditorSlot.Conveyor);

        var buildGhosts = RuntimeWorldEditorUtility.BuildGhostCells(state);

        state.LoadLayout(new RuntimeWorldEditorLayoutDocument
        {
            Name = "sample",
            Entries = new System.Collections.Generic.List<RuntimeWorldEditorLayoutEntry>
            {
                new RuntimeWorldEditorLayoutEntry { Kind = "Blocker", OffsetX = 0, OffsetY = 0 },
                new RuntimeWorldEditorLayoutEntry { Kind = "Ball", OffsetX = 1, OffsetY = 0 }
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
        var entity = RuntimeWorldEditorUtility.CreateEntity(entityManager, RuntimeWorldEditorEntityKind.Blocker, new int2(0, 0), RuntimeWorldEditorDirection.Right);
        var selection = new RuntimeWorldEditorSelectionSet();
        RuntimeWorldEditorUtility.TrySnapshot(entityManager, entity, out var snapshot);
        selection.Add(snapshot);

        var count = RuntimeWorldEditorUtility.DeleteSelectionOrEntity(entityManager, selection, Entity.Null);
        destroySystem.Update();

        Assert.That(count, Is.EqualTo(1));
        Assert.That(entityManager.Exists(entity), Is.True);
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(1));
        Assert.That(selection.Count, Is.EqualTo(0));
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }
}
#endif
