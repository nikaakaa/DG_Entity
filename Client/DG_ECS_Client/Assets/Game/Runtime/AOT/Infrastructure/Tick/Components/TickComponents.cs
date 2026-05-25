using Unity.Entities;

public struct SimulationTick : IComponentData
{
    public uint Value;
}

[System.Flags]
public enum TickPipelineFlags
{
    None = 0,
    Cleanup = 1 << 0,
    PassiveSimulation = 1 << 1,
    ActiveGameplay = 1 << 2,
    BehaviorVm = 1 << 3,
    Commit = 1 << 4,
    AdvanceSimulation = 1 << 5
}

// 外部契约：输入、固定频率、调试工具只声明本次 tick 管线允许哪些阶段。
public struct TickDriverRequest : IComponentData
{
    public TickPipelineFlags Flags;
    public uint SourceId;
}

// driver 收敛后的内部命令；只有 SimulationTickSystem 消费它。
public struct TickPipelineRequest : IComponentData
{
    public TickPipelineFlags Flags;
    public uint SourceId;
}

// 瞬时管线上下文；tick 数字事实只读 SimulationTick.Value。
public struct TickPipelineEvent : IComponentData
{
    public TickPipelineFlags Flags;
    public uint SourceId;
}
