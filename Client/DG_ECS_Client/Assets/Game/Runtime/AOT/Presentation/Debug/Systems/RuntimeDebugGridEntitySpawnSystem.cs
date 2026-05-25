#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial class RuntimeDebugGridEntitySpawnSystem : SystemBase
{
    private const ulong DefaultFirstStableId = 1000000UL;

    protected override void OnCreate()
    {
        RequireForUpdate<RuntimeDebugSpawnGridEntityRequest>();
    }

    protected override void OnUpdate()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(RuntimeDebugSpawnGridEntityRequest));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<RuntimeDebugSpawnGridEntityRequest>(requestEntity);
            CreateGridEntity(request);
            EntityManager.DestroyEntity(requestEntity);
        }
    }

    private Entity CreateGridEntity(RuntimeDebugSpawnGridEntityRequest request)
    {
        var source = EntityManager.CreateEntity();
        EntityManager.AddComponentData(source, new GridPosition { Value = request.GridPosition });
        EntityManager.AddComponentData(source, new GridPresenceTag());
        EntityManager.AddComponentData(source, new StableEntityId
        {
            Value = ResolveStableId(request)
        });

        if (request.AddGridBlocker != 0)
        {
            EntityManager.AddComponentData(source, new GridBlockerTag());
        }

        if (request.AddRuntimeDebugFixtureTag != 0)
        {
            EntityManager.AddComponentData(source, new RuntimeDebugFixtureTag { SourceId = RuntimeWorldEditorUtility.DebugSourceId });
        }

        return source;
    }

    private ulong ResolveStableId(RuntimeDebugSpawnGridEntityRequest request)
    {
        if (request.UseProvidedStableId != 0)
        {
            EnsureCounterPast(request.StableId);
            return request.StableId;
        }

        var counterEntity = EnsureCounter();
        var counter = EntityManager.GetComponentData<RuntimeDebugStableIdCounter>(counterEntity);
        var stableId = counter.NextStableId;
        counter.NextStableId++;
        EntityManager.SetComponentData(counterEntity, counter);
        return stableId;
    }

    private void EnsureCounterPast(ulong stableId)
    {
        var counterEntity = EnsureCounter();
        var counter = EntityManager.GetComponentData<RuntimeDebugStableIdCounter>(counterEntity);

        if (counter.NextStableId <= stableId)
        {
            counter.NextStableId = stableId + 1UL;
            EntityManager.SetComponentData(counterEntity, counter);
        }
    }

    private Entity EnsureCounter()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(RuntimeDebugStableIdCounter));

        if (!query.IsEmptyIgnoreFilter)
        {
            return query.GetSingletonEntity();
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new RuntimeDebugStableIdCounter
        {
            NextStableId = DefaultFirstStableId
        });
        return entity;
    }
}
#endif
