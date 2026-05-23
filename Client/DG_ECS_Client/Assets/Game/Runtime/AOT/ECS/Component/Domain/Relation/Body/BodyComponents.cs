using Unity.Entities;

public struct BodyTag : IComponentData
{
}

public struct BodyMember : IBufferElementData
{
    public Entity Member;
}
