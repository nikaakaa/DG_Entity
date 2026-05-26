using Unity.Entities;

public struct PushableTag : IComponentData
{
}

public struct PushWeight : IComponentData
{
    public int Value;
}

public struct PushPower : IComponentData
{
    public int Value;
}

public struct RopeableTag : IComponentData
{
}

public enum FacingDirection
{
    Up,
    Down,
    Left,
    Right
}

public struct Facing : IComponentData
{
    public FacingDirection Value;
}

public enum GridDirection
{
    Up,
    Down,
    Left,
    Right,
    UpLeft,
    UpRight,
    DownLeft,
    DownRight
}

public struct MoveDirection : IComponentData
{
    public GridDirection Value;
}

public struct PlayerControllerBodySource : IComponentData
{
    public Entity SourceEntity;
}
