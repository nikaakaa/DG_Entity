using Unity.Entities;

public struct RelationCreateRequest : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct RelationDestroyRequest : IComponentData
{
    public Entity Edge;
}

public struct RelationRetagRequest : IComponentData
{
    public Entity Edge;
}
