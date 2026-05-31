using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(PresentationMaterializationSystem))]
public partial class BehaviorRopePresentationBridgeSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Commit | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        var tick = ReadSimulationTick();
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<GraphEdge>(),
            ComponentType.ReadOnly<RopeEdgeTag>());
        using var edges = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < edges.Length; i++)
        {
            var edgeEntity = edges[i];

            if (!EntityLifecycle.CanUse(EntityManager, edgeEntity))
            {
                RemoveViews(edgeEntity);
                continue;
            }

            var edge = EntityManager.GetComponentData<GraphEdge>(edgeEntity);

            if (!CanProject(edge.A) || !CanProject(edge.B))
            {
                RemoveViews(edgeEntity);
                continue;
            }

            SetViews(edgeEntity, edge, tick);
        }
    }

    private bool CanProject(Entity endpoint)
    {
        return EntityLifecycle.CanUse(EntityManager, endpoint)
            && EntityManager.HasComponent<GridPosition>(endpoint);
    }

    private void SetViews(Entity edgeEntity, GraphEdge edge, uint tick)
    {
        var definition = ResolveDefinition(edgeEntity);
        var aCell = EntityManager.GetComponentData<GridPosition>(edge.A).Value;
        var bCell = EntityManager.GetComponentData<GridPosition>(edge.B).Value;
        var currentLength = math.abs(aCell.x - bCell.x) + math.abs(aCell.y - bCell.y);
        var relationView = new BehaviorPresentationRelationView
        {
            SourceEdge = edgeEntity,
            A = edge.A,
            B = edge.B,
            Tick = tick
        };
        var ropeView = new BehaviorPresentationRopeRelationView
        {
            SourceEdge = edgeEntity,
            A = edge.A,
            B = edge.B,
            DefinitionId = definition.Id,
            RestLengthCells = definition.RestLengthCells,
            MaxLengthCells = definition.MaxLengthCells,
            CurrentLengthCells = currentLength,
            VisualStyleId = definition.VisualStyleId,
            Tick = tick
        };

        if (EntityManager.HasComponent<BehaviorPresentationRelationView>(edgeEntity))
        {
            EntityManager.SetComponentData(edgeEntity, relationView);
        }
        else
        {
            EntityManager.AddComponentData(edgeEntity, relationView);
        }

        if (EntityManager.HasComponent<BehaviorPresentationRopeRelationView>(edgeEntity))
        {
            EntityManager.SetComponentData(edgeEntity, ropeView);
        }
        else
        {
            EntityManager.AddComponentData(edgeEntity, ropeView);
        }
    }

    private BehaviorRopeDefinition ResolveDefinition(Entity edgeEntity)
    {
        if (EntityManager.HasComponent<RopeEdgeDefinitionRef>(edgeEntity))
        {
            return BehaviorRopeDefinitionRegistry.Resolve(
                EntityManager.GetComponentData<RopeEdgeDefinitionRef>(edgeEntity).DefinitionId);
        }

        return BehaviorRopeDefinitionRegistry.DefaultDefinition;
    }

    private void RemoveViews(Entity edgeEntity)
    {
        if (EntityManager.Exists(edgeEntity) && EntityManager.HasComponent<BehaviorPresentationRelationView>(edgeEntity))
        {
            EntityManager.RemoveComponent<BehaviorPresentationRelationView>(edgeEntity);
        }

        if (EntityManager.Exists(edgeEntity) && EntityManager.HasComponent<BehaviorPresentationRopeRelationView>(edgeEntity))
        {
            EntityManager.RemoveComponent<BehaviorPresentationRopeRelationView>(edgeEntity);
        }
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}
