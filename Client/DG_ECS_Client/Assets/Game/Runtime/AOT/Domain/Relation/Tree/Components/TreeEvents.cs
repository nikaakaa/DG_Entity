using Unity.Entities;

public struct TreeAttachedEvent : IComponentData
{
    public Entity Parent;
    public Entity Child;
}

public struct TreeDetachedEvent : IComponentData
{
    public Entity OldParent;
    public Entity Child;
}


public struct TreeSubtreeDestroyingEvent : IComponentData
{
    public Entity Root;
}
