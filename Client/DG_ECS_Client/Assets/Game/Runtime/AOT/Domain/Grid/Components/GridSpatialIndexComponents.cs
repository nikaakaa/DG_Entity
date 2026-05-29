using System;
using Unity.Entities;
using Unity.Mathematics;

public struct GridCellKey : IEquatable<GridCellKey>
{
    public int2 Value;

    public bool Equals(GridCellKey other)
    {
        return math.all(Value == other.Value);
    }

    public override bool Equals(object obj)
    {
        return obj is GridCellKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return unchecked((int)math.hash(Value));
    }
}

public struct GridChunkKey : IEquatable<GridChunkKey>
{
    public int2 Value;

    public bool Equals(GridChunkKey other)
    {
        return math.all(Value == other.Value);
    }

    public override bool Equals(object obj)
    {
        return obj is GridChunkKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return unchecked((int)math.hash(Value));
    }
}

public struct GridChunkAddress
{
    public GridChunkKey Chunk;
    public int2 LocalCell;
}

public struct GridOccupantRecord
{
    public Entity Entity;
    public GridCellKey Cell;
    public GridChunkKey Chunk;
    public int2 LocalCell;
    public int Layer;
    public ulong StableEntityId;
    public byte IsBlocker;
}

public struct GridSpatialIndexBuildInput
{
    public Entity Entity;
    public int2 Cell;
    public int Layer;
    public ulong StableEntityId;
    public byte IsBlocker;
}

public struct GridCellSummary
{
    public GridCellKey Cell;
    public int OccupantCount;
    public int BlockerCount;
}

public struct GridSpatialIndexBuildResult
{
    public int OccupantCount;
    public int CellCount;
}

public struct GridSpatialIndexState : IComponentData
{
    public int ChunkSize;
    public uint Version;
    public int OccupantCount;
    public int CellCount;
}

public struct GridSpatialIndexDirtyTag : IComponentData
{
}

public struct GridSpatialIndexInputFingerprint : IComponentData
{
    public ulong Hash;
    public int Count;
}

public static class GridSpatialIndexDirty
{
    public static void Mark(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GridSpatialIndexDirtyTag));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridSpatialIndexDirtyTag());
    }

    public static void Clear(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GridSpatialIndexDirtyTag));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }
}

public static class GridSpatialIndexKeys
{
    public const int DefaultChunkSize = 32;

    public static GridCellKey ToCellKey(int2 worldCell)
    {
        return new GridCellKey { Value = worldCell };
    }

    public static GridChunkKey ToChunkKey(int2 worldCell, int chunkSize = DefaultChunkSize)
    {
        return new GridChunkKey
        {
            Value = new int2(
                FloorDiv(worldCell.x, chunkSize),
                FloorDiv(worldCell.y, chunkSize))
        };
    }

    public static int2 ToLocalCell(int2 worldCell, int chunkSize = DefaultChunkSize)
    {
        var chunk = ToChunkKey(worldCell, chunkSize);
        return worldCell - chunk.Value * chunkSize;
    }

    public static GridChunkAddress ToChunkAddress(int2 worldCell, int chunkSize = DefaultChunkSize)
    {
        var chunk = ToChunkKey(worldCell, chunkSize);
        return new GridChunkAddress
        {
            Chunk = chunk,
            LocalCell = worldCell - chunk.Value * chunkSize
        };
    }

    public static int FloorDiv(int value, int divisor)
    {
        if (divisor <= 0)
        {
            return 0;
        }

        var quotient = value / divisor;
        var remainder = value % divisor;

        if (remainder != 0 && ((remainder < 0) != (divisor < 0)))
        {
            quotient--;
        }

        return quotient;
    }
}
