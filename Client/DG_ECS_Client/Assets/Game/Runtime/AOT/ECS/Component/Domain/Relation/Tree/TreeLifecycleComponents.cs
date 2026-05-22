using Unity.Entities;

public struct TreeAttachRequest : IComponentData
{
    public Entity Parent;
    public Entity Child;
}

public struct TreeDetachRequest : IComponentData
{
    public Entity Child;
}

public struct TreeMoveSubtreeRequest : IComponentData
{
    public Entity NewParent;
    public Entity Child;
}

public struct TreeDestroySubtreeRequest : IComponentData
{
    public Entity Root;
}
