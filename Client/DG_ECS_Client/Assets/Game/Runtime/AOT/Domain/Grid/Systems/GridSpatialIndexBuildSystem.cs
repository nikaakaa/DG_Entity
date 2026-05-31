using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(RigidBodyMemberOwnerIndexSystem))]
[UpdateAfter(typeof(HealthBodyMemberOwnerIndexSystem))]
public partial class GridSpatialIndexBuildSystem : SystemBase
{
    private const ulong FnvOffset = 14695981039346656037ul;
    private const ulong FnvPrime = 1099511628211ul;

    private NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord> cellOccupants;
    private NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord> chunkOccupants;
    private NativeParallelHashMap<GridCellKey, GridCellSummary> cellSummaries;
    private NativeList<GridSpatialIndexBuildInput> buildInputs;
    private EntityQuery tickQuery;
    private EntityQuery stateQuery;
    private EntityQuery fingerprintQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery inputQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        stateQuery = GetEntityQuery(typeof(GridSpatialIndexState));
        fingerprintQuery = GetEntityQuery(typeof(GridSpatialIndexInputFingerprint));
        dirtyQuery = GetEntityQuery(typeof(GridSpatialIndexDirtyTag));
        inputQuery = GetEntityQuery(typeof(GridPosition), typeof(GridPresenceTag));
        EnsureStateEntity();
        EnsureFingerprintEntity();
        CreateContainers(1);
        buildInputs = new NativeList<GridSpatialIndexBuildInput>(1, Allocator.Persistent);
        RequireForUpdate(tickQuery);
    }

    protected override void OnDestroy()
    {
        DisposeContainers();
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Commit | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        RebuildIfDirty();
    }

    public GridSpatialIndexReadOnly AsReadOnly()
    {
        return new GridSpatialIndexReadOnly(cellOccupants, chunkOccupants, cellSummaries);
    }

    public NativeList<GridOccupantRecord> GetEntitiesAt(int2 cell, Allocator allocator)
    {
        return AsReadOnly().GetEntitiesAt(cell, allocator);
    }

    public NativeList<GridOccupantRecord> GetBlockersAt(int2 cell, Allocator allocator)
    {
        return AsReadOnly().GetBlockersAt(cell, allocator);
    }

    public NativeList<GridOccupantRecord> GetEntitiesInChunk(int2 chunk, Allocator allocator)
    {
        return AsReadOnly().GetEntitiesInChunk(chunk, allocator);
    }

    public bool HasAnyBlocker(int2 cell)
    {
        return AsReadOnly().HasAnyBlocker(cell);
    }

    public bool TryGetCellSummary(int2 cell, out GridCellSummary summary)
    {
        return AsReadOnly().TryGetCellSummary(cell, out summary);
    }

    private void RebuildIfDirty()
    {
        EnsureStateEntity();
        EnsureFingerprintEntity();
        var stateEntity = stateQuery.GetSingletonEntity();
        var state = EntityManager.GetComponentData<GridSpatialIndexState>(stateEntity);
        var chunkSize = state.ChunkSize > 0
            ? state.ChunkSize
            : GridSpatialIndexKeys.DefaultChunkSize;

        CollectInputs();

        var nextFingerprint = ComputeFingerprint(chunkSize);
        var fingerprintEntity = fingerprintQuery.GetSingletonEntity();
        var currentFingerprint = EntityManager.GetComponentData<GridSpatialIndexInputFingerprint>(fingerprintEntity);

        if (dirtyQuery.IsEmptyIgnoreFilter
            && currentFingerprint.Count == nextFingerprint.Count
            && currentFingerprint.Hash == nextFingerprint.Hash)
        {
            state.ChunkSize = chunkSize;
            EntityManager.SetComponentData(stateEntity, state);
            return;
        }

        EnsureContainerCapacity(math.max(1, buildInputs.Length));

        using var resultArray = new NativeArray<GridSpatialIndexBuildResult>(1, Allocator.TempJob);
        new GridSpatialIndexBuildJob
        {
            Inputs = buildInputs.AsArray(),
            ChunkSize = chunkSize,
            CellOccupants = cellOccupants,
            ChunkOccupants = chunkOccupants,
            CellSummaries = cellSummaries,
            Result = resultArray
        }.Schedule().Complete();

        var result = resultArray[0];

        state.ChunkSize = chunkSize;
        state.Version++;
        state.OccupantCount = result.OccupantCount;
        state.CellCount = result.CellCount;
        EntityManager.SetComponentData(stateEntity, state);
        EntityManager.SetComponentData(fingerprintEntity, nextFingerprint);
        ClearDirtyTags();
    }

    private void CollectInputs()
    {
        buildInputs.Clear();

        using var entities = inputQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if (!EntityLifecycle.CanUse(EntityManager, entity)
                || !EntityManager.HasComponent<StableEntityId>(entity))
            {
                continue;
            }

            buildInputs.Add(new GridSpatialIndexBuildInput
            {
                Entity = entity,
                Cell = EntityManager.GetComponentData<GridPosition>(entity).Value,
                Layer = ReadLayer(entity),
                StableEntityId = EntityManager.GetComponentData<StableEntityId>(entity).Value,
                IsBlocker = EntityManager.HasComponent<GridBlockerTag>(entity) ? (byte)1 : (byte)0
            });
        }
    }

    private int ReadLayer(Entity entity)
    {
        if (!EntityManager.HasComponent<GridLayer>(entity))
        {
            return 0;
        }

        return EntityManager.GetComponentData<GridLayer>(entity).Value;
    }

    private void ClearDirtyTags()
    {
        using var dirtyTags = dirtyQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirtyTags.Length; i++)
        {
            EntityManager.DestroyEntity(dirtyTags[i]);
        }
    }

    private GridSpatialIndexInputFingerprint ComputeFingerprint(int chunkSize)
    {
        SortBuildInputsForFingerprint();

        var hash = EmptyFingerprintHash(chunkSize);

        for (int i = 0; i < buildInputs.Length; i++)
        {
            var input = buildInputs[i];
            hash = Mix(hash, (ulong)(uint)input.Entity.Index);
            hash = Mix(hash, (ulong)(uint)input.Entity.Version);
            hash = Mix(hash, (ulong)(uint)input.Cell.x);
            hash = Mix(hash, (ulong)(uint)input.Cell.y);
            hash = Mix(hash, (ulong)(uint)input.Layer);
            hash = Mix(hash, input.StableEntityId);
            hash = Mix(hash, input.IsBlocker);
        }

        return new GridSpatialIndexInputFingerprint
        {
            Hash = hash,
            Count = buildInputs.Length
        };
    }

    private void SortBuildInputsForFingerprint()
    {
        for (int i = 1; i < buildInputs.Length; i++)
        {
            var input = buildInputs[i];
            var j = i - 1;

            while (j >= 0 && CompareBuildInputs(buildInputs[j], input) > 0)
            {
                buildInputs[j + 1] = buildInputs[j];
                j--;
            }

            buildInputs[j + 1] = input;
        }
    }

    private static int CompareBuildInputs(GridSpatialIndexBuildInput left, GridSpatialIndexBuildInput right)
    {
        if (left.Entity.Index != right.Entity.Index)
        {
            return left.Entity.Index.CompareTo(right.Entity.Index);
        }

        return left.Entity.Version.CompareTo(right.Entity.Version);
    }

    private static ulong Mix(ulong hash, ulong value)
    {
        hash ^= value;
        hash *= FnvPrime;
        return hash;
    }

    private static ulong EmptyFingerprintHash(int chunkSize)
    {
        return Mix(FnvOffset, (ulong)(uint)chunkSize);
    }

    private void EnsureStateEntity()
    {
        if (!stateQuery.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new GridSpatialIndexState
        {
            ChunkSize = GridSpatialIndexKeys.DefaultChunkSize
        });
    }

    private void EnsureFingerprintEntity()
    {
        if (!fingerprintQuery.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new GridSpatialIndexInputFingerprint
        {
            Hash = EmptyFingerprintHash(GridSpatialIndexKeys.DefaultChunkSize)
        });
    }

    private void CreateContainers(int capacity)
    {
        cellOccupants = new NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord>(capacity, Allocator.Persistent);
        chunkOccupants = new NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord>(capacity, Allocator.Persistent);
        cellSummaries = new NativeParallelHashMap<GridCellKey, GridCellSummary>(capacity, Allocator.Persistent);
    }

    private void EnsureContainerCapacity(int capacity)
    {
        if (!cellOccupants.IsCreated || !chunkOccupants.IsCreated || !cellSummaries.IsCreated)
        {
            CreateContainers(capacity);
            return;
        }

        cellOccupants.Clear();
        chunkOccupants.Clear();
        cellSummaries.Clear();

        if (cellOccupants.Capacity >= capacity
            && chunkOccupants.Capacity >= capacity
            && cellSummaries.Capacity >= capacity)
        {
            return;
        }

        DisposeIndexContainers();
        CreateContainers(capacity);
    }

    private void DisposeContainers()
    {
        DisposeIndexContainers();

        if (buildInputs.IsCreated)
        {
            buildInputs.Dispose();
        }
    }

    private void DisposeIndexContainers()
    {
        if (cellOccupants.IsCreated)
        {
            cellOccupants.Dispose();
        }

        if (chunkOccupants.IsCreated)
        {
            chunkOccupants.Dispose();
        }

        if (cellSummaries.IsCreated)
        {
            cellSummaries.Dispose();
        }
    }
}

public static class GridSpatialIndexBuilder
{
    public static GridSpatialIndexBuildResult Build(
        NativeArray<GridSpatialIndexBuildInput> inputs,
        int chunkSize,
        NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord> cellOccupants,
        NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord> chunkOccupants,
        NativeParallelHashMap<GridCellKey, GridCellSummary> cellSummaries)
    {
        cellOccupants.Clear();
        chunkOccupants.Clear();
        cellSummaries.Clear();

        var result = new GridSpatialIndexBuildResult();

        for (int i = 0; i < inputs.Length; i++)
        {
            var input = inputs[i];
            var cell = GridSpatialIndexKeys.ToCellKey(input.Cell);
            var address = GridSpatialIndexKeys.ToChunkAddress(input.Cell, chunkSize);
            var record = new GridOccupantRecord
            {
                Entity = input.Entity,
                Cell = cell,
                Chunk = address.Chunk,
                LocalCell = address.LocalCell,
                Layer = input.Layer,
                StableEntityId = input.StableEntityId,
                IsBlocker = input.IsBlocker
            };

            cellOccupants.Add(cell, record);
            chunkOccupants.Add(address.Chunk, record);
            AddSummary(record, cellSummaries, ref result);
            result.OccupantCount++;
        }

        return result;
    }

    private static void AddSummary(
        GridOccupantRecord record,
        NativeParallelHashMap<GridCellKey, GridCellSummary> cellSummaries,
        ref GridSpatialIndexBuildResult result)
    {
        if (!cellSummaries.TryGetValue(record.Cell, out var summary))
        {
            summary = new GridCellSummary
            {
                Cell = record.Cell
            };
            result.CellCount++;
        }

        summary.OccupantCount++;

        if (record.IsBlocker != 0)
        {
            summary.BlockerCount++;
        }

        cellSummaries[record.Cell] = summary;
    }
}

[BurstCompile]
public struct GridSpatialIndexBuildJob : IJob
{
    [ReadOnly] public NativeArray<GridSpatialIndexBuildInput> Inputs;
    public int ChunkSize;
    public NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord> CellOccupants;
    public NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord> ChunkOccupants;
    public NativeParallelHashMap<GridCellKey, GridCellSummary> CellSummaries;
    public NativeArray<GridSpatialIndexBuildResult> Result;

    public void Execute()
    {
        Result[0] = GridSpatialIndexBuilder.Build(
            Inputs,
            ChunkSize,
            CellOccupants,
            ChunkOccupants,
            CellSummaries);
    }
}

public readonly struct GridSpatialIndexReadOnly
{
    private readonly NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord> cellOccupants;
    private readonly NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord> chunkOccupants;
    private readonly NativeParallelHashMap<GridCellKey, GridCellSummary> cellSummaries;

    public GridSpatialIndexReadOnly(
        NativeParallelMultiHashMap<GridCellKey, GridOccupantRecord> cellOccupants,
        NativeParallelMultiHashMap<GridChunkKey, GridOccupantRecord> chunkOccupants,
        NativeParallelHashMap<GridCellKey, GridCellSummary> cellSummaries)
    {
        this.cellOccupants = cellOccupants;
        this.chunkOccupants = chunkOccupants;
        this.cellSummaries = cellSummaries;
    }

    public NativeList<GridOccupantRecord> GetEntitiesAt(int2 cell, Allocator allocator)
    {
        var results = new NativeList<GridOccupantRecord>(allocator);
        var key = GridSpatialIndexKeys.ToCellKey(cell);

        if (cellOccupants.TryGetFirstValue(key, out var record, out var iterator))
        {
            do
            {
                results.Add(record);
            }
            while (cellOccupants.TryGetNextValue(out record, ref iterator));
        }

        Sort(results);
        return results;
    }

    public NativeList<GridOccupantRecord> GetBlockersAt(int2 cell, Allocator allocator)
    {
        var blockers = new NativeList<GridOccupantRecord>(allocator);
        var key = GridSpatialIndexKeys.ToCellKey(cell);

        if (cellOccupants.TryGetFirstValue(key, out var record, out var iterator))
        {
            do
            {
                if (record.IsBlocker != 0)
                {
                    blockers.Add(record);
                }
            }
            while (cellOccupants.TryGetNextValue(out record, ref iterator));
        }

        Sort(blockers);
        return blockers;
    }

    public NativeList<GridOccupantRecord> GetEntitiesInChunk(int2 chunk, Allocator allocator)
    {
        var results = new NativeList<GridOccupantRecord>(allocator);
        var key = new GridChunkKey { Value = chunk };

        if (chunkOccupants.TryGetFirstValue(key, out var record, out var iterator))
        {
            do
            {
                results.Add(record);
            }
            while (chunkOccupants.TryGetNextValue(out record, ref iterator));
        }

        Sort(results);
        return results;
    }

    public bool HasAnyBlocker(int2 cell)
    {
        return TryGetCellSummary(cell, out var summary) && summary.BlockerCount > 0;
    }

    public bool TryGetCellSummary(int2 cell, out GridCellSummary summary)
    {
        return cellSummaries.TryGetValue(GridSpatialIndexKeys.ToCellKey(cell), out summary);
    }

    private static void Sort(NativeList<GridOccupantRecord> records)
    {
        for (int i = 1; i < records.Length; i++)
        {
            var record = records[i];
            var j = i - 1;

            while (j >= 0 && Compare(records[j], record) > 0)
            {
                records[j + 1] = records[j];
                j--;
            }

            records[j + 1] = record;
        }
    }

    private static int Compare(GridOccupantRecord left, GridOccupantRecord right)
    {
        if (left.Layer != right.Layer)
        {
            return left.Layer.CompareTo(right.Layer);
        }

        if (left.StableEntityId < right.StableEntityId)
        {
            return -1;
        }

        if (left.StableEntityId > right.StableEntityId)
        {
            return 1;
        }

        if (left.Entity.Index != right.Entity.Index)
        {
            return left.Entity.Index.CompareTo(right.Entity.Index);
        }

        return left.Entity.Version.CompareTo(right.Entity.Version);
    }
}
