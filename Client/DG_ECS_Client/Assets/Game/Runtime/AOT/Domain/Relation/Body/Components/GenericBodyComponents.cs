using Unity.Collections;
using Unity.Entities;

public struct BodyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodySourceTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyDirtyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyMemberOwnerIndexDirtyTag<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BodyMemberOwner<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
    public byte IsAmbiguous;
}

public struct BodyAffectedSource<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Source;
}

public struct BodyAffectedEndpoint<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Endpoint;
}

public struct BodyAffectedEdge<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Edge;
}

public struct BodyAffectedBody<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
}

public struct BodyMemberOwnerAffectedBody<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Body;
}

public struct BodyMemberOwnerAffectedMember<TScope> : IBufferElementData
    where TScope : unmanaged, IComponentData
{
    public Entity Member;
}

public static class BodyAffectedSet
{
    public static Entity GetOrCreate<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        if (entities.Length > 0)
        {
            return entities[0];
        }

        var entity = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyAffectedSource<TScope>>(entity);
        entityManager.AddBuffer<BodyAffectedEndpoint<TScope>>(entity);
        entityManager.AddBuffer<BodyAffectedEdge<TScope>>(entity);
        entityManager.AddBuffer<BodyAffectedBody<TScope>>(entity);
        return entity;
    }

    public static bool HasAny<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if ((entityManager.HasBuffer<BodyAffectedSource<TScope>>(entity)
                    && entityManager.GetBuffer<BodyAffectedSource<TScope>>(entity).Length > 0)
                || (entityManager.HasBuffer<BodyAffectedEndpoint<TScope>>(entity)
                    && entityManager.GetBuffer<BodyAffectedEndpoint<TScope>>(entity).Length > 0)
                || (entityManager.HasBuffer<BodyAffectedEdge<TScope>>(entity)
                    && entityManager.GetBuffer<BodyAffectedEdge<TScope>>(entity).Length > 0)
                || (entityManager.HasBuffer<BodyAffectedBody<TScope>>(entity)
                    && entityManager.GetBuffer<BodyAffectedBody<TScope>>(entity).Length > 0))
            {
                return true;
            }
        }

        return false;
    }

    public static void Clear<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }

    public static void AddSource<TScope>(EntityManager entityManager, Entity affectedSet, Entity source)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyAffectedSource<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Source == source)
            {
                return;
            }
        }

        buffer.Add(new BodyAffectedSource<TScope> { Source = source });
    }

    public static void AddEndpoint<TScope>(EntityManager entityManager, Entity affectedSet, Entity endpoint)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyAffectedEndpoint<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Endpoint == endpoint)
            {
                return;
            }
        }

        buffer.Add(new BodyAffectedEndpoint<TScope> { Endpoint = endpoint });
    }

    public static void AddEdge<TScope>(EntityManager entityManager, Entity affectedSet, Entity edge)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyAffectedEdge<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Edge == edge)
            {
                return;
            }
        }

        buffer.Add(new BodyAffectedEdge<TScope> { Edge = edge });
    }

    public static void AddBody<TScope>(EntityManager entityManager, Entity affectedSet, Entity body)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyAffectedBody<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Body == body)
            {
                return;
            }
        }

        buffer.Add(new BodyAffectedBody<TScope> { Body = body });
    }
}

public static class BodyMemberOwnerAffectedSet
{
    public static Entity GetOrCreate<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        if (entities.Length > 0)
        {
            return entities[0];
        }

        var entity = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyMemberOwnerAffectedBody<TScope>>(entity);
        entityManager.AddBuffer<BodyMemberOwnerAffectedMember<TScope>>(entity);
        return entity;
    }

    public static bool HasAny<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if ((entityManager.HasBuffer<BodyMemberOwnerAffectedBody<TScope>>(entity)
                    && entityManager.GetBuffer<BodyMemberOwnerAffectedBody<TScope>>(entity).Length > 0)
                || (entityManager.HasBuffer<BodyMemberOwnerAffectedMember<TScope>>(entity)
                    && entityManager.GetBuffer<BodyMemberOwnerAffectedMember<TScope>>(entity).Length > 0))
            {
                return true;
            }
        }

        return false;
    }

    public static void Clear<TScope>(EntityManager entityManager, EntityQuery query)
        where TScope : unmanaged, IComponentData
    {
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            entityManager.DestroyEntity(entities[i]);
        }
    }

    public static void AddBody<TScope>(EntityManager entityManager, Entity affectedSet, Entity body)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyMemberOwnerAffectedBody<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Body == body)
            {
                return;
            }
        }

        buffer.Add(new BodyMemberOwnerAffectedBody<TScope> { Body = body });
    }

    public static void AddMember<TScope>(EntityManager entityManager, Entity affectedSet, Entity member)
        where TScope : unmanaged, IComponentData
    {
        var buffer = entityManager.GetBuffer<BodyMemberOwnerAffectedMember<TScope>>(affectedSet);

        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i].Member == member)
            {
                return;
            }
        }

        buffer.Add(new BodyMemberOwnerAffectedMember<TScope> { Member = member });
    }
}
