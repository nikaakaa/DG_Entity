## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只做目录重构和文档同步，不改变 ECS 行为语义。
- [x] 0.3 确认不新增 EventBus、请求入口、Resolver、Commit、Presentation proxy 或热更事实写入路径。
- [x] 0.4 确认不修改 TickPipeline、EntityLifecycle、Behavior Resolver / Arbitration / Commit 的职责边界。
- [x] 0.5 确认是否在本 change 中移动 `DG_ECS_Client.ECS.asmdef` 到 `Runtime/AOT` 根目录。
- [x] 0.6 确认是否在本 change 中处理 `Runtime` / `RunTime` 大小写不一致。

## 1. 现状盘点

- [x] 1.1 列出 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS` 下所有 `.cs` 文件。
- [x] 1.2 列出 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS` 下所有 `.asmdef` 文件。
- [x] 1.3 列出 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS` 下所有 `.meta` 文件数量。
- [x] 1.4 按 `Infrastructure`、`Domain`、`Service`、`Presentation` 标注每个代码文件的目标层。
- [x] 1.5 按模块标注每个代码文件的目标模块，例如 `Tick`、`Grid`、`Relation/Tree`、`Behavior/Runtime`、`Presentation/PrefabCatalog`。
- [x] 1.6 检查现有测试中是否硬编码 `Runtime/AOT/ECS` 路径。
- [x] 1.7 检查 Path / Goal 文档中所有 `Runtime/AOT/ECS` 和 `RunTime/AOT/ECS` 路径引用。
- [x] 1.8 检查活跃 OpenSpec changes 中是否引用旧目录路径。

## 2. 目标目录准备

- [x] 2.1 创建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure`。
- [x] 2.2 创建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain`。
- [x] 2.3 创建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service`。
- [x] 2.4 创建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation`。
- [x] 2.5 为 Infrastructure 创建 `Tick`、`Event`、`Destroy` 模块目录。
- [x] 2.6 为 Domain 创建 `Core`、`Grid`、`Relation` 模块目录。
- [x] 2.7 为 Service 创建 `Behavior` 模块目录。
- [x] 2.8 为 Presentation 创建 `PrefabCatalog`、`Materialization` 模块目录。
- [x] 2.9 在模块内部创建需要的 `Components`、`Systems`、`Authoring`、`Bakers` 目录。

## 3. Infrastructure 迁移

- [x] 3.1 移动 Tick components 到 `Runtime/AOT/Infrastructure/Tick/Components`。
- [x] 3.2 移动 Tick systems 到 `Runtime/AOT/Infrastructure/Tick/Systems`。
- [x] 3.3 移动 Event components 到 `Runtime/AOT/Infrastructure/Event/Components`。
- [x] 3.4 移动 Event systems / helpers 到 `Runtime/AOT/Infrastructure/Event/Systems`。
- [x] 3.5 移动 Destroy components 到 `Runtime/AOT/Infrastructure/Destroy/Components`。
- [x] 3.6 移动 Destroy systems / helpers 到 `Runtime/AOT/Infrastructure/Destroy/Systems`。
- [x] 3.7 确认移动后 Tick / Event / Destroy 命名空间和类型名不变。

## 4. Domain 迁移

- [x] 4.1 移动 Core components 到 `Runtime/AOT/Domain/Core/Components`。
- [x] 4.2 移动 Ability components 到 `Runtime/AOT/Domain/Ability/Components`，如该模块仍为当前有效领域模块。
- [x] 4.3 移动 Grid components 到 `Runtime/AOT/Domain/Grid/Components`。
- [x] 4.4 移动 Grid systems 到 `Runtime/AOT/Domain/Grid/Systems`。
- [x] 4.5 移动 Relation Tree components 到 `Runtime/AOT/Domain/Relation/Tree/Components`。
- [x] 4.6 移动 Relation Tree systems 到 `Runtime/AOT/Domain/Relation/Tree/Systems`。
- [x] 4.7 移动 Relation Graph components 到 `Runtime/AOT/Domain/Relation/Graph/Components`。
- [x] 4.8 移动 Relation Graph systems 到 `Runtime/AOT/Domain/Relation/Graph/Systems`。
- [x] 4.9 移动 Relation Body components 到 `Runtime/AOT/Domain/Relation/Body/Components`。
- [x] 4.10 移动 Relation Body systems 到 `Runtime/AOT/Domain/Relation/Body/Systems`。
- [x] 4.11 移动 Relation Protocol components 到 `Runtime/AOT/Domain/Relation/Protocol/Components`。
- [x] 4.12 移动 Relation Protocol systems 到 `Runtime/AOT/Domain/Relation/Protocol/Systems`。
- [x] 4.13 确认移动后 Domain 命名空间、组件 shape 和系统顺序不变。

## 5. Service 迁移

- [x] 5.1 移动 Behavior Runtime components 到 `Runtime/AOT/Service/Behavior/Runtime/*/Components`。
- [x] 5.2 移动 Behavior Runtime systems 到 `Runtime/AOT/Service/Behavior/Runtime/*/Systems`。
- [x] 5.3 移动 Behavior Request components 到 `Runtime/AOT/Service/Behavior/Request/*/Components`。
- [x] 5.4 移动 Behavior Request systems 到 `Runtime/AOT/Service/Behavior/Request/*/Systems`。
- [x] 5.5 移动 Behavior Resolver components 到 `Runtime/AOT/Service/Behavior/Resolver/Components`。
- [x] 5.6 移动 Behavior Resolver systems / helper structs 到 `Runtime/AOT/Service/Behavior/Resolver/Systems`。
- [x] 5.7 移动 Behavior Arbitration components 到 `Runtime/AOT/Service/Behavior/Arbitration/Components`。
- [x] 5.8 移动 Behavior Arbitration systems 到 `Runtime/AOT/Service/Behavior/Arbitration/Systems`。
- [x] 5.9 移动 Behavior Commit components 到 `Runtime/AOT/Service/Behavior/Commit/Components`。
- [x] 5.10 移动 Behavior Commit systems 到 `Runtime/AOT/Service/Behavior/Commit/Systems`。
- [x] 5.11 移动 Behavior Policy components 到 `Runtime/AOT/Service/Behavior/Policy/Components`。
- [x] 5.12 移动 Behavior Policy systems 到 `Runtime/AOT/Service/Behavior/Policy/Systems`。
- [x] 5.13 确认移动后 Behavior Service 不改变 Runtime / Resolver / Arbitration / Commit 责任边界。

## 6. Presentation 迁移

- [x] 6.1 移动 Presentation runtime components 到 `Runtime/AOT/Presentation/Materialization/Components`。
- [x] 6.2 移动 Presentation materialization systems 到 `Runtime/AOT/Presentation/Materialization/Systems`。
- [x] 6.3 移动 Presentation authoring 到 `Runtime/AOT/Presentation/PrefabCatalog/Authoring`。
- [x] 6.4 移动 Presentation bakers 到 `Runtime/AOT/Presentation/PrefabCatalog/Bakers`。
- [x] 6.5 确认 Presentation 仍然只读 Domain / Service 事实和 cue，不写 Domain 权威事实。

## 7. 程序集和 Unity 引用

- [x] 7.1 根据前置确认移动或保留 `DG_ECS_Client.ECS.asmdef`。
- [x] 7.2 确认 `DG_ECS_Client.ECS` 程序集 name 不变。
- [x] 7.3 确认 asmdef references 仍包含 `Unity.Collections`、`Unity.Entities`、`Unity.Entities.Hybrid`、`Unity.Mathematics`、`Unity.Transforms`。
- [x] 7.4 确认 EditMode 测试 asmdef 对 `DG_ECS_Client.ECS` 的引用不变。
- [x] 7.5 检查所有移动文件的 `.meta` 被一同移动且 GUID 保留。
- [x] 7.6 清理空的旧 `Runtime/AOT/ECS/{Component,System,Authoring,Baker}` 目录和对应 `.meta`，前提是 Unity 引用不再需要。

## 8. 自动测试

- [x] 8.1 运行 Infrastructure 相关 EditMode 测试。
- [x] 8.2 运行 GridSpatialIndex 相关 EditMode 测试。
- [x] 8.3 运行 Relation Tree / Graph / Body / Protocol 相关 EditMode 测试。
- [x] 8.4 运行 Behavior Runtime / Resolver / Arbitration / Commit 相关 EditMode 测试。
- [x] 8.5 运行 Presentation 相关 EditMode 测试。
- [x] 8.6 运行全量 Unity EditMode 测试。
- [x] 8.7 确认 Unity Console 没有 asmdef、SourceGen、missing script 或 namespace 编译错误。

## 9. 文档更新

- [x] 9.1 更新 `docs/Goal/README.md` 的代码目录映射。
- [x] 9.2 更新 `docs/Path/Build/ecs-assembly-reference-path.md` 的程序集路径。
- [x] 9.3 更新 Infrastructure Path 文档中的代码路径。
- [x] 9.4 更新 Domain Grid Path 文档中的代码路径。
- [x] 9.5 更新 Domain Relation Path 文档中的代码路径。
- [x] 9.6 更新 Service Behavior Path 文档中的代码路径。
- [x] 9.7 更新 Presentation Path 文档中的代码路径。
- [x] 9.8 递归检查所有被修改 Path 的 `依赖了谁` / `被谁依赖` 双向链路。
- [x] 9.9 如果新增目录布局 Path 文档，则补齐它与 Build / 各层 Path 的双向依赖。

## 10. 验证

- [x] 10.1 运行 Path dependency checker。
- [x] 10.2 运行 `openspec validate refactor-runtime-folder-by-layer --strict --no-interactive`。
- [x] 10.3 手动验证：在 Unity Project 窗口确认 AOT 顶层显示 `Infrastructure`、`Domain`、`Service`、`Presentation`，不再以 `Component` / `System` 作为主要入口。
- [x] 10.4 手动验证：打开 Sandbox 或现有测试场景，记录既有 missing script warning 是否与本次目录迁移无关，并确认本次移动的 Authoring / Baker 没有 missing script / missing baker。
- [x] 10.5 手动验证：运行一次包含 Tick、Relation、Behavior、Presentation 的端到端调试流程，确认行为结果与目录迁移前一致。
