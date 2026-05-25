using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickDomainSystemGroup))]
public partial class TreeLifecycleSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        ProcessDetachRequests();
        ProcessAttachRequests();
        ProcessMoveSubtreeRequests();
        ProcessDestroySubtreeRequests();
    }

    private void ProcessAttachRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TreeAttachRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<TreeAttachRequest>(requestEntity);

            if (IsValidAttach(request.Parent, request.Child))
            {
                AttachChild(request.Parent, request.Child);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessDetachRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TreeDetachRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<TreeDetachRequest>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Child))
            {
                DetachChild(request.Child, true);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessMoveSubtreeRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TreeMoveSubtreeRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<TreeMoveSubtreeRequest>(requestEntity);

            if (IsValidAttach(request.NewParent, request.Child))
            {
                DetachChild(request.Child, true);
                AttachChild(request.NewParent, request.Child);
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

    private void ProcessDestroySubtreeRequests()
    {
        var query = EntityManager.CreateEntityQuery(typeof(TreeDestroySubtreeRequest));
        var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var requestEntity = entities[i];
            var request = EntityManager.GetComponentData<TreeDestroySubtreeRequest>(requestEntity);

            if (EntityLifecycle.CanUse(EntityManager, request.Root))
            {
                TransientEventWriter.Create(EntityManager, new TreeSubtreeDestroyingEvent
                {
                    Root = request.Root
                });
            }

            EntityManager.DestroyEntity(requestEntity);
        }

        entities.Dispose();
    }

#region Guards

    private bool IsValidAttach(Entity parent, Entity child)
    {
        if (!EntityLifecycle.CanUse(EntityManager, parent)
            || !EntityLifecycle.CanUse(EntityManager, child))
        {
            return false;
        }

        if (parent == child)
        {
            return false;
        }

        return !WouldCreateCycle(parent, child);
    }

    private bool WouldCreateCycle(Entity parent, Entity child)
    {
        var current = parent;

        while (current != Entity.Null)
        {
            if (current == child)
            {
                return true;
            }

            if (!EntityManager.HasComponent<TreeChild>(current))
            {
                return false;
            }

            current = EntityManager.GetComponentData<TreeChild>(current).Parent;
        }

        return false;
    }

#endregion

    private void AttachChild(Entity parent, Entity child)
    {
        var oldParent = GetParent(child);

        if (oldParent != Entity.Null)
        {
            DetachChild(child, false);
        }

        EnsureComponent(parent, new TreeTag());
        EnsureComponent(child, new TreeTag());

        var oldFirstChild = Entity.Null;

        if (EntityManager.HasComponent<TreeFirstChild>(parent))
        {
            oldFirstChild = EntityManager.GetComponentData<TreeFirstChild>(parent).Value;
            EntityManager.SetComponentData(parent, new TreeFirstChild { Value = child });
        }
        else
        {
            EntityManager.AddComponentData(parent, new TreeFirstChild { Value = child });
        }

        if (EntityManager.HasComponent<TreeChild>(child))
        {
            EntityManager.SetComponentData(child, new TreeChild
            {
                Parent = parent,
                NextSibling = oldFirstChild
            });
        }
        else
        {
            EntityManager.AddComponentData(child, new TreeChild
            {
                Parent = parent,
                NextSibling = oldFirstChild
            });
        }

        MarkDirtyUpward(parent);

        TransientEventWriter.Create(EntityManager, new TreeAttachedEvent
        {
            Parent = parent,
            Child = child
        });
    }

    private void DetachChild(Entity child, bool emitEvent)
    {
        if (!EntityManager.HasComponent<TreeChild>(child))
        {
            return;
        }

        var childLink = EntityManager.GetComponentData<TreeChild>(child);
        var parent = childLink.Parent;

        if (parent == Entity.Null || !EntityManager.Exists(parent))
        {
            EntityManager.RemoveComponent<TreeChild>(child);
            MarkDirty(child);
            return;
        }

        RemoveChildFromParentChain(parent, child);
        EntityManager.RemoveComponent<TreeChild>(child);

        MarkDirtyUpward(parent);

        if (emitEvent)
        {
            TransientEventWriter.Create(EntityManager, new TreeDetachedEvent
            {
                OldParent = parent,
                Child = child
            });
        }
    }

    private void RemoveChildFromParentChain(Entity parent, Entity child)
    {
        if (!EntityManager.HasComponent<TreeFirstChild>(parent))
        {
            return;
        }

        var first = EntityManager.GetComponentData<TreeFirstChild>(parent).Value;

        if (first == child)
        {
            var next = EntityManager.HasComponent<TreeChild>(child)
                ? EntityManager.GetComponentData<TreeChild>(child).NextSibling
                : Entity.Null;

            if (next == Entity.Null)
            {
                EntityManager.RemoveComponent<TreeFirstChild>(parent);
            }
            else
            {
                EntityManager.SetComponentData(parent, new TreeFirstChild { Value = next });
            }

            return;
        }

        var previous = first;

        while (previous != Entity.Null && EntityManager.Exists(previous))
        {
            if (!EntityManager.HasComponent<TreeChild>(previous))
            {
                return;
            }

            var previousLink = EntityManager.GetComponentData<TreeChild>(previous);

            if (previousLink.NextSibling == child)
            {
                var next = EntityManager.HasComponent<TreeChild>(child)
                    ? EntityManager.GetComponentData<TreeChild>(child).NextSibling
                    : Entity.Null;

                previousLink.NextSibling = next;
                EntityManager.SetComponentData(previous, previousLink);
                return;
            }

            previous = previousLink.NextSibling;
        }
    }

    private Entity GetParent(Entity child)
    {
        if (!EntityManager.Exists(child) || !EntityManager.HasComponent<TreeChild>(child))
        {
            return Entity.Null;
        }

        return EntityManager.GetComponentData<TreeChild>(child).Parent;
    }

    private void MarkDirty(Entity entity)
    {
        if (entity == Entity.Null || !EntityManager.Exists(entity))
        {
            return;
        }

        if (!EntityManager.HasComponent<TreeDirtyTag>(entity))
        {
            EntityManager.AddComponentData(entity, new TreeDirtyTag());
        }
    }

    private void MarkDirtyUpward(Entity entity)
    {
        var current = entity;

        while (current != Entity.Null && EntityManager.Exists(current))
        {
            MarkDirty(current);

            if (!EntityManager.HasComponent<TreeChild>(current))
            {
                return;
            }

            current = EntityManager.GetComponentData<TreeChild>(current).Parent;
        }
    }

    private void EnsureComponent<T>(Entity entity, T component) where T : unmanaged, IComponentData
    {
        if (!EntityManager.HasComponent<T>(entity))
        {
            EntityManager.AddComponentData(entity, component);
        }
    }
}
