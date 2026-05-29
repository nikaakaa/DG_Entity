using Unity.Collections;
using Unity.Entities;

public struct BehaviorDefinitionConfigWriteResult
{
    public Entity Definition;
    public int DiagnosticCount;
}

public static class BehaviorDefinitionConfigWriter
{
    public static BehaviorDefinitionConfigWriteResult CreateDefinition(
        EntityManager entityManager,
        NativeArray<BehaviorStep> steps,
        NativeArray<BehaviorResultTransition> transitions,
        int runtimeMaxStepsPerTick,
        NativeList<BehaviorDefinitionValidationDiagnostic> diagnostics)
    {
        var definition = entityManager.CreateEntity();
        entityManager.AddComponentData(definition, new BehaviorDefinition
        {
            RuntimeMaxStepsPerTick = runtimeMaxStepsPerTick
        });

        var stepBuffer = entityManager.AddBuffer<BehaviorStep>(definition);

        for (int i = 0; i < steps.Length; i++)
        {
            stepBuffer.Add(steps[i]);
        }

        var transitionBuffer = entityManager.AddBuffer<BehaviorResultTransition>(definition);

        for (int i = 0; i < transitions.Length; i++)
        {
            transitionBuffer.Add(transitions[i]);
        }

        BehaviorDefinitionValidator.Validate(entityManager, definition, diagnostics);

        return new BehaviorDefinitionConfigWriteResult
        {
            Definition = definition,
            DiagnosticCount = diagnostics.Length
        };
    }
}
