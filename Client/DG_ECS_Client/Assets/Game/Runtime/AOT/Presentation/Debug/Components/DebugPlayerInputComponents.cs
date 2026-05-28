using Unity.Entities;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
public struct PlayerControllerBodySource : IComponentData
{
    public Entity SourceEntity;
}
#endif
