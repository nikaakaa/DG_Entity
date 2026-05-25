using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateAfter(typeof(TickEndSystemGroup))]
public partial class EventCleanupSystem : SystemBase
{
    protected override void OnUpdate()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TransientEventTag));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            EntityManager.DestroyEntity(entities[i]);
        }

        entities.Dispose();
    }
}
