using Unity.Collections;
using Unity.Entities;

public struct BehaviorResultReasonId
{
    public uint Value;

    public override string ToString()
    {
        if (Value == BehaviorResultReasons.None.Value)
        {
            return nameof(BehaviorResultReasons.None);
        }

        if (Value == BehaviorResultReasons.ResolverFailed.Value)
        {
            return nameof(BehaviorResultReasons.ResolverFailed);
        }

        if (Value == BehaviorResultReasons.ClaimFailed.Value)
        {
            return nameof(BehaviorResultReasons.ClaimFailed);
        }

        if (Value == BehaviorResultReasons.ArbitrationFailed.Value)
        {
            return nameof(BehaviorResultReasons.ArbitrationFailed);
        }

        if (Value == BehaviorResultReasons.CommitFailed.Value)
        {
            return nameof(BehaviorResultReasons.CommitFailed);
        }

        if (Value == BehaviorResultReasons.TagBlocked.Value)
        {
            return nameof(BehaviorResultReasons.TagBlocked);
        }

        if (Value == BehaviorResultReasons.ConsequenceFailed.Value)
        {
            return nameof(BehaviorResultReasons.ConsequenceFailed);
        }

        if (Value == BehaviorResultReasons.ConsequenceBlocked.Value)
        {
            return nameof(BehaviorResultReasons.ConsequenceBlocked);
        }

        if (Value == BehaviorResultReasons.PlanRejected.Value)
        {
            return nameof(BehaviorResultReasons.PlanRejected);
        }

        return Value.ToString();
    }

    public static bool operator ==(BehaviorResultReasonId left, BehaviorResultReasonId right)
    {
        return left.Value == right.Value;
    }

    public static bool operator !=(BehaviorResultReasonId left, BehaviorResultReasonId right)
    {
        return left.Value != right.Value;
    }

    public override bool Equals(object obj)
    {
        return obj is BehaviorResultReasonId other && other.Value == Value;
    }

    public override int GetHashCode()
    {
        return (int)Value;
    }
}

public static class BehaviorResultReasons
{
    public static BehaviorResultReasonId None => new BehaviorResultReasonId { Value = 0 };
    public static BehaviorResultReasonId ResolverFailed => new BehaviorResultReasonId { Value = 1 };
    public static BehaviorResultReasonId ClaimFailed => new BehaviorResultReasonId { Value = 2 };
    public static BehaviorResultReasonId ArbitrationFailed => new BehaviorResultReasonId { Value = 3 };
    public static BehaviorResultReasonId CommitFailed => new BehaviorResultReasonId { Value = 4 };
    public static BehaviorResultReasonId TagBlocked => new BehaviorResultReasonId { Value = 5 };
    public static BehaviorResultReasonId ConsequenceFailed => new BehaviorResultReasonId { Value = 6 };
    public static BehaviorResultReasonId ConsequenceBlocked => new BehaviorResultReasonId { Value = 7 };
    public static BehaviorResultReasonId PlanRejected => new BehaviorResultReasonId { Value = 8 };
}

public enum BehaviorResultCloseReason : byte
{
    None = 0,
    RuntimeMissing = 1,
    RuntimeNotWaiting = 2,
    RuntimeTerminal = 3,
    RequestMismatch = 4,
    LifecycleConflict = 5
}

public struct BehaviorRequestTerminal : IComponentData
{
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonId ReasonId;
    public FixedString64Bytes Detail;
    public byte ResultEmitted;
    public uint TerminalTick;
}

public struct BehaviorResultConsumed : IComponentData
{
    public uint Tick;
}

public struct BehaviorResultClosed : IComponentData
{
    public BehaviorResultCloseReason Reason;
    public uint Tick;
}

public struct BehaviorRequestLifecycleConflict : IComponentData
{
    public BehaviorResultClassId ExpectedClassId;
    public BehaviorResultClassId ExistingClassId;
    public BehaviorResultReasonId ExpectedReasonId;
    public FixedString64Bytes ExpectedDetail;
    public FixedString64Bytes ExistingReason;
    public uint Tick;
}
