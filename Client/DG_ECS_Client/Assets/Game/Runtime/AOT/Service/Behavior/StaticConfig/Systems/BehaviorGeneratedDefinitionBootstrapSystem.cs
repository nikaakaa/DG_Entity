using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateBefore(typeof(BehaviorStartRequestSystem))]
public partial class BehaviorGeneratedDefinitionBootstrapSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0 || HasBootstrapped())
        {
            return;
        }

        for (int i = 0; i < BehaviorGeneratedDefinitionCatalog.DefinitionCount; i++)
        {
            BootstrapDefinition(BehaviorGeneratedDefinitionCatalog.GetDefinition(i));
        }

        var marker = EntityManager.CreateEntity();
        EntityManager.AddComponentData(marker, new BehaviorGeneratedDefinitionBootstrapTag());
    }

    private bool HasBootstrapped()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorGeneratedDefinitionBootstrapTag));
        return !query.IsEmptyIgnoreFilter;
    }

    private void BootstrapDefinition(BehaviorGeneratedDefinitionEntry entry)
    {
        if (entry.DefinitionId.Value == 0 || FindDefinition(entry.DefinitionId) != Entity.Null)
        {
            return;
        }

        var steps = new NativeArray<BehaviorStep>(entry.StepCount, Allocator.Temp);
        var transitions = new NativeArray<BehaviorResultTransition>(entry.TransitionCount, Allocator.Temp);
        var diagnostics = new NativeList<BehaviorDefinitionValidationDiagnostic>(Allocator.Temp);

        try
        {
            for (int i = 0; i < entry.StepCount; i++)
            {
                var source = BehaviorGeneratedDefinitionCatalog.GetStep(entry.StepStart + i);
                steps[i] = new BehaviorStep
                {
                    AdvanceMode = source.AdvanceMode,
                    ResultContinuationDelayTicks = source.ResultContinuationDelayTicks,
                    WaitTicks = source.WaitTicks,
                    RequestTypeId = source.RequestTypeId,
                    Priority = source.Priority,
                    TargetStepIndex = source.TargetStepIndex,
                    BranchFallbackMode = source.BranchFallbackMode
                };
            }

            for (int i = 0; i < entry.TransitionCount; i++)
            {
                var source = BehaviorGeneratedDefinitionCatalog.GetTransition(entry.TransitionStart + i);
                transitions[i] = new BehaviorResultTransition
                {
                    FromStepIndex = source.FromStepIndex,
                    ResultClassId = source.ResultClassId,
                    ReasonMatchMode = source.ReasonMatchMode,
                    ReasonId = source.ReasonId,
                    NextStepIndex = source.NextStepIndex
                };
            }

            var result = BehaviorDefinitionConfigWriter.CreateDefinition(
                EntityManager,
                steps,
                transitions,
                entry.RuntimeMaxStepsPerTick,
                diagnostics);

            WriteDiagnostics(result.Definition, entry.DefinitionId, diagnostics);
            if (diagnostics.Length == 0)
            {
                EntityManager.AddComponentData(result.Definition, entry.DefinitionId);
            }
        }
        finally
        {
            steps.Dispose();
            transitions.Dispose();
            diagnostics.Dispose();
        }
    }

    private void WriteDiagnostics(
        Entity definition,
        BehaviorDefinitionId definitionId,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        if (diagnostics.Length == 0)
        {
            return;
        }

        var buffer = EntityManager.AddBuffer<BehaviorGeneratedDefinitionValidationDiagnostic>(definition);

        for (int i = 0; i < diagnostics.Length; i++)
        {
            var diagnostic = diagnostics[i];
            buffer.Add(new BehaviorGeneratedDefinitionValidationDiagnostic
            {
                DefinitionId = definitionId,
                Code = diagnostic.Code,
                StepIndex = diagnostic.StepIndex,
                TargetStepIndex = diagnostic.TargetStepIndex,
                ResultClassId = diagnostic.ResultClassId,
                ReasonMatchMode = diagnostic.ReasonMatchMode,
                ReasonId = diagnostic.ReasonId
            });
        }
    }

    private Entity FindDefinition(BehaviorDefinitionId definitionId)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorDefinitionId));
        using var definitions = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < definitions.Length; i++)
        {
            var candidate = definitions[i];
            var candidateId = EntityManager.GetComponentData<BehaviorDefinitionId>(candidate);

            if (candidateId.Value == definitionId.Value)
            {
                return candidate;
            }
        }

        return Entity.Null;
    }
}
