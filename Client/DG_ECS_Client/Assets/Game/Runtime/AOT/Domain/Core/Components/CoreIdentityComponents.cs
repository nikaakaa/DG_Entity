using Unity.Entities;

public struct StableEntityId : IComponentData
{
    public ulong Value;
}

public struct AuthorityTick : IComponentData
{
    public uint Value;
}
