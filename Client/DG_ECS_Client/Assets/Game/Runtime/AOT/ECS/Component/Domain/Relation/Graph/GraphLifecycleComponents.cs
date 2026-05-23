using Unity.Entities;

public struct GraphCreateRequest : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct GraphDestroyRequest : IComponentData
{
    public Entity Edge;
}

public struct GraphRetagRequest : IComponentData
{
    public Entity Edge;
}
