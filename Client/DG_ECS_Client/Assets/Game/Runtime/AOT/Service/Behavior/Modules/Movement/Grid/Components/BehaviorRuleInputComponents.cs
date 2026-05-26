using Unity.Entities;
using Unity.Mathematics;

public struct BehaviorGridDisplacementInput : IComponentData
{
    public int2 Direction;
}
