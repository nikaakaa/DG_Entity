using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(EventCleanupSystem))]
public partial class PresentationCueBridgeSystem : SystemBase
{
    protected override void OnUpdate()
    {
        CreateDisplacementCues();
        CreateDestroyingCues();
        CreateDestroyedCues();
    }

    private void CreateDisplacementCues()
    {
        var query = EntityManager.CreateEntityQuery(typeof(SubjectDisplacementResult));
        var events = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < events.Length; i++)
        {
            var result = EntityManager.GetComponentData<SubjectDisplacementResult>(events[i]);
            var cue = EntityManager.CreateEntity();
            EntityManager.AddComponentData(cue, new TransientEventTag());
            EntityManager.AddComponentData(cue, new PresentationCueTag());
            EntityManager.AddComponentData(cue, new PresentationDisplacementCue
            {
                Subject = result.Subject,
                Succeeded = result.Succeeded,
                FailureKind = result.FailureKind
            });
        }

        events.Dispose();
        query.Dispose();
    }

    private void CreateDestroyingCues()
    {
        var query = EntityManager.CreateEntityQuery(typeof(EntityDestroyingEvent));
        var events = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < events.Length; i++)
        {
            var destroyEvent = EntityManager.GetComponentData<EntityDestroyingEvent>(events[i]);
            var cue = EntityManager.CreateEntity();
            EntityManager.AddComponentData(cue, new TransientEventTag());
            EntityManager.AddComponentData(cue, new PresentationCueTag());
            EntityManager.AddComponentData(cue, new PresentationDestroyingCue
            {
                Source = destroyEvent.Target,
                Tick = destroyEvent.Tick
            });
        }

        events.Dispose();
        query.Dispose();
    }

    private void CreateDestroyedCues()
    {
        var query = EntityManager.CreateEntityQuery(typeof(EntityDestroyedEvent));
        var events = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < events.Length; i++)
        {
            var destroyEvent = EntityManager.GetComponentData<EntityDestroyedEvent>(events[i]);
            var cue = EntityManager.CreateEntity();
            EntityManager.AddComponentData(cue, new TransientEventTag());
            EntityManager.AddComponentData(cue, new PresentationCueTag());
            EntityManager.AddComponentData(cue, new PresentationDestroyedCue
            {
                Source = destroyEvent.Target,
                Tick = destroyEvent.Tick
            });
        }

        events.Dispose();
        query.Dispose();
    }
}
