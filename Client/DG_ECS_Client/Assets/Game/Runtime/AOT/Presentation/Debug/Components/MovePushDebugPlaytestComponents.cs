using Unity.Entities;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
public enum MovePushDebugEntityKind : byte
{
    None = 0,
    Actor = 1,
    Box = 2,
    Blocker = 3
}

public struct MovePushDebugActorTag : IComponentData
{
}

public struct MovePushDebugBoxTag : IComponentData
{
}

public struct MovePushDebugBlockerTag : IComponentData
{
}
#endif
