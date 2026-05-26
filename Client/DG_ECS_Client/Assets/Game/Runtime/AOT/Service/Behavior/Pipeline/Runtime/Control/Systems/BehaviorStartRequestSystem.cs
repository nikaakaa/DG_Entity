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
            var runtimeEntity = EntityManager.CreateEntity();
            var anchor = request.Anchor == Entity.Null ? request.Owner : request.Anchor;

            EntityManager.AddComponentData(runtimeEntity, new BehaviorRuntime
            {
                Owner = request.Owner,
                Anchor = anchor,
                State = BehaviorRuntimeState.Running
            });
            EntityManager.AddComponentData(runtimeEntity, request.RuntimeId);
            EntityManager.AddComponentData(runtimeEntity, new BehaviorDefinitionRef { Definition = request.Definition });
            EntityManager.AddComponentData(runtimeEntity, new BehaviorRequestSequence { Next = 0 });
            EntityManager.AddBuffer<BehaviorStackFrame>(runtimeEntity).Add(new BehaviorStackFrame
            {
                Program = request.Definition,
                StepIndex = 0,
                ReturnStepIndex = -1,
                LocalBase = 0
            });
            BehaviorTagPolicyCopy.CopyDefinitionPolicy(EntityManager, request.Definition, runtimeEntity);

            EntityManager.DestroyEntity(requestEntity);
        }
    }
}
