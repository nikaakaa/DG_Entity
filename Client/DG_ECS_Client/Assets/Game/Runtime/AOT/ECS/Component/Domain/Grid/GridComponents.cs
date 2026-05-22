using Unity.Entities;
using Unity.Mathematics;

public struct GridPosition : IComponentData
{
    public int2 Value;
}

public struct GridPresenceTag : IComponentData
{
}

public struct GridBlockerTag : IComponentData
{
}

public struct GridLayer : IComponentData
{
    public int Value;
}
