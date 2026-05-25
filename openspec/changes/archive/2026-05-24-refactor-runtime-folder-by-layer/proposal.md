# Change: 按领域层重构运行时代码目录

## Why

当前 AOT 运行时代码位于 `Assets/Game/Runtime/AOT/ECS`，最上层按 `Component`、`System`、`Authoring`、`Baker` 这些 DOTS 实现形态划分。这个结构会让第一眼看到的是技术分类，而不是项目已经在 Goal / Path / OpenSpec 中确立的 `Infrastructure`、`Domain`、`Service`、`Presentation` 四层边界。

后续如果引入 HotUpdate，目录还需要先表达装载 / 编译边界，再表达领域层边界。否则容易出现 `AOT/ECS`、`HotUpdate/ECS` 或新的平行事实写入路径，削弱当前 TickPipeline、EntityLifecycle、Resolver、Commit 等边界。

## What Changes

- 新增 `runtime-folder-layout` 能力，规定运行时代码目录先按装载边界划分，再按领域层划分。
- 将 AOT 运行时代码的目标结构定义为 `Runtime/AOT/{Infrastructure,Domain,Service,Presentation}`。
- 将 `Component`、`System`、`Authoring`、`Baker` 下沉为具体模块内的实现形态目录，不再作为 AOT ECS 代码的最上层分类。
- 将现有 `Runtime/AOT/ECS/{Component,System,Authoring,Baker}` 下的代码迁移到对应领域层模块中，保持命名空间、程序集、运行行为和系统顺序不变。
- 明确 HotUpdate 只作为独立装载边界预留，当前不新增热更事实写入路径、不新增热更 ECS 系统路径、不绕过 AOT 权威提交链路。
- 更新 Goal / Path 文档中的路径规则和相关 Path 双向依赖。

## Impact

- Affected specs: `runtime-folder-layout`
- Related docs:
  - `docs/Goal/README.md`
  - `docs/Path/Build/ecs-assembly-reference-path.md`
  - `docs/Path/Infrastructure/*`
  - `docs/Path/Domain/*`
  - `docs/Path/Service/*`
  - `docs/Path/Presentation/*`
- Affected code paths:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode`
- Validation:
  - Unity EditMode tests
  - Unity Console compile / Entities SourceGen validation
  - Path dependency checker
  - OpenSpec strict validation
