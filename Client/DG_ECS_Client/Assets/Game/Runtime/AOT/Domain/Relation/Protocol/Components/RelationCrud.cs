using System;
using Unity.Entities;

public readonly struct RelationCrud
{
    private readonly EntityManager entityManager;

    public RelationCrud(EntityManager entityManager)
    {
        this.entityManager = entityManager;
    }

    public Entity Attach(Entity parent, Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeAttachRequest
        {
            Parent = parent,
            Child = child
        });
        return request;
    }

    public Entity Detach(Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeDetachRequest
        {
            Child = child
        });
        return request;
    }

    public Entity MoveSubtree(Entity newParent, Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeMoveSubtreeRequest
        {
            NewParent = newParent,
            Child = child
        });
        return request;
    }

    public Entity DestroySubtree(Entity root)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeDestroySubtreeRequest
        {
            Root = root
        });
        return request;
    }

    public RelationEdgeCreateCommand CreateEdge(Entity a, Entity b)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphCreateRequest
        {
            A = a,
            B = b
        });
        return new RelationEdgeCreateCommand(entityManager, request);
    }

    public RelationEdgeRetagCommand RetagEdge(Entity edge)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphRetagRequest
        {
            Edge = edge
        });
        return new RelationEdgeRetagCommand(entityManager, request);
    }

    public Entity DestroyEdge(Entity edge)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GraphDestroyRequest
        {
            Edge = edge
        });
        return request;
    }

    public Entity DeclareBodySource<TScope>(Entity source)
        where TScope : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedBodyScope<TScope>();

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BodySourceDeclareRequest<TScope>
        {
            Source = source
        });
        return request;
    }

    public Entity RevokeBodySource<TScope>(Entity source)
        where TScope : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedBodyScope<TScope>();

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BodySourceRevokeRequest<TScope>
        {
            Source = source
        });
        return request;
    }

    public Entity GrantBodySource<TScope>(Entity source, BodySourceGrantKey key)
        where TScope : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedBodyScope<TScope>();

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BodySourceGrantRequest<TScope>
        {
            Source = source,
            Key = key
        });
        return request;
    }

    public Entity ReleaseBodySource<TScope>(Entity source, BodySourceGrantKey key)
        where TScope : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedBodyScope<TScope>();

        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BodySourceReleaseRequest<TScope>
        {
            Source = source,
            Key = key
        });
        return request;
    }
}

public readonly struct RelationEdgeCreateCommand
{
    private readonly EntityManager entityManager;

    public Entity Request { get; }

    public RelationEdgeCreateCommand(EntityManager entityManager, Entity request)
    {
        this.entityManager = entityManager;
        Request = request;
    }

    public RelationEdgeCreateCommand WithEdgeTag<TEdgeTag>()
        where TEdgeTag : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedEdgeTag<TEdgeTag>();
        AddTag<TEdgeTag>();
        return this;
    }

    public RelationEdgeCreateCommand WithRopeDefinition(RopeDefinitionId definitionId)
    {
        var definition = new RopeEdgeDefinitionRef { DefinitionId = definitionId };

        if (entityManager.HasComponent<RopeEdgeDefinitionRef>(Request))
        {
            entityManager.SetComponentData(Request, definition);
        }
        else
        {
            entityManager.AddComponentData(Request, definition);
        }

        return this;
    }

    private void AddTag<T>()
        where T : unmanaged, IComponentData
    {
        if (!entityManager.HasComponent<T>(Request))
        {
            entityManager.AddComponentData(Request, default(T));
        }
    }
}

public readonly struct RelationEdgeRetagCommand
{
    private readonly EntityManager entityManager;

    public Entity Request { get; }

    public RelationEdgeRetagCommand(EntityManager entityManager, Entity request)
    {
        this.entityManager = entityManager;
        Request = request;
    }

    public RelationEdgeRetagCommand WithEdgeTag<TEdgeTag>()
        where TEdgeTag : unmanaged, IComponentData
    {
        RelationProtocolTypes.RequireApprovedEdgeTag<TEdgeTag>();
        AddTag<TEdgeTag>();
        return this;
    }

    public RelationEdgeRetagCommand WithRopeDefinition(RopeDefinitionId definitionId)
    {
        var definition = new RopeEdgeDefinitionRef { DefinitionId = definitionId };

        if (entityManager.HasComponent<RopeEdgeDefinitionRef>(Request))
        {
            entityManager.SetComponentData(Request, definition);
        }
        else
        {
            entityManager.AddComponentData(Request, definition);
        }

        return this;
    }

    private void AddTag<T>()
        where T : unmanaged, IComponentData
    {
        if (!entityManager.HasComponent<T>(Request))
        {
            entityManager.AddComponentData(Request, default(T));
        }
    }
}

internal static class RelationProtocolTypes
{
    public static void RequireApprovedBodyScope<TScope>()
        where TScope : unmanaged, IComponentData
    {
        var type = typeof(TScope);

        if (type == typeof(RigidBodyScopeTag) || type == typeof(HealthBodyScopeTag))
        {
            return;
        }

        throw new InvalidOperationException($"Unapproved Relation body scope: {type.Name}");
    }

    public static void RequireApprovedEdgeTag<TEdgeTag>()
        where TEdgeTag : unmanaged, IComponentData
    {
        var type = typeof(TEdgeTag);

        if (type == typeof(StructureEdgeTag)
            || type == typeof(HardEdgeTag)
            || type == typeof(HealthEdgeTag)
            || type == typeof(RopeEdgeTag)
            || type == typeof(ForcedAdjacencyConstraintEdgeTag)
            || type == typeof(CircuitEdgeTag)
            || type == typeof(ContactEdgeTag)
            || type == typeof(DeleteBoundaryEdgeTag))
        {
            return;
        }

        throw new InvalidOperationException($"Unapproved Relation edge semantic: {type.Name}");
    }
}
