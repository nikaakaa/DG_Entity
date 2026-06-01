using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(GameplayEffectSystemGroup))]
[UpdateBefore(typeof(BehaviorProgramRuntimeAdvanceSystem))]
[UpdateBefore(typeof(BehaviorRequestGateSystemGroup))]
public partial class GameplayRelationUpdateSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}
