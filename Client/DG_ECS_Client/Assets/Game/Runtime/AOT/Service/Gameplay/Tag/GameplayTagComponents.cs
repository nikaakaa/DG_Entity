using Unity.Entities;

public struct GameplayTagId
{
    public ulong Value;
}

public struct OwnedGameplayTag : IBufferElementData
{
    public GameplayTagId Tag;
    public int Count;
}
