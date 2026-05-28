using Unity.Entities;

public struct BodySourceGrantKey
{
    public ulong Value;
}

public struct BodySourceGrant<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
    public BodySourceGrantKey Key;
}

public struct BodySourceGrantRequest<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
    public BodySourceGrantKey Key;
}

public struct BodySourceReleaseRequest<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
    public BodySourceGrantKey Key;
}

public struct BodySourceManagedByGrants<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}
