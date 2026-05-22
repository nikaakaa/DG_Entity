# Baker 与 SubScene 源码链路

## 目标问题

这份文档回答三个问题：

```text
Baker 写出的数据到底去了哪里？
运行时是谁把 Entity 创建到 World 里的？
SubScene 链路和直接运行时 CreateEntity 有什么区别？
```

## Baker.GetEntity

源码位置：

```text
Client/DG_ECS_Client/Library/PackageCache/com.unity.entities@1.3.15/Unity.Entities.Hybrid/Baking/Baker.cs
```

关键逻辑：

```csharp
public Entity GetEntity(TransformUsageFlags flags)
{
    _State.Usage->PrimaryEntityFlags.Add(flags);
    return _State.PrimaryEntity;
}
```

含义：

```text
GetEntity 返回当前 Authoring GameObject 对应的主 Entity。
TransformUsageFlags 会记录这个 Entity 需要什么 Transform 能力。
```

## Baker.AddComponent

源码位置：

```text
Unity.Entities.Hybrid/Baking/Baker.cs
```

关键逻辑：

```csharp
_State.Ecb.AddComponent(entity, component);
```

含义：

```text
Baker 通过 Baking 阶段的 ECB 写组件。
它不是直接用运行时 EntityManager 改 Default World。
```

## Baking 阶段 Entity 从哪里来

源码位置：

```text
Unity.Entities.Hybrid/Baking/BakedEntityData.cs
```

关键逻辑：

```csharp
var entity = _EntityManager.CreateEntity(archetype);
```

含义：

```text
Baking 阶段确实会创建 Entity。
但这是 Baking World 里的 Entity，不是游戏运行时 World 里的 Entity。
```

GameObject 到 Entity 的映射也在这里维护：

```text
_GameObjectToEntity
```

所以 Baker 里的 `GetEntity` 本质是在拿这个映射。

## Baking 结果写成什么文件

源码位置：

```text
Unity.Scenes.Editor/EditorEntityScenes.cs
Unity.Scenes/EntityScenesPaths.cs
```

扩展名：

```csharp
case PathType.EntitiesBinary: return "entities";
case PathType.EntitiesHeader: return "entityheader";
```

文件名：

```csharp
case PathType.EntitiesBinary:
    return $"{sceneGUID}.{sectionIndex}.{extension}";
case PathType.EntitiesHeader:
    return $"{sceneGUID}.{extension}";
```

所以核心文件是：

```text
<SubSceneGUID>.0.entities
<SubSceneGUID>.entityheader
```

写入逻辑：

```csharp
SerializeUtility.SerializeWorldInternal(...)
```

含义：

```text
Baking World 会被序列化成 Entity Scene 二进制文件。
```

## 编辑器和 Player 的存储位置

编辑器中：

```text
AssetImportContext.GetOutputArtifactFilePath(...)
```

实际由 Unity Asset Pipeline 管理，通常在 `Library` 下的 artifact 缓存里。

Player 构建中：

```text
StreamingAssets/EntityScenes/
```

相关源码常量：

```csharp
internal const string k_EntitySceneSubDir = "EntityScenes";
```

## 运行时加载链路

入口：

```text
Unity.Scenes/SubScene.cs
```

关键逻辑：

```csharp
SceneSystem.LoadSceneAsync(world.Unmanaged, _SceneGUID, loadParams);
```

然后进入：

```text
Unity.Scenes/SceneSystem.cs
```

关键逻辑：

```csharp
LoadEntitySceneAsync(...)
```

真正反序列化：

```text
Unity.Scenes/AsyncLoadSceneOperation.cs
```

关键逻辑：

```csharp
SerializeUtility.DeserializeWorldInternal(...)
```

加载完成后：

```text
Unity.Scenes/SceneSectionStreamingSystem.cs
```

关键逻辑：

```csharp
MoveEntities(streamingManager, sectionEntity, ref prefabRoot)
```

最终效果：

```text
.entities 文件里的 Entity 数据进入运行时 World。
```

## 一句话总链路

```text
SubScene.unity 保存 Authoring 创作数据。
Baker 在 Baking World 里生成 Entity 和 Component。
EditorEntityScenes 把 Baking World 序列化成 .entities。
运行时 SubScene 触发 SceneSystem。
SceneSectionStreamingSystem 读取并反序列化 .entities。
EntityManager 最终持有运行时 Entity。
```

## 和运行时 CreateEntity 的根本区别

```text
Baker/SubScene:
  数据提前准备，运行时加载二进制 Entity Scene。

EntityManager.CreateEntity:
  运行时现场创建 Entity，不依赖 SubScene，不走 Baking 缓存。
```

架构选择：

```text
场景内容、地图、预配置单位 → Baker/SubScene
子弹、刷怪、临时效果、运行时掉落 → CreateEntity/ECB
```
