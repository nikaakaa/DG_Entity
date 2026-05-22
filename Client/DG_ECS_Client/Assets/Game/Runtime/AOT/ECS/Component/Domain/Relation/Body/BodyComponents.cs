using Unity.Entities;

public struct BodyTag : IComponentData
{
}

public struct BodyMember : IBufferElementData
{
    public Entity Member;
}

public struct BodySourceTag : IComponentData
{
}

public struct SingleEntityBodyTag : IComponentData
{
}

public struct HardBodyTag : IComponentData
{
}

public struct BodyDirtyTag : IComponentData
{
}

