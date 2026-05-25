using Unity.Entities;

public struct TreeTag : IComponentData
{
}

public struct TreeFirstChild : IComponentData
{
    public Entity Value;
}

public struct TreeChild : IComponentData
{
    public Entity Parent;
    public Entity NextSibling;
}

public struct TreeDirtyTag : IComponentData
{
}
