using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

[UpdateInGroup(typeof(GameplayRelationUpdateSystemGroup))]
[UpdateAfter(typeof(GraphLifecycleSystem))]
public partial class GraphIncidentIndexBuildSystem : SystemBase
{
    private EntityQuery tickQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery incidentBufferQuery;
    private EntityQuery graphEdgeQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        dirtyQuery = GetEntityQuery(typeof(GraphIncidentIndexDirtyTag));
        incidentBufferQuery = GetEntityQuery(typeof(GraphIncidentEdge));
        graphEdgeQuery = GetEntityQuery(typeof(GraphEdge));
        RequireForUpdate(tickQuery);
        RequireForUpdate(dirtyQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        ClearIncidentBuffers();
        RebuildIncidentBuffers();
        ClearDirtyTags();
    }

    private void ClearIncidentBuffers()
    {
        var entities = incidentBufferQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            EntityManager.GetBuffer<GraphIncidentEdge>(entities[i]).Clear();
        }

        entities.Dispose();
    }

    private void RebuildIncidentBuffers()
    {
        var edges = graphEdgeQuery.ToEntityArray(Allocator.Temp);
        var inputs = new NativeList<GraphIncidentIndexBuildInput>(edges.Length, Allocator.TempJob);
        var incidents = new NativeList<GraphIncidentIndexBuildRecord>(edges.Length * 2, Allocator.TempJob);

        for (int i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];
            var relation = EntityManager.GetComponentData<GraphEdge>(edge);

            inputs.Add(new GraphIncidentIndexBuildInput
            {
                Edge = edge,
                A = relation.A,
                B = relation.B,
                EdgeAvailable = EntityLifecycle.CanUse(EntityManager, edge) ? (byte)1 : (byte)0,
                AAvailable = IsAvailableEndpoint(relation.A) ? (byte)1 : (byte)0,
                BAvailable = IsAvailableEndpoint(relation.B) ? (byte)1 : (byte)0
            });
        }

        var job = new GraphIncidentIndexBuildJob
        {
            Inputs = inputs,
            IncidentRecords = incidents
        };

        job.Schedule().Complete();

        for (int i = 0; i < incidents.Length; i++)
        {
            AddIncidentEdge(incidents[i].Endpoint, incidents[i].Edge);
        }

        incidents.Dispose();
        inputs.Dispose();
        edges.Dispose();
    }

    private void ClearDirtyTags()
    {
        using var dirtyTags = dirtyQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirtyTags.Length; i++)
        {
            EntityManager.DestroyEntity(dirtyTags[i]);
        }
    }

    private bool IsAvailableEndpoint(Entity endpoint)
    {
        return EntityLifecycle.CanUse(EntityManager, endpoint);
    }

    private void AddIncidentEdge(Entity endpoint, Entity edge)
    {
        var buffer = EntityManager.HasBuffer<GraphIncidentEdge>(endpoint)
            ? EntityManager.GetBuffer<GraphIncidentEdge>(endpoint)
            : EntityManager.AddBuffer<GraphIncidentEdge>(endpoint);

        buffer.Add(new GraphIncidentEdge
        {
            Edge = edge
        });
    }
}

public struct GraphIncidentIndexBuildInput
{
    public Entity Edge;
    public Entity A;
    public Entity B;
    public byte EdgeAvailable;
    public byte AAvailable;
    public byte BAvailable;
}

public struct GraphIncidentIndexBuildRecord
{
    public Entity Endpoint;
    public Entity Edge;
}

[BurstCompile]
public struct GraphIncidentIndexBuildJob : IJob
{
    [ReadOnly] public NativeList<GraphIncidentIndexBuildInput> Inputs;
    public NativeList<GraphIncidentIndexBuildRecord> IncidentRecords;

    public void Execute()
    {
        for (int i = 0; i < Inputs.Length; i++)
        {
            var input = Inputs[i];

            if (input.EdgeAvailable == 0 || input.AAvailable == 0 || input.BAvailable == 0)
            {
                continue;
            }

            IncidentRecords.Add(new GraphIncidentIndexBuildRecord
            {
                Endpoint = input.A,
                Edge = input.Edge
            });
            IncidentRecords.Add(new GraphIncidentIndexBuildRecord
            {
                Endpoint = input.B,
                Edge = input.Edge
            });
        }
    }
}
