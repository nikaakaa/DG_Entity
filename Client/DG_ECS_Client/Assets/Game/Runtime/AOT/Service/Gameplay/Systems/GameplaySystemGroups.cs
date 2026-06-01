using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateBefore(typeof(GameplayRelationUpdateSystemGroup))]
public partial class GameplayEffectSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}
