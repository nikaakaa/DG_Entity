#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public sealed class RuntimeDebugImGuiConsole : MonoBehaviour
{
    private const uint DebugSourceId = 9001;
    private Rect windowRect = new Rect(16f, 16f, 520f, 720f);
    private Vector2 entityScroll;
    private string searchText = "";
    private string spawnX = "0";
    private string spawnY = "0";
    private string stableIdText = "";
    private Entity selected = Entity.Null;

    public bool Visible = true;
    public int MaxEntityRows = 64;

    public static Entity CreateTickDriverRequest(EntityManager entityManager, TickPipelineFlags flags)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TickDriverRequest
        {
            Flags = flags,
            SourceId = DebugSourceId
        });
        return request;
    }

    public static Entity CreateSpawnGridEntityRequest(
        EntityManager entityManager,
        int2 gridPosition,
        ulong stableId,
        bool useProvidedStableId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugSpawnGridEntityRequest
        {
            GridPosition = gridPosition,
            StableId = stableId,
            UseProvidedStableId = useProvidedStableId ? (byte)1 : (byte)0,
            AddGridBlocker = 0,
            AddRuntimeDebugFixtureTag = 0
        });
        return request;
    }

    public static Entity CreateDestroyEntityRequest(EntityManager entityManager, Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new RuntimeDebugDestroyEntityRequest
        {
            Target = target
        });
        return request;
    }

    public static RuntimeDebugEntityInspection Inspect(EntityManager entityManager, Entity entity)
    {
        var inspection = new RuntimeDebugEntityInspection
        {
            Entity = entity,
            Exists = entityManager.Exists(entity)
        };

        if (!inspection.Exists)
        {
            return inspection;
        }

        inspection.CanUse = EntityLifecycle.CanUse(entityManager, entity);
        inspection.HasGridPosition = entityManager.HasComponent<GridPosition>(entity);
        inspection.HasGridPresence = entityManager.HasComponent<GridPresenceTag>(entity);
        inspection.HasStableEntityId = entityManager.HasComponent<StableEntityId>(entity);
        inspection.HasBehaviorPresentationNodeView = entityManager.HasComponent<BehaviorPresentationNodeView>(entity);

        if (inspection.HasGridPosition)
        {
            inspection.GridPosition = entityManager.GetComponentData<GridPosition>(entity).Value;
        }

        if (inspection.HasStableEntityId)
        {
            inspection.StableId = entityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        if (inspection.HasBehaviorPresentationNodeView)
        {
            inspection.NodeView = entityManager.GetComponentData<BehaviorPresentationNodeView>(entity);
        }

        TryFindNodePresentation(entityManager, entity, out inspection.PresentationEntity, out inspection.NodeState);
        inspection.HasPresentationNodeState = inspection.PresentationEntity != Entity.Null;
        return inspection;
    }

    private void OnGUI()
    {
        if (!Visible)
        {
            return;
        }

        windowRect = GUILayout.Window(GetInstanceID(), windowRect, DrawWindow, "DG Runtime Debug");
    }

    private void DrawWindow(int id)
    {
        var world = World.DefaultGameObjectInjectionWorld;

        if (world == null || !world.IsCreated)
        {
            GUILayout.Label("World: none");
            GUI.DragWindow();
            return;
        }

        var entityManager = world.EntityManager;
        DrawWorldHeader(world, entityManager);
        DrawTickButtons(entityManager);
        DrawSpawn(entityManager);
        DrawEntityList(entityManager);
        DrawSelected(entityManager);
        GUI.DragWindow();
    }

    private void DrawWorldHeader(World world, EntityManager entityManager)
    {
        GUILayout.Label("World: " + world.Name);
        GUILayout.Label("SimulationTick: " + ReadSimulationTick(entityManager));
    }

    private void DrawTickButtons(EntityManager entityManager)
    {
        GUILayout.Space(6f);
        GUILayout.Label("Tick");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Cleanup"))
        {
            CreateTickDriverRequest(entityManager, TickPipelineFlags.Cleanup);
        }

        if (GUILayout.Button("Active Step"))
        {
            CreateTickDriverRequest(entityManager, TickPipelineFlags.ActiveGameplay | TickPipelineFlags.AdvanceSimulation);
        }

        if (GUILayout.Button("Commit"))
        {
            CreateTickDriverRequest(entityManager, TickPipelineFlags.Commit);
        }

        GUILayout.EndHorizontal();
    }

    private void DrawSpawn(EntityManager entityManager)
    {
        GUILayout.Space(6f);
        GUILayout.Label("Spawn Grid Entity");
        GUILayout.BeginHorizontal();
        GUILayout.Label("X", GUILayout.Width(16f));
        spawnX = GUILayout.TextField(spawnX, GUILayout.Width(64f));
        GUILayout.Label("Y", GUILayout.Width(16f));
        spawnY = GUILayout.TextField(spawnY, GUILayout.Width(64f));
        GUILayout.Label("StableId", GUILayout.Width(56f));
        stableIdText = GUILayout.TextField(stableIdText, GUILayout.Width(112f));

        if (GUILayout.Button("Spawn", GUILayout.Width(72f)))
        {
            CreateSpawnRequestFromFields(entityManager);
        }

        GUILayout.EndHorizontal();
    }

    private void DrawEntityList(EntityManager entityManager)
    {
        GUILayout.Space(6f);
        GUILayout.Label("Entity List");
        searchText = GUILayout.TextField(searchText);
        entityScroll = GUILayout.BeginScrollView(entityScroll, GUILayout.Height(180f));

        using var query = entityManager.CreateEntityQuery(new EntityQueryDesc
        {
            All = Array.Empty<ComponentType>(),
            Options = EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities
        });
        using var entities = query.ToEntityArray(Allocator.Temp);

        var shown = 0;
        for (var i = 0; i < entities.Length && shown < math.max(1, MaxEntityRows); i++)
        {
            var entity = entities[i];

            if (!MatchesSearch(entityManager, entity))
            {
                continue;
            }

            if (GUILayout.Button(FormatEntityRow(entityManager, entity)))
            {
                selected = entity;
            }

            shown++;
        }

        GUILayout.EndScrollView();
    }

    private void DrawSelected(EntityManager entityManager)
    {
        GUILayout.Space(6f);
        GUILayout.Label("Selected Entity");

        if (selected == Entity.Null)
        {
            GUILayout.Label("none");
            return;
        }

        var inspection = Inspect(entityManager, selected);
        GUILayout.Label("Entity: " + FormatEntity(selected));
        GUILayout.Label("Exists: " + inspection.Exists);

        if (!inspection.Exists)
        {
            return;
        }

        GUILayout.Label("CanUse: " + inspection.CanUse);
        GUILayout.Label("StableEntityId: " + (inspection.HasStableEntityId ? inspection.StableId.ToString() : "none"));
        GUILayout.Label("GridPosition: " + (inspection.HasGridPosition ? FormatInt2(inspection.GridPosition) : "none"));
        GUILayout.Label("GridPresenceTag: " + (inspection.HasGridPresence ? "yes" : "no"));

        if (inspection.HasBehaviorPresentationNodeView)
        {
            GUILayout.Label("BehaviorPresentationNodeView: yes");
            GUILayout.Label("  Tick: " + inspection.NodeView.Tick);
            GUILayout.Label("  Body: " + FormatEntityOrNull(inspection.NodeView.Body));
            GUILayout.Label("  TreeRoot: " + FormatEntityOrNull(inspection.NodeView.TreeRoot));
        }
        else
        {
            GUILayout.Label("BehaviorPresentationNodeView: no");
        }

        if (inspection.HasPresentationNodeState)
        {
            GUILayout.Label("Presentation: " + FormatEntity(inspection.PresentationEntity));
            GUILayout.Label("PresentationNodeState.Grid: " + FormatInt2(inspection.NodeState.GridPosition));
            GUILayout.Label("PresentationNodeState.Tick: " + inspection.NodeState.Tick);
        }
        else
        {
            GUILayout.Label("Presentation: none");
        }

        if (GUILayout.Button("Request Destroy"))
        {
            CreateDestroyEntityRequest(entityManager, selected);
        }
    }

    private void CreateSpawnRequestFromFields(EntityManager entityManager)
    {
        int.TryParse(spawnX, out var x);
        int.TryParse(spawnY, out var y);
        var useProvidedStableId = ulong.TryParse(stableIdText, out var stableId);
        CreateSpawnGridEntityRequest(entityManager, new int2(x, y), stableId, useProvidedStableId);
    }

    private static bool TryFindNodePresentation(
        EntityManager entityManager,
        Entity source,
        out Entity presentation,
        out PresentationNodeState nodeState)
    {
        using var query = entityManager.CreateEntityQuery(
            ComponentType.ReadOnly<PresentationSource>(),
            ComponentType.ReadOnly<PresentationNodeState>());
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < entities.Length; i++)
        {
            var candidate = entities[i];
            var presentationSource = entityManager.GetComponentData<PresentationSource>(candidate);

            if (presentationSource.Source != source)
            {
                continue;
            }

            presentation = candidate;
            nodeState = entityManager.GetComponentData<PresentationNodeState>(candidate);
            return true;
        }

        presentation = Entity.Null;
        nodeState = default;
        return false;
    }

    private bool MatchesSearch(EntityManager entityManager, Entity entity)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return true;
        }

        var search = searchText.Trim();

        if (FormatEntity(entity).Contains(search))
        {
            return true;
        }

        if (entityManager.HasComponent<StableEntityId>(entity))
        {
            return entityManager.GetComponentData<StableEntityId>(entity).Value.ToString().Contains(search);
        }

        return false;
    }

    private static string FormatEntityRow(EntityManager entityManager, Entity entity)
    {
        var row = FormatEntity(entity);

        if (entityManager.HasComponent<StableEntityId>(entity))
        {
            row += " StableId=" + entityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        if (entityManager.HasComponent<GridPosition>(entity))
        {
            row += " Grid=" + FormatInt2(entityManager.GetComponentData<GridPosition>(entity).Value);
        }

        row += EntityLifecycle.CanUse(entityManager, entity) ? " Usable" : " PendingDestroy";
        return row;
    }

    private static uint ReadSimulationTick(EntityManager entityManager)
    {
        using var query = entityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return entityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }

    private static string FormatEntity(Entity entity)
    {
        return entity.Index + ":" + entity.Version;
    }

    private static string FormatEntityOrNull(Entity entity)
    {
        return entity == Entity.Null ? "null" : FormatEntity(entity);
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + ", " + value.y + ")";
    }
}

public struct RuntimeDebugEntityInspection
{
    public Entity Entity;
    public bool Exists;
    public bool CanUse;
    public bool HasGridPosition;
    public bool HasGridPresence;
    public bool HasStableEntityId;
    public bool HasBehaviorPresentationNodeView;
    public bool HasPresentationNodeState;
    public int2 GridPosition;
    public ulong StableId;
    public BehaviorPresentationNodeView NodeView;
    public Entity PresentationEntity;
    public PresentationNodeState NodeState;
}
#endif
