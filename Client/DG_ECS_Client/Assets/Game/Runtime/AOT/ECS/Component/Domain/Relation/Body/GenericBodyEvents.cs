using Unity.Entities;

public struct BodyCreatedEvent<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
    public int MemberCount;
}

public struct BodyChangedEvent<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
    public int MemberCount;
}

public struct BodyMergedEvent<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
    public int SourceBodyCount;
    public int MemberCount;
}

public struct BodySplitEvent<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity SourceBody;
    public int NewBodyCount;
}

public struct BodyDestroyedEvent<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
}
