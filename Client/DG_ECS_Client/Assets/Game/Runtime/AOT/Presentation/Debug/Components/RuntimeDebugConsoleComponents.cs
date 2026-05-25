using Unity.Entities;
using Unity.Mathematics;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
public struct RuntimeDebugSpawnGridEntityRequest : IComponentData
{
    public int2 GridPosition;
    public ulong StableId;
    public byte UseProvidedStableId;
    public byte AddGridBlocker;
    public byte AddRuntimeDebugFixtureTag;
}

public struct RuntimeDebugDestroyEntityRequest : IComponentData
{
    public Entity Target;
}

public struct RuntimeDebugStableIdCounter : IComponentData
{
    public ulong NextStableId;
}

public struct RuntimeDebugFixtureTag : IComponentData
{
    public uint SourceId;
}
#endif
