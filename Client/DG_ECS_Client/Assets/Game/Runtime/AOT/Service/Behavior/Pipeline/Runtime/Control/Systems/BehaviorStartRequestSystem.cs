using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateBefore(typeof(BehaviorControlRequestSystem))]
public partial class BehaviorStartRequestSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorStartRequest));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];
            var request = EntityManager.GetComponentData<BehaviorStartRequest>(requestEntity);
            var definition = FindDefinition(request.DefinitionId);

            if (definition == Entity.Null)
            {
                EntityManager.DestroyEntity(requestEntity);
                continue;
            }

            var runtimeEntity = EntityManager.CreateEntity();
            var anchor = request.Anchor == Entity.Null ? request.Owner : request.Anchor;

            EntityManager.AddComponentData(runtimeEntity, new BehaviorRuntime
            {
                Owner = request.Owner,
                Anchor = anchor,
                State = BehaviorRuntimeState.Running
            });
            EntityManager.AddComponentData(runtimeEntity, request.RuntimeId);
            EntityManager.AddComponentData(runtimeEntity, new BehaviorDefinitionRef { Definition = definition });
            EntityManager.AddComponentData(runtimeEntity, new BehaviorRequestSequence { Next = 0 });
            EntityManager.AddBuffer<BehaviorStackFrame>(runtimeEntity).Add(new BehaviorStackFrame
            {
                Program = definition,
                StepIndex = 0,
                ReturnStepIndex = -1,
                LocalBase = 0
            });
            BehaviorRuntimeRequestInputTransfer.CopyStartInputs(EntityManager, requestEntity, runtimeEntity);
            EntityManager.AddComponentData(requestEntity, new BehaviorRuntimeInputCarrier { Runtime = runtimeEntity });
            EntityManager.RemoveComponent<BehaviorStartRequest>(requestEntity);
            BehaviorTagPolicyCopy.CopyDefinitionPolicy(EntityManager, definition, runtimeEntity);
        }
    }

    private Entity FindDefinition(BehaviorDefinitionId definitionId)
    {
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorDefinitionId),
            typeof(BehaviorDefinition),
            typeof(BehaviorStep));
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

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRuntimeRequestInputTransferSystemGroup))]
[UpdateBefore(typeof(BehaviorRequestGateSystemGroup))]
public partial class BehaviorRuntimeInputCarrierCleanupSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRuntimeInputCarrier));
        using var carriers = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < carriers.Length; i++)
        {
            EntityManager.DestroyEntity(carriers[i]);
        }
    }
}
