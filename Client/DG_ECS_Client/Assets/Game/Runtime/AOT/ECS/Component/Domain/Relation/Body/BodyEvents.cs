using Unity.Entities;

public struct BodyCreatedEvent : IComponentData
{
    public Entity Body;
    public int MemberCount;
}

public struct BodyChangedEvent : IComponentData
{
    public Entity Body;
    public int MemberCount;
}

public struct BodyMergedEvent : IComponentData
{
    public Entity Body;
    public int SourceBodyCount;
    public int MemberCount;
}

public struct BodySplitEvent : IComponentData
{
    public Entity SourceBody;
    public int NewBodyCount;
}

public struct BodyDestroyedEvent : IComponentData
{
    public Entity Body;
}

