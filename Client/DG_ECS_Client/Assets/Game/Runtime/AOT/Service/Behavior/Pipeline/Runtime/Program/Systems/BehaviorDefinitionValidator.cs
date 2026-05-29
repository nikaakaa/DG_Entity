using Unity.Collections;
using Unity.Entities;

public enum BehaviorDefinitionValidationCode : byte
{
    MissingDefinition = 0,
    MissingSteps = 1,
    JumpTargetOutOfRange = 2,
    BranchFallbackTargetOutOfRange = 3,
    TransitionFromStepOutOfRange = 4,
    TransitionNextStepOutOfRange = 5,
    DuplicateExactTransition = 6,
    DuplicateAnyTransition = 7,
    BranchMissingTransitionAndFallback = 8,
    ResultContinuationDelayOnNonRequestStep = 9
}

public struct BehaviorDefinitionValidationDiagnostic
{
    public BehaviorDefinitionValidationCode Code;
    public int StepIndex;
    public int TargetStepIndex;
    public BehaviorResultClassId ResultClassId;
    public BehaviorResultReasonMatchMode ReasonMatchMode;
    public BehaviorResultReasonId ReasonId;
}

public static class BehaviorDefinitionValidator
{
    public static void Validate(
        EntityManager entityManager,
        Entity definition,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        if (definition == Entity.Null || !entityManager.Exists(definition))
        {
            Add(diagnostics, BehaviorDefinitionValidationCode.MissingDefinition);
            return;
        }

        if (!entityManager.HasBuffer<BehaviorStep>(definition))
        {
            Add(diagnostics, BehaviorDefinitionValidationCode.MissingSteps);
            return;
        }

        var steps = entityManager.GetBuffer<BehaviorStep>(definition);
        var transitions = entityManager.HasBuffer<BehaviorResultTransition>(definition)
            ? entityManager.GetBuffer<BehaviorResultTransition>(definition)
            : default;

        ValidateSteps(steps, transitions, diagnostics);
        ValidateTransitions(steps.Length, transitions, diagnostics);
        ValidateDuplicateTransitions(transitions, diagnostics);
    }

    private static void ValidateSteps(
        DynamicBuffer<BehaviorStep> steps,
        DynamicBuffer<BehaviorResultTransition> transitions,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        for (int i = 0; i < steps.Length; i++)
        {
            var step = steps[i];

            if (step.AdvanceMode == BehaviorStepAdvanceMode.Jump)
            {
                ValidateTarget(
                    diagnostics,
                    BehaviorDefinitionValidationCode.JumpTargetOutOfRange,
                    i,
                    step.TargetStepIndex,
                    steps.Length);
            }

            if (step.AdvanceMode != BehaviorStepAdvanceMode.WaitRequest
                && step.ResultContinuationDelayTicks > 0)
            {
                Add(diagnostics, BehaviorDefinitionValidationCode.ResultContinuationDelayOnNonRequestStep, i);
            }

            if (step.AdvanceMode != BehaviorStepAdvanceMode.BranchOnLastResult)
            {
                continue;
            }

            if (step.BranchFallbackMode == BehaviorBranchFallbackMode.JumpToTarget)
            {
                ValidateTarget(
                    diagnostics,
                    BehaviorDefinitionValidationCode.BranchFallbackTargetOutOfRange,
                    i,
                    step.TargetStepIndex,
                    steps.Length);
            }

            if (!HasTransitionFromStep(transitions, i)
                && step.BranchFallbackMode != BehaviorBranchFallbackMode.Fail
                && step.BranchFallbackMode != BehaviorBranchFallbackMode.JumpToTarget)
            {
                Add(diagnostics, BehaviorDefinitionValidationCode.BranchMissingTransitionAndFallback, i);
            }
        }
    }

    private static bool HasTransitionFromStep(
        DynamicBuffer<BehaviorResultTransition> transitions,
        int stepIndex)
    {
        if (!transitions.IsCreated)
        {
            return false;
        }

        for (int i = 0; i < transitions.Length; i++)
        {
            if (transitions[i].FromStepIndex == stepIndex)
            {
                return true;
            }
        }

        return false;
    }

    private static void ValidateTransitions(
        int stepCount,
        DynamicBuffer<BehaviorResultTransition> transitions,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        if (!transitions.IsCreated)
        {
            return;
        }

        for (int i = 0; i < transitions.Length; i++)
        {
            var transition = transitions[i];

            ValidateTarget(
                diagnostics,
                BehaviorDefinitionValidationCode.TransitionFromStepOutOfRange,
                transition.FromStepIndex,
                transition.FromStepIndex,
                stepCount,
                transition);
            ValidateTarget(
                diagnostics,
                BehaviorDefinitionValidationCode.TransitionNextStepOutOfRange,
                transition.FromStepIndex,
                transition.NextStepIndex,
                stepCount,
                transition);
        }
    }

    private static void ValidateDuplicateTransitions(
        DynamicBuffer<BehaviorResultTransition> transitions,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        if (!transitions.IsCreated)
        {
            return;
        }

        for (int i = 0; i < transitions.Length; i++)
        {
            var left = transitions[i];

            for (int j = i + 1; j < transitions.Length; j++)
            {
                var right = transitions[j];

                if (left.FromStepIndex != right.FromStepIndex
                    || left.ResultClassId != right.ResultClassId
                    || left.ReasonMatchMode != right.ReasonMatchMode)
                {
                    continue;
                }

                if (left.ReasonMatchMode == BehaviorResultReasonMatchMode.Any)
                {
                    Add(diagnostics, BehaviorDefinitionValidationCode.DuplicateAnyTransition, left.FromStepIndex, left);
                    continue;
                }

                if (left.ReasonId == right.ReasonId)
                {
                    Add(diagnostics, BehaviorDefinitionValidationCode.DuplicateExactTransition, left.FromStepIndex, left);
                }
            }
        }
    }

    private static void ValidateTarget(
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics,
        BehaviorDefinitionValidationCode code,
        int stepIndex,
        int targetStepIndex,
        int stepCount)
    {
        if (targetStepIndex < 0 || targetStepIndex >= stepCount)
        {
            Add(diagnostics, code, stepIndex, targetStepIndex);
        }
    }

    private static void ValidateTarget(
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics,
        BehaviorDefinitionValidationCode code,
        int stepIndex,
        int targetStepIndex,
        int stepCount,
        BehaviorResultTransition transition)
    {
        if (targetStepIndex < 0 || targetStepIndex >= stepCount)
        {
            Add(diagnostics, code, stepIndex, transition);
        }
    }

    private static void Add(
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics,
        BehaviorDefinitionValidationCode code,
        int stepIndex = -1,
        int targetStepIndex = -1)
    {
        diagnostics.Add(new BehaviorDefinitionValidationDiagnostic
        {
            Code = code,
            StepIndex = stepIndex,
            TargetStepIndex = targetStepIndex
        });
    }

    private static void Add(
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics,
        BehaviorDefinitionValidationCode code,
        int stepIndex,
        BehaviorResultTransition transition)
    {
        diagnostics.Add(new BehaviorDefinitionValidationDiagnostic
        {
            Code = code,
            StepIndex = stepIndex,
            TargetStepIndex = transition.NextStepIndex,
            ResultClassId = transition.ResultClassId,
            ReasonMatchMode = transition.ReasonMatchMode,
            ReasonId = transition.ReasonId
        });
    }
}
