using Unity.Collections;
using Unity.Entities;

public struct BehaviorResultClassId
{
    public uint Value;

    public override string ToString()
    {
        if (Value == BehaviorResultClasses.Succeeded.Value)
        {
            return nameof(BehaviorResultClasses.Succeeded);
        }

        if (Value == BehaviorResultClasses.Failed.Value)
        {
            return nameof(BehaviorResultClasses.Failed);
        }

        if (Value == BehaviorResultClasses.Rejected.Value)
        {
            return nameof(BehaviorResultClasses.Rejected);
        }

        if (Value == BehaviorResultClasses.Blocked.Value)
        {
            return nameof(BehaviorResultClasses.Blocked);
        }

        if (Value == BehaviorResultClasses.Interrupted.Value)
        {
            return nameof(BehaviorResultClasses.Interrupted);
        }

        return Value.ToString();
    }

    public static bool operator ==(BehaviorResultClassId left, BehaviorResultClassId right)
    {
        return left.Value == right.Value;
    }

    public static bool operator !=(BehaviorResultClassId left, BehaviorResultClassId right)
    {
        return left.Value != right.Value;
    }

    public override bool Equals(object obj)
    {
        return obj is BehaviorResultClassId other && other.Value == Value;
    }

    public override int GetHashCode()
    {
        return (int)Value;
    }
}

public static class BehaviorResultClasses
{
    public static BehaviorResultClassId Succeeded => new BehaviorResultClassId { Value = 1 };
    public static BehaviorResultClassId Failed => new BehaviorResultClassId { Value = 2 };
    public static BehaviorResultClassId Rejected => new BehaviorResultClassId { Value = 3 };
    public static BehaviorResultClassId Blocked => new BehaviorResultClassId { Value = 4 };
    public static BehaviorResultClassId Interrupted => new BehaviorResultClassId { Value = 5 };
}

public struct BehaviorResult : IComponentData
{
    public BehaviorRequestId RequestId;
    public BehaviorResultClassId ClassId;
    public BehaviorResultReasonId ReasonId;
    public FixedString64Bytes Reason;
    public uint CreatedTick;
    public uint ReadyTick;
}
