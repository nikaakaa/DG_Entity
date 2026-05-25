using Unity.Entities;

public struct BodySourceDeclareRequest<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
}

public struct BodySourceRevokeRequest<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
}
