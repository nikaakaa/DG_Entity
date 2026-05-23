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
