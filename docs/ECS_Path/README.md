# ECS 学习路径

## 当前已经建立的地基

现在的 HelloWorld 不是为了做功能，而是为了把 ECS 的主链路跑通：

```text
Authoring
  ↓
Baker
  ↓
IComponentData
  ↓
SubScene Baking
  ↓
.entities 序列化数据
  ↓
SceneSystem / SceneSectionStreamingSystem
  ↓
运行时 World 里的 Entity
  ↓
SystemAPI.Query
```

这条链路的核心结论：

```text
Authoring 是编辑器输入。
Baker 是 Baking 阶段的数据转换器。
IComponentData 是运行时 ECS 数据。
SubScene 是创作数据入口和运行时加载引用。
.entities 是 Baking 后的二进制 Entity 数据。
System 是运行时消费 ECS 数据的逻辑。
```

## 文件职责

当前 HelloWorld 地基应该保持这个分层：

```text
Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Authoring/HelloWorldAuthoring.cs
  编辑器配置，给 Inspector 填数据。

Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Bakers/HelloWorldBaker.cs
  把 Authoring 转换成 ECS Component。

Assets/Game/Runtime/AOT/Domain/Learning/Components/HelloWorldComponent.cs
  运行时 Entity 上的数据。

Assets/Game/Runtime/AOT/Domain/Learning/Systems/HelloWorldSystem.cs
  查询 HelloWorldComponent 并执行运行时逻辑。

Assets/Scenes/Sandbox/SubScene/SubScene.unity
  放 Authoring GameObject，触发 SubScene Baking。
```

## Baker 的准确理解

`Baker` 不在游戏运行时负责创建场景 Entity。它在 Baking 阶段执行。

示例：

```csharp
public sealed class HelloWorldBaker : Baker<HelloWorldAuthoring>
{
    public override void Bake(HelloWorldAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new HelloWorldComponent
        {
            Value = authoring.Message
        });
    }
}
```

逐句含义：

```text
Baker<HelloWorldAuthoring>
  这个 Baker 处理挂了 HelloWorldAuthoring 的 GameObject。

Bake(HelloWorldAuthoring authoring)
  Baking 阶段的转换入口，authoring 是 Inspector 里的创作数据。

GetEntity(TransformUsageFlags.None)
  拿到当前 Authoring GameObject 对应的主 Entity。
  None 表示这个 Entity 不需要 Transform 运行时组件。

AddComponent(entity, ...)
  给这个 Entity 写入运行时 ECS 数据。
```

`GetEntity` 不是运行时 `EntityManager.CreateEntity()`。它是向 Baking 系统要当前 GameObject 对应的 Entity。

## Baking 数据存在哪里

不是存进 `.unity` 或 `.scene`，核心输出是 `.entities`。

源码里的扩展名规则：

```text
EntitiesBinary  -> .entities
EntitiesHeader  -> .entityheader
ObjectReferences -> .asset
```

文件名大概是：

```text
<SubSceneGUID>.entityheader
<SubSceneGUID>.0.entities
<SubSceneGUID>.0.asset
```

编辑器里这些文件由 Unity Asset Pipeline 管理，通常在 `Library/Artifacts` 这类缓存目录下。

Player 构建时会整理到：

```text
StreamingAssets/EntityScenes/<SubSceneGUID>.entityheader
StreamingAssets/EntityScenes/<SubSceneGUID>.0.entities
```

不要手动编辑这些文件，也不要提交 `Library`。

## 运行时谁创建 Entity

标准 SubScene 链路里，运行时不是 Baker 创建 Entity。

运行时流程是：

```text
主场景加载
  ↓
SubScene AutoLoad
  ↓
SceneSystem.LoadSceneAsync
  ↓
ResolveSceneReferenceSystem 解析 Entity Scene 文件
  ↓
SceneSectionStreamingSystem 启动加载
  ↓
AsyncLoadSceneOperation 读取 .entities
  ↓
SerializeUtility.DeserializeWorldInternal
  ↓
MoveEntities 到运行时 World
  ↓
EntityManager 里出现 Entity + Component
```

所以可以这样记：

```text
Baker = 离线加工器
.entities = 加工后的数据包
SceneSystem = 运行时加载器
EntityManager = 运行时数据落地容器
```

## 和运行时 CreateEntity 的区别

SubScene + Baker：

```text
提前烘焙
跟随 SubScene
可缓存
适合关卡、地图、场景单位、静态配置
Authoring 改动会触发重新 Baking
运行时加载 .entities，不执行 Baker 逻辑
```

运行时 `EntityManager.CreateEntity`：

```text
运行时现场创建
不来自 SubScene
不进入 Baking 缓存
适合子弹、临时对象、刷怪、动态掉落、运行时生成内容
```

## 当前必须守住的边界

```text
Authoring 不写运行时玩法逻辑。
Baker 不写运行时玩法逻辑。
Component 不直接放托管引用和复杂 Unity 对象。
System 不直接找 MonoBehaviour。
结构变化不要随便写在 Query 遍历中，后续用 EntityCommandBuffer。
```

## 下一步学习顺序

不要马上跳 Job、Burst、Chunk、Aspect。

下一步按这个顺序：

```text
1. System 生命周期
2. SystemAPI.Query
3. RefRO / RefRW
4. EntityManager
5. EntityCommandBuffer
6. SpawnRequest → SpawnSystem → ECB 创建 Entity
7. SystemGroup 和执行顺序
8. DynamicBuffer
9. BlobAsset
10. Job / Burst / Chunk / Aspect
```

下一个最小练习：

```text
做一个 SpawnRequestAuthoring。
Baker 生成 SpawnRequest。
SpawnSystem 读 SpawnRequest。
用 EntityCommandBuffer 在运行时创建一个 Entity。
然后销毁 SpawnRequest。
```

这个练习能把 Baker 创建静态数据和运行时动态创建 Entity 的区别打穿。
