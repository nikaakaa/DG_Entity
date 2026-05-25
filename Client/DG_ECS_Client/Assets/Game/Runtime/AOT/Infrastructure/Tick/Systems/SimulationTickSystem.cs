using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(SimulationTickSystem))]
public partial class SimulationTickDriverSystem : SystemBase
{
    protected override void OnUpdate()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TickDriverRequest));
        var requestEntities = query.ToEntityArray(Allocator.Temp);
        var selected = MergeDriverRequests(requestEntities);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            EntityManager.DestroyEntity(requestEntities[i]);
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new TickPipelineRequest
        {
            Flags = selected.Flags,
            SourceId = selected.SourceId
        });

        requestEntities.Dispose();
    }

    private TickDriverRequest MergeDriverRequests(NativeArray<Entity> requestEntities)
    {
        var merged = new TickDriverRequest
        {
            Flags = TickPipelineFlags.None,
            SourceId = 0
        };
        var hasRequest = false;

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var request = EntityManager.GetComponentData<TickDriverRequest>(requestEntities[i]);
            merged.Flags |= request.Flags;

            if (!hasRequest || request.SourceId < merged.SourceId)
            {
                merged.SourceId = request.SourceId;
                hasRequest = true;
            }
        }

        if (merged.Flags == TickPipelineFlags.None)
        {
            merged.Flags = TickPipelineFlags.Cleanup;
        }

        return merged;
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(TickBeginSystemGroup))]
public partial class SimulationTickSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineRequest>();
        EnsureTickEntity();
    }

    protected override void OnUpdate()
    {
        EnsureTickEntity();

        var tick = SystemAPI.GetSingletonRW<SimulationTick>();
        var query = EntityManager.CreateEntityQuery(typeof(TickPipelineRequest));
        var requestEntities = query.ToEntityArray(Allocator.Temp);
        var requestContext = MergePipelineRequests(requestEntities);

        if ((requestContext.Flags & TickPipelineFlags.AdvanceSimulation) != 0)
        {
            tick.ValueRW.Value++;
        }

        for (int i = 0; i < requestEntities.Length; i++)
        {
            EntityManager.DestroyEntity(requestEntities[i]);
        }

        CreateTickPipelineEvent(requestContext);

        requestEntities.Dispose();
    }

    private TickPipelineRequest MergePipelineRequests(NativeArray<Entity> requestEntities)
    {
        var merged = new TickPipelineRequest
        {
            Flags = TickPipelineFlags.None,
            SourceId = 0
        };
        var hasRequest = false;

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var request = EntityManager.GetComponentData<TickPipelineRequest>(requestEntities[i]);
            merged.Flags |= request.Flags;

            if (!hasRequest || request.SourceId < merged.SourceId)
            {
                merged.SourceId = request.SourceId;
                hasRequest = true;
            }
        }

        if (merged.Flags == TickPipelineFlags.None)
        {
            merged.Flags = TickPipelineFlags.Cleanup;
        }

        return merged;
    }

    private void EnsureTickEntity()
    {
        var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new SimulationTick { Value = 0 });
    }

    private void CreateTickPipelineEvent(TickPipelineRequest requestContext)
    {
        TransientEventWriter.Create(EntityManager, new TickPipelineEvent
        {
            Flags = requestContext.Flags,
            SourceId = requestContext.SourceId
        });
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(SimulationTickSystem))]
public partial class TickBeginSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickBeginSystemGroup))]
public partial class TickDomainSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickDomainSystemGroup))]
public partial class TickServiceSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickServiceSystemGroup))]
public partial class TickCommitSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickCommitSystemGroup))]
public partial class TickEndSystemGroup : ComponentSystemGroup
{
    protected override void OnCreate()
    {
        base.OnCreate();
        RequireForUpdate<TickPipelineEvent>();
    }
}
