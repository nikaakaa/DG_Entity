using Unity.Entities;

public struct BodyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodySourceTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyDirtyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyMemberOwnerIndexDirtyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyMemberOwner<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
    public byte IsAmbiguous;
}
