using NUnit.Framework;
using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

public sealed class GridSpatialIndexTests
{
    private World world;
    private EntityManager entityManager;
    private GridSpatialIndexBuildSystem gridSpatialIndexSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GridSpatialIndexTests");
        entityManager = world.EntityManager;
        gridSpatialIndexSystem = world.CreateSystemManaged<GridSpatialIndexBuildSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell()
    {
        var first = CreateGridEntity(new int2(2, 3), stableId: 1);
        var second = CreateGridEntity(new int2(7, 3), stableId: 2);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(2, 3), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(1));
        Assert.That(records[0].Entity, Is.EqualTo(first));
        Assert.That(Contains(records, second), Is.False);
    }

    [Test]
    public void GridSpatialIndex_ActiveGameplayWithoutInputChangeDoesNotIncrementVersion()
    {
        CreateGridEntity(new int2(2, 3), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        UpdateIndex();

        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.EqualTo(before));
    }

    [Test]
    public void GridSpatialIndex_CommitWithoutInputChangeDoesNotIncrementVersion()
    {
        CreateGridEntity(new int2(2, 3), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        UpdateIndex(TickPipelineFlags.Commit);

        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.EqualTo(before));
    }

    [Test]
    public void GridSpatialIndex_CleanupWithoutInputChangeDoesNotIncrementVersion()
    {
        CreateGridEntity(new int2(2, 3), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        UpdateIndex(TickPipelineFlags.Cleanup);

        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.EqualTo(before));
    }

    [Test]
    public void GridSpatialIndexBuilder_BuildsCellChunkAndSummaryFromInputs()
    {
        var inputs = new NativeArray<GridSpatialIndexBuildInput>(2, Allocator.Temp);
        using var cellOccupants = new NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>(2, Allocator.Temp);
        using var chunkOccupants = new NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>(2, Allocator.Temp);
        using var cellSummaries = new NativeParallelHashMap<GridCellKey, GridCellSummary>(2, Allocator.Temp);

        var first = new Entity { Index = 1, Version = 1 };
        var second = new Entity { Index = 2, Version = 1 };
        inputs[0] = new GridSpatialIndexBuildInput
        {
            Entity = first,
            Cell = new int2(1, 1),
            Layer = 2,
            StableEntityId = 20
        };
        inputs[1] = new GridSpatialIndexBuildInput
        {
            Entity = second,
            Cell = new int2(40, 1),
            Layer = 1,
            StableEntityId = 10,
            IsBlocker = 1
        };

        var result = GridSpatialIndexBuilder.Build(inputs, 32, cellOccupants, chunkOccupants, cellSummaries);

        Assert.That(result.OccupantCount, Is.EqualTo(2));
        Assert.That(result.CellCount, Is.EqualTo(2));
        Assert.That(cellOccupants.TryGetFirstValue(GridSpatialIndexKeys.ToCellKey(new int2(1, 1)), out var cellRecord, out _), Is.True);
        Assert.That(cellRecord.Entity, Is.EqualTo(first));
        Assert.That(cellRecord.LocalCell, Is.EqualTo(new int2(1, 1)));
        Assert.That(chunkOccupants.TryGetFirstValue(new GridChunkKey { Value = new int2(1, 0) }, out var chunkRecord, out _), Is.True);
        Assert.That(chunkRecord.Entity, Is.EqualTo(second));
        Assert.That(cellSummaries.TryGetValue(GridSpatialIndexKeys.ToCellKey(new int2(40, 1)), out var summary), Is.True);
        Assert.That(summary.OccupantCount, Is.EqualTo(1));
        Assert.That(summary.BlockerCount, Is.EqualTo(1));
        inputs.Dispose();
    }

    [Test]
    public void GridSpatialIndexBuildJob_MatchesBuilderOutput()
    {
        var inputs = new NativeArray<GridSpatialIndexBuildInput>(2, Allocator.TempJob);
        using var builderCellOccupants = new NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>(2, Allocator.TempJob);
        using var builderChunkOccupants = new NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>(2, Allocator.TempJob);
        using var builderCellSummaries = new NativeParallelHashMap<GridCellKey, GridCellSummary>(2, Allocator.TempJob);
        using var jobCellOccupants = new NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>(2, Allocator.TempJob);
        using var jobChunkOccupants = new NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>(2, Allocator.TempJob);
        using var jobCellSummaries = new NativeParallelHashMap<GridCellKey, GridCellSummary>(2, Allocator.TempJob);
        using var jobResult = new NativeArray<GridSpatialIndexBuildResult>(1, Allocator.TempJob);

        inputs[0] = new GridSpatialIndexBuildInput
        {
            Entity = new Entity { Index = 10, Version = 1 },
            Cell = new int2(-1, -33),
            Layer = 1,
            StableEntityId = 30,
            IsBlocker = 1
        };
        inputs[1] = new GridSpatialIndexBuildInput
        {
            Entity = new Entity { Index = 11, Version = 1 },
            Cell = new int2(33, 2),
            Layer = 0,
            StableEntityId = 20
        };

        var builderResult = GridSpatialIndexBuilder.Build(
            inputs,
            32,
            builderCellOccupants,
            builderChunkOccupants,
            builderCellSummaries);
        new GridSpatialIndexBuildJob
        {
            Inputs = inputs,
            ChunkSize = 32,
            CellOccupants = jobCellOccupants,
            ChunkOccupants = jobChunkOccupants,
            CellSummaries = jobCellSummaries,
            Result = jobResult
        }.Schedule().Complete();

        Assert.That(jobResult[0].OccupantCount, Is.EqualTo(builderResult.OccupantCount));
        Assert.That(jobResult[0].CellCount, Is.EqualTo(builderResult.CellCount));
        Assert.That(jobCellSummaries.TryGetValue(GridSpatialIndexKeys.ToCellKey(new int2(-1, -33)), out var jobSummary), Is.True);
        Assert.That(builderCellSummaries.TryGetValue(GridSpatialIndexKeys.ToCellKey(new int2(-1, -33)), out var builderSummary), Is.True);
        Assert.That(jobSummary.BlockerCount, Is.EqualTo(builderSummary.BlockerCount));
        Assert.That(jobChunkOccupants.TryGetFirstValue(new GridChunkKey { Value = new int2(-1, -2) }, out var jobChunkRecord, out _), Is.True);
        Assert.That(builderChunkOccupants.TryGetFirstValue(new GridChunkKey { Value = new int2(-1, -2) }, out var builderChunkRecord, out _), Is.True);
        Assert.That(jobChunkRecord.Entity, Is.EqualTo(builderChunkRecord.Entity));
        Assert.That(jobChunkRecord.LocalCell, Is.EqualTo(builderChunkRecord.LocalCell));
        inputs.Dispose();
    }

    [Test]
    public void GridSpatialIndexBuildJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<GridSpatialIndexBuildJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void GridSpatialIndexBuilder_BlockerSummaryDoesNotRequireEnumeratingOccupants()
    {
        var inputs = new NativeArray<GridSpatialIndexBuildInput>(1, Allocator.Temp);
        using var cellOccupants = new NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>(1, Allocator.Temp);
        using var chunkOccupants = new NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>(1, Allocator.Temp);
        using var cellSummaries = new NativeParallelHashMap<GridCellKey, GridCellSummary>(1, Allocator.Temp);

        inputs[0] = new GridSpatialIndexBuildInput
        {
            Entity = new Entity { Index = 1, Version = 1 },
            Cell = new int2(3, 3),
            StableEntityId = 1,
            IsBlocker = 1
        };

        GridSpatialIndexBuilder.Build(inputs, 32, cellOccupants, chunkOccupants, cellSummaries);

        Assert.That(cellSummaries.TryGetValue(GridSpatialIndexKeys.ToCellKey(new int2(3, 3)), out var summary), Is.True);
        Assert.That(summary.BlockerCount, Is.EqualTo(1));
        Assert.That(summary.OccupantCount, Is.EqualTo(1));
        inputs.Dispose();
    }

    [Test]
    public void GridSpatialIndex_DoesNotIncludeNonPresenceEntity()
    {
        var entity = CreateGridEntity(new int2(1, 1), stableId: 1, presence: false);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(0));
        Assert.That(Contains(records, entity), Is.False);
    }

    [Test]
    public void GridSpatialIndex_DoesNotIncludePendingDestroyEntity()
    {
        var entity = CreateGridEntity(new int2(1, 1), stableId: 1);
        AddPendingDestroy(entity);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_BlockerRequiresPresenceEntity()
    {
        CreateGridEntity(new int2(1, 1), stableId: 1, presence: false, blocker: true);

        UpdateIndex();

        using var blockers = gridSpatialIndexSystem.GetBlockersAt(new int2(1, 1), Allocator.Temp);
        Assert.That(blockers.Length, Is.EqualTo(0));
        Assert.That(gridSpatialIndexSystem.HasAnyBlocker(new int2(1, 1)), Is.False);
    }

    [Test]
    public void GridSpatialIndex_AllowsMultipleEntitiesInSameCell()
    {
        var first = CreateGridEntity(new int2(3, 4), stableId: 1);
        var second = CreateGridEntity(new int2(3, 4), stableId: 2);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(3, 4), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(2));
        Assert.That(Contains(records, first), Is.True);
        Assert.That(Contains(records, second), Is.True);
    }

    [Test]
    public void GridSpatialIndex_SortsByLayerThenStableEntityId()
    {
        var highLayer = CreateGridEntity(new int2(5, 5), stableId: 10, layer: 2);
        var second = CreateGridEntity(new int2(5, 5), stableId: 20, layer: 1);
        var first = CreateGridEntity(new int2(5, 5), stableId: 5, layer: 1);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(5, 5), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(3));
        Assert.That(records[0].Entity, Is.EqualTo(first));
        Assert.That(records[1].Entity, Is.EqualTo(second));
        Assert.That(records[2].Entity, Is.EqualTo(highLayer));
    }

    [Test]
    public void GridSpatialIndex_MissingStableEntityIdIsExcluded()
    {
        CreateGridEntity(new int2(1, 2), stableId: 0, stable: false);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 2), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_MissingGridLayerUsesZero()
    {
        var noLayer = CreateGridEntity(new int2(4, 4), stableId: 20, layer: 0, addLayer: false);
        var layerOne = CreateGridEntity(new int2(4, 4), stableId: 10, layer: 1);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(4, 4), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(2));
        Assert.That(records[0].Entity, Is.EqualTo(noLayer));
        Assert.That(records[0].Layer, Is.EqualTo(0));
        Assert.That(records[1].Entity, Is.EqualTo(layerOne));
    }

    [Test]
    public void GridSpatialIndex_NegativeCellUsesFloorDivChunk()
    {
        var positive = GridSpatialIndexKeys.ToChunkAddress(new int2(33, 2));
        var negative = GridSpatialIndexKeys.ToChunkAddress(new int2(-1, -33));

        Assert.That(positive.Chunk.Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(positive.LocalCell, Is.EqualTo(new int2(1, 2)));
        Assert.That(negative.Chunk.Value, Is.EqualTo(new int2(-1, -2)));
        Assert.That(negative.LocalCell, Is.EqualTo(new int2(31, 31)));
    }

    [Test]
    public void GridSpatialIndex_GetEntitiesInChunkReturnsChunkOccupants()
    {
        var inside = CreateGridEntity(new int2(1, 1), stableId: 1);
        var outside = CreateGridEntity(new int2(40, 1), stableId: 2);

        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesInChunk(new int2(0, 0), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(1));
        Assert.That(records[0].Entity, Is.EqualTo(inside));
        Assert.That(Contains(records, outside), Is.False);
    }

    [Test]
    public void GridSpatialIndex_HasAnyBlockerUsesCellSummary()
    {
        CreateGridEntity(new int2(6, 6), stableId: 1);

        UpdateIndex();

        Assert.That(gridSpatialIndexSystem.HasAnyBlocker(new int2(6, 6)), Is.False);
        Assert.That(gridSpatialIndexSystem.TryGetCellSummary(new int2(6, 6), out var summary), Is.True);
        Assert.That(summary.BlockerCount, Is.EqualTo(0));

        CreateGridEntity(new int2(6, 6), stableId: 2, blocker: true);
        UpdateIndex();

        Assert.That(gridSpatialIndexSystem.TryGetCellSummary(new int2(6, 6), out summary), Is.True);
        Assert.That(summary.BlockerCount, Is.EqualTo(1));
        Assert.That(gridSpatialIndexSystem.HasAnyBlocker(new int2(6, 6)), Is.True);
    }

    [Test]
    public void GridSpatialIndex_PositionChangeIncrementsVersionAndMovesRecord()
    {
        var entity = CreateGridEntity(new int2(1, 1), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        entityManager.SetComponentData(entity, new GridPosition { Value = new int2(2, 2) });
        UpdateIndex();

        using var oldCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp);
        using var newCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(2, 2), Allocator.Temp);
        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(before));
        Assert.That(Contains(oldCell, entity), Is.False);
        Assert.That(Contains(newCell, entity), Is.True);
    }

    [Test]
    public void GridSpatialIndex_PresenceChangeIncrementsVersion()
    {
        var entity = CreateGridEntity(new int2(3, 3), stableId: 1, presence: false);
        UpdateIndex();
        var beforeAdd = GetSingleton<GridSpatialIndexState>().Version;

        entityManager.AddComponentData(entity, new GridPresenceTag());
        UpdateIndex();
        var afterAdd = GetSingleton<GridSpatialIndexState>().Version;

        entityManager.RemoveComponent<GridPresenceTag>(entity);
        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(3, 3), Allocator.Temp);
        Assert.That(afterAdd, Is.GreaterThan(beforeAdd));
        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(afterAdd));
        Assert.That(records.Length, Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_BlockerChangeIncrementsVersionAndUpdatesSummary()
    {
        var entity = CreateGridEntity(new int2(4, 4), stableId: 1);
        UpdateIndex();
        var beforeAdd = GetSingleton<GridSpatialIndexState>().Version;

        entityManager.AddComponentData(entity, new GridBlockerTag());
        UpdateIndex();
        var afterAdd = GetSingleton<GridSpatialIndexState>().Version;

        Assert.That(afterAdd, Is.GreaterThan(beforeAdd));
        Assert.That(gridSpatialIndexSystem.HasAnyBlocker(new int2(4, 4)), Is.True);

        entityManager.RemoveComponent<GridBlockerTag>(entity);
        UpdateIndex();

        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(afterAdd));
        Assert.That(gridSpatialIndexSystem.HasAnyBlocker(new int2(4, 4)), Is.False);
    }

    [Test]
    public void GridSpatialIndex_LayerAndStableIdChangeIncrementVersionAndUpdateOrdering()
    {
        var first = CreateGridEntity(new int2(5, 5), stableId: 20, layer: 1);
        var second = CreateGridEntity(new int2(5, 5), stableId: 10, layer: 1);
        UpdateIndex();
        var beforeLayer = GetSingleton<GridSpatialIndexState>().Version;

        entityManager.SetComponentData(first, new GridLayer { Value = 0 });
        UpdateIndex();
        var afterLayer = GetSingleton<GridSpatialIndexState>().Version;

        using (var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(5, 5), Allocator.Temp))
        {
            Assert.That(afterLayer, Is.GreaterThan(beforeLayer));
            Assert.That(records[0].Entity, Is.EqualTo(first));
            Assert.That(records[1].Entity, Is.EqualTo(second));
        }

        entityManager.SetComponentData(first, new GridLayer { Value = 1 });
        entityManager.SetComponentData(first, new StableEntityId { Value = 5 });
        UpdateIndex();

        using var reordered = gridSpatialIndexSystem.GetEntitiesAt(new int2(5, 5), Allocator.Temp);
        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(afterLayer));
        Assert.That(reordered[0].Entity, Is.EqualTo(first));
        Assert.That(reordered[1].Entity, Is.EqualTo(second));
    }

    [Test]
    public void GridSpatialIndex_CleanupPendingDestroyIncrementsVersionAndExcludesEntity()
    {
        var entity = CreateGridEntity(new int2(6, 6), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        AddPendingDestroy(entity);
        UpdateIndex(TickPipelineFlags.Cleanup);

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(6, 6), Allocator.Temp);
        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(before));
        Assert.That(records.Length, Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_ExplicitDirtyRebuildsAndClearsDirty()
    {
        CreateGridEntity(new int2(7, 7), stableId: 1);
        UpdateIndex();
        var before = GetSingleton<GridSpatialIndexState>().Version;

        MarkSpatialIndexDirty();
        UpdateIndex();

        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.GreaterThan(before));
        Assert.That(Count<GridSpatialIndexDirtyTag>(), Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_CellSummaryCountsOccupantsAndBlockers()
    {
        CreateGridEntity(new int2(9, 9), stableId: 1);
        CreateGridEntity(new int2(9, 9), stableId: 2, blocker: true);

        UpdateIndex();

        Assert.That(gridSpatialIndexSystem.TryGetCellSummary(new int2(9, 9), out var summary), Is.True);
        Assert.That(summary.OccupantCount, Is.EqualTo(2));
        Assert.That(summary.BlockerCount, Is.EqualTo(1));
    }

    [Test]
    public void GridSpatialIndex_RebuildProducesTickSnapshot()
    {
        var entity = CreateGridEntity(new int2(1, 1), stableId: 1);

        UpdateIndex();
        entityManager.SetComponentData(entity, new GridPosition { Value = new int2(2, 2) });

        using (var oldCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp))
        using (var newCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(2, 2), Allocator.Temp))
        {
            Assert.That(Contains(oldCell, entity), Is.True);
            Assert.That(Contains(newCell, entity), Is.False);
        }

        UpdateIndex();

        using var rebuiltOldCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp);
        using var rebuiltNewCell = gridSpatialIndexSystem.GetEntitiesAt(new int2(2, 2), Allocator.Temp);
        Assert.That(Contains(rebuiltOldCell, entity), Is.False);
        Assert.That(Contains(rebuiltNewCell, entity), Is.True);
    }

    [Test]
    public void GridSpatialIndex_SmallThenLargeRebuildKeepsAllRecords()
    {
        CreateGridEntity(new int2(1, 1), stableId: 1);
        UpdateIndex();

        for (int i = 0; i < 8; i++)
        {
            CreateGridEntity(new int2(i + 10, 1), stableId: (ulong)(i + 10));
        }

        UpdateIndex();

        for (int i = 0; i < 8; i++)
        {
            using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(i + 10, 1), Allocator.Temp);
            Assert.That(records.Length, Is.EqualTo(1));
        }

        var state = GetSingleton<GridSpatialIndexState>();
        Assert.That(state.OccupantCount, Is.EqualTo(9));
        Assert.That(state.CellCount, Is.EqualTo(9));
    }

    [Test]
    public void GridSpatialIndex_EmptyRebuildClearsPreviousRecords()
    {
        var entity = CreateGridEntity(new int2(8, 8), stableId: 1);

        UpdateIndex();
        entityManager.RemoveComponent<GridPresenceTag>(entity);
        UpdateIndex();

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(8, 8), Allocator.Temp);
        var state = GetSingleton<GridSpatialIndexState>();
        Assert.That(records.Length, Is.EqualTo(0));
        Assert.That(state.OccupantCount, Is.EqualTo(0));
        Assert.That(state.CellCount, Is.EqualTo(0));
    }

    [Test]
    public void GridSpatialIndex_DoesNotWriteGridPosition()
    {
        var entity = CreateGridEntity(new int2(-4, 8), stableId: 1);
        var before = entityManager.GetComponentData<GridPosition>(entity).Value;

        UpdateIndex();

        var after = entityManager.GetComponentData<GridPosition>(entity).Value;
        Assert.That(after, Is.EqualTo(before));
    }

    [Test]
    public void GridSpatialIndex_WaitsWithoutAuthorizedTickPipelineEvent()
    {
        var entity = CreateGridEntity(new int2(1, 1), stableId: 1);

        UpdateIndex(TickPipelineFlags.PassiveSimulation);

        using var records = gridSpatialIndexSystem.GetEntitiesAt(new int2(1, 1), Allocator.Temp);
        Assert.That(records.Length, Is.EqualTo(0));
        Assert.That(Count<GridSpatialIndexState>(), Is.EqualTo(1));
        Assert.That(GetSingleton<GridSpatialIndexState>().Version, Is.EqualTo(0));
        Assert.That(Contains(records, entity), Is.False);
    }

    private Entity CreateGridEntity(
        int2 cell,
        ulong stableId,
        int layer = 0,
        bool presence = true,
        bool blocker = false,
        bool stable = true,
        bool addLayer = true)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });

        if (presence)
        {
            entityManager.AddComponentData(entity, new GridPresenceTag());
        }

        if (blocker)
        {
            entityManager.AddComponentData(entity, new GridBlockerTag());
        }

        if (stable)
        {
            entityManager.AddComponentData(entity, new StableEntityId { Value = stableId });
        }

        if (addLayer)
        {
            entityManager.AddComponentData(entity, new GridLayer { Value = layer });
        }

        return entity;
    }

    private void UpdateIndex(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
        gridSpatialIndexSystem.Update();
    }

    private void AddPendingDestroy(Entity entity)
    {
        entityManager.AddComponentData(entity, new PendingDestroy
        {
            RequestedTick = 0
        });
    }

    private void MarkSpatialIndexDirty()
    {
        GridSpatialIndexDirty.Mark(entityManager);
    }

    private bool Contains(NativeList<GridOccupantRecord> records, Entity entity)
    {
        for (int i = 0; i < records.Length; i++)
        {
            if (records[i].Entity == entity)
            {
                return true;
            }
        }

        return false;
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

    private T GetSingleton<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return entityManager.GetComponentData<T>(query.GetSingletonEntity());
    }

    private int Count<T>()
        where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private static bool HasAttribute<T>(string attributeName)
    {
        var attributes = Attribute.GetCustomAttributes(typeof(T));

        for (int i = 0; i < attributes.Length; i++)
        {
            if (attributes[i].GetType().Name == attributeName)
            {
                return true;
            }
        }

        return false;
    }
}
