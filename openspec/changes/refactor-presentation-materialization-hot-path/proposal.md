# Change: Refactor Presentation Materialization Hot Path

## Why

当前 `PresentationMaterializationSystem` 在每个 presentation view 上重复创建 query 并全量扫描已有 presentation entity，用 `PresentationSource` 匹配 source。屏幕内约 200 个 tile、屏幕外约 1k 个逻辑 tile 时，这条路径会接近 `view count * presentation count`，已在 profiler 中暴露为约 12ms 的主线程热点。

这不是运行时材质复制问题：现有运行时 materialization 没有为每个 entity 复制 `Material`。问题在于表现层 materialization 查找方式没有按 1k+ presentation view 规模设计。

## What Changes

- 将 `PresentationMaterializationSystem` 的 source 到 presentation 匹配改为单次更新内的临时索引，避免每个 view 反复全量扫描。
- node、relation、body debug presentation 的物化仍使用现有 `BehaviorPresentation*View` 输入、现有 prefab catalog 和现有 `PresentationSource` / state 组件。
- stale node presentation 清理和 destroyed cue 清理复用同一帧索引或等价的单次扫描方式，避免嵌套扫描。
- 保持 Presentation 只读 view / cue、只写 presentation-only state 的边界，不写 Domain / Service / Relation 权威事实。
- 不在本 change 中引入相机裁剪、屏幕可见集合、chunk streaming 或“屏幕外 tile 不物化”的新语义。

## Impact

- Affected specs: `presentation-layer`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Systems/PresentationMaterializationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationSystemTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPresentationEmissionTests.cs`
  - `docs/Path/Presentation/presentation-layer-path.md`
- Manual verification:
  - 在 `MovePushDebug` 中使用约 200 个屏幕内 tile 和约 1k 个屏幕外逻辑 tile，确认 `PresentationMaterializationSystem` 主线程耗时明显下降，并确认可见表现、移动反馈和 cleanup 行为不变。
