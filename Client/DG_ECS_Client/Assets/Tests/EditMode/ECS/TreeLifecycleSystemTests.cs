using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;

public sealed class TreeLifecycleSystemTests
{
    private World world;
    private EntityManager entityManager;
    private TreeLifecycleSystem system;

    [SetUp]
    public void SetUp()
    {
        world = new World("TreeLifecycleSystemTests");
        entityManager = world.EntityManager;
        system = world.CreateSystemManaged<TreeLifecycleSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void AttachRequest_LinksChildToParentAndEmitsEvent()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        CreateAttachRequest(parent, child);

        UpdateTick();

        Assert.That(entityManager.HasComponent<TreeTag>(parent), Is.True);
        Assert.That(entityManager.HasComponent<TreeTag>(child), Is.True);
        Assert.That(entityManager.GetComponentData<TreeFirstChild>(parent).Value, Is.EqualTo(child));

        var childLink = entityManager.GetComponentData<TreeChild>(child);
        Assert.That(childLink.Parent, Is.EqualTo(parent));
        Assert.That(childLink.NextSibling, Is.EqualTo(Entity.Null));
        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(0));
        Assert.That(Count<TreeAttachedEvent>(), Is.EqualTo(1));
    }

    [Test]
    public void DetachRequest_RemovesMiddleChildAndRepairsSiblingChain()
    {
        var parent = entityManager.CreateEntity();
        var first = entityManager.CreateEntity();
        var middle = entityManager.CreateEntity();
        var last = entityManager.CreateEntity();

        CreateAttachRequest(parent, last);
        UpdateTick();
        CreateAttachRequest(parent, middle);
        UpdateTick();
        CreateAttachRequest(parent, first);
        UpdateTick();

        CreateDetachRequest(middle);
        UpdateTick();

        Assert.That(entityManager.GetComponentData<TreeFirstChild>(parent).Value, Is.EqualTo(first));
        Assert.That(entityManager.GetComponentData<TreeChild>(first).NextSibling, Is.EqualTo(last));
        Assert.That(entityManager.GetComponentData<TreeChild>(last).NextSibling, Is.EqualTo(Entity.Null));
        Assert.That(entityManager.HasComponent<TreeChild>(middle), Is.False);
        Assert.That(Count<TreeDetachRequest>(), Is.EqualTo(0));
        Assert.That(Count<TreeDetachedEvent>(), Is.EqualTo(1));
    }

    [Test]
    public void MoveSubtreeRequest_ReparentsChildWithoutChangingDescendants()
    {
        var oldParent = entityManager.CreateEntity();
        var newParent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        var grandChild = entityManager.CreateEntity();

        CreateAttachRequest(oldParent, child);
        UpdateTick();
        CreateAttachRequest(child, grandChild);
        UpdateTick();

        CreateMoveSubtreeRequest(newParent, child);
        UpdateTick();

        Assert.That(entityManager.HasComponent<TreeFirstChild>(oldParent), Is.False);
        Assert.That(entityManager.GetComponentData<TreeFirstChild>(newParent).Value, Is.EqualTo(child));
        Assert.That(entityManager.GetComponentData<TreeChild>(child).Parent, Is.EqualTo(newParent));
        Assert.That(entityManager.GetComponentData<TreeChild>(grandChild).Parent, Is.EqualTo(child));
        Assert.That(Count<TreeMoveSubtreeRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void AttachRequest_MarksParentAncestorsDirty()
    {
        var root = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();

        CreateAttachRequest(root, parent);
        UpdateTick();
        ClearDirtyTags();

        CreateAttachRequest(parent, child);
        UpdateTick();

        AssertDirty(root);
        AssertDirty(parent);
        AssertNotDirty(child);
    }

    [Test]
    public void DetachRequest_MarksOldParentAncestorsDirty()
    {
        var root = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();

        CreateAttachRequest(root, parent);
        UpdateTick();
        CreateAttachRequest(parent, child);
        UpdateTick();
        ClearDirtyTags();

        CreateDetachRequest(child);
        UpdateTick();

        AssertDirty(root);
        AssertDirty(parent);
        AssertNotDirty(child);
    }

    [Test]
    public void MoveSubtreeRequest_MarksOldAndNewParentAncestorsDirty()
    {
        var oldRoot = entityManager.CreateEntity();
        var oldParent = entityManager.CreateEntity();
        var newRoot = entityManager.CreateEntity();
        var newParent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();

        CreateAttachRequest(oldRoot, oldParent);
        UpdateTick();
        CreateAttachRequest(oldParent, child);
        UpdateTick();
        CreateAttachRequest(newRoot, newParent);
        UpdateTick();
        ClearDirtyTags();

        CreateMoveSubtreeRequest(newParent, child);
        UpdateTick();

        AssertDirty(oldRoot);
        AssertDirty(oldParent);
        AssertDirty(newRoot);
        AssertDirty(newParent);
        AssertNotDirty(child);
    }

    [Test]
    public void AttachRequest_RejectsAncestorCycleAndConsumesRequest()
    {
        var root = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        var grandChild = entityManager.CreateEntity();

        CreateAttachRequest(root, child);
        UpdateTick();
        CreateAttachRequest(child, grandChild);
        UpdateTick();

        CreateAttachRequest(grandChild, root);
        UpdateTick();

        Assert.That(entityManager.GetComponentData<TreeChild>(child).Parent, Is.EqualTo(root));
        Assert.That(entityManager.GetComponentData<TreeChild>(grandChild).Parent, Is.EqualTo(child));
        Assert.That(entityManager.HasComponent<TreeChild>(root), Is.False);
        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void AttachRequest_ConsumesPendingTargetWithoutLinking()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        AddPendingDestroy(parent);

        CreateAttachRequest(parent, child);
        UpdateTick();

        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.False);
        Assert.That(Count<TreeAttachedEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void DetachRequest_ConsumesPendingChildWithoutDetaching()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        CreateAttachRequest(parent, child);
        UpdateTick();
        AddPendingDestroy(child);

        CreateDetachRequest(child);
        UpdateTick();

        Assert.That(Count<TreeDetachRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.True);
        Assert.That(entityManager.GetComponentData<TreeChild>(child).Parent, Is.EqualTo(parent));
    }

    [Test]
    public void MoveSubtreeRequest_ConsumesPendingTargetWithoutMoving()
    {
        var oldParent = entityManager.CreateEntity();
        var newParent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        CreateAttachRequest(oldParent, child);
        UpdateTick();
        AddPendingDestroy(newParent);

        CreateMoveSubtreeRequest(newParent, child);
        UpdateTick();

        Assert.That(Count<TreeMoveSubtreeRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<TreeChild>(child).Parent, Is.EqualTo(oldParent));
        Assert.That(entityManager.HasComponent<TreeFirstChild>(newParent), Is.False);
    }

    [Test]
    public void DestroySubtreeRequest_ConsumesPendingRootWithoutEvent()
    {
        var root = entityManager.CreateEntity();
        AddPendingDestroy(root);

        CreateDestroySubtreeRequest(root);
        UpdateTick();

        Assert.That(Count<TreeDestroySubtreeRequest>(), Is.EqualTo(0));
        Assert.That(Count<TreeSubtreeDestroyingEvent>(), Is.EqualTo(0));
    }

    [Test]
    public void AttachRequest_DefaultCleanupTickDoesNotConsumeRequest()
    {
        var parent = entityManager.CreateEntity();
        var child = entityManager.CreateEntity();
        CreateAttachRequest(parent, child);

        system.Update();

        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.False);

        UpdateTick(TickPipelineFlags.Cleanup);

        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<TreeChild>(child), Is.False);

        UpdateTick();

        Assert.That(Count<TreeAttachRequest>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<TreeChild>(child).Parent, Is.EqualTo(parent));
    }

    private void CreateAttachRequest(Entity parent, Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeAttachRequest
        {
            Parent = parent,
            Child = child
        });
    }

    private void CreateDestroySubtreeRequest(Entity root)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeDestroySubtreeRequest
        {
            Root = root
        });
    }

    private void AddPendingDestroy(Entity entity)
    {
        entityManager.AddComponentData(entity, new PendingDestroy());
    }

    private void CreateDetachRequest(Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeDetachRequest
        {
            Child = child
        });
    }

    private void CreateMoveSubtreeRequest(Entity newParent, Entity child)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new TreeMoveSubtreeRequest
        {
            NewParent = newParent,
            Child = child
        });
    }

    private void UpdateTick(TickPipelineFlags flags = TickPipelineFlags.ActiveGameplay)
    {
        var tickEvent = entityManager.CreateEntity();
        entityManager.AddComponentData(tickEvent, new TransientEventTag());
        entityManager.AddComponentData(tickEvent, new TickPipelineEvent
        {
            Flags = flags
        });

        system.Update();

        entityManager.DestroyEntity(tickEvent);
    }

    private void AssertDirty(Entity entity)
    {
        Assert.That(entityManager.HasComponent<TreeDirtyTag>(entity), Is.True);
    }

    private void AssertNotDirty(Entity entity)
    {
        Assert.That(entityManager.HasComponent<TreeDirtyTag>(entity), Is.False);
    }

    private void ClearDirtyTags()
    {
        using var query = entityManager.CreateEntityQuery(typeof(TreeDirtyTag));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.RemoveComponent<TreeDirtyTag>(entities[i]);
        }
    }

    private int Count<T>() where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }
}
