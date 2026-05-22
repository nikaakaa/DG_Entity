using Unity.Entities;

public sealed class PresentationPrefabCatalogBaker : Baker<PresentationPrefabCatalogAuthoring>
{
    public override void Bake(PresentationPrefabCatalogAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new PresentationPrefabCatalog
        {
            NodePrefab = authoring.NodePresentationPrefab == null
                ? Entity.Null
                : GetEntity(authoring.NodePresentationPrefab, TransformUsageFlags.Dynamic),
            RelationPrefab = authoring.RelationPresentationPrefab == null
                ? Entity.Null
                : GetEntity(authoring.RelationPresentationPrefab, TransformUsageFlags.Dynamic)
        });
    }
}
