using Unity.Collections;
using Unity.Entities;

public struct BehaviorModuleId
{
    public ulong Value;
}

public struct BehaviorInputSlotId
{
    public ulong Value;
}

public struct BehaviorResolverContractId
{
    public ulong Value;
}

public struct BehaviorPolicyId
{
    public ulong Value;
}

public struct BehaviorClaimResourceId
{
    public ulong Value;
}

public struct BehaviorCommandId
{
    public ulong Value;
}

public struct BehaviorCommandTargetBindingId
{
    public ulong Value;
}

public static class BehaviorCommandTargetBindings
{
    public static BehaviorCommandTargetBindingId Owner => new BehaviorCommandTargetBindingId { Value = 1 };
}

public struct BehaviorStaticRequestDeclaration
{
    public BehaviorRequestTypeId RequestTypeId;
    public BehaviorModuleId ModuleId;
    public BehaviorInputSlotId RequiredInputSlotId;
    public BehaviorResolverContractId ResolverContractId;
    public BehaviorPolicyId PolicyId;
    public BehaviorClaimResourceId ClaimResourceId;
    public BehaviorResultReasonId MissingInputReasonId;
    public FixedString64Bytes TraceLabel;
}

public struct BehaviorStaticProgramStep
{
    public BehaviorStepAdvanceMode AdvanceMode;
    public uint ResultContinuationDelayTicks;
    public uint WaitTicks;
    public BehaviorRequestTypeId RequestTypeId;
    public int Priority;
    public int TargetStepIndex;
    public BehaviorBranchFallbackMode BranchFallbackMode;
}

public struct BehaviorStaticResultTransition
{
    public int FromStepIndex;
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonMatchMode ReasonMatchMode;
    public BehaviorResultReasonId ReasonId;
    public int NextStepIndex;
}

public struct BehaviorGeneratedDefinitionEntry
{
    public BehaviorDefinitionId DefinitionId;
    public int RuntimeMaxStepsPerTick;
    public int StepStart;
    public int StepCount;
    public int TransitionStart;
    public int TransitionCount;
}

public struct BehaviorStaticCommandBinding
{
    public BehaviorCommandId CommandId;
    public BehaviorDefinitionId DefinitionId;
    public BehaviorInputSlotId RuntimeInputSlotId;
    public BehaviorRequestTypeId RequestTypeId;
    public BehaviorCommandTargetBindingId TargetBindingId;
}

public struct BehaviorGeneratedDefinitionBootstrapTag : IComponentData
{
}

public struct BehaviorGeneratedDefinitionValidationDiagnostic : IBufferElementData
{
    public BehaviorDefinitionId DefinitionId;
    public BehaviorDefinitionValidationCode Code;
    public int StepIndex;
    public int TargetStepIndex;
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonMatchMode ReasonMatchMode;
    public BehaviorResultReasonId ReasonId;
}

public static class BehaviorCoreStaticIds
{
    public static BehaviorInputSlotId NoneInput => new BehaviorInputSlotId { Value = 0 };
    public static BehaviorPolicyId NonePolicy => new BehaviorPolicyId { Value = 0 };
    public static BehaviorClaimResourceId NoneClaimResource => new BehaviorClaimResourceId { Value = 0 };
}
