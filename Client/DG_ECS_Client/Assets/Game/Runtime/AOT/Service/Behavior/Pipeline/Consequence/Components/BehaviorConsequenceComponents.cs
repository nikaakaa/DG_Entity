using Unity.Collections;
using Unity.Entities;

public struct BehaviorConsequenceReady : IComponentData
{
    public uint Tick;
}

public enum BehaviorConsequenceTerminalDetail : byte
{
    MissingDirection = 1,
    MissingResolvedBody = 2,
    MissingMemberGridPosition = 3
}

public static class BehaviorConsequenceTerminalDetails
{
    public static FixedString64Bytes ToFixedString(BehaviorConsequenceTerminalDetail detail)
    {
        switch (detail)
        {
            case BehaviorConsequenceTerminalDetail.MissingDirection:
                return new FixedString64Bytes("MissingDirection");
            case BehaviorConsequenceTerminalDetail.MissingResolvedBody:
                return new FixedString64Bytes("MissingResolvedBody");
            case BehaviorConsequenceTerminalDetail.MissingMemberGridPosition:
                return new FixedString64Bytes("MissingMemberGridPosition");
            default:
                return new FixedString64Bytes("ConsequenceFailed");
        }
    }
}
