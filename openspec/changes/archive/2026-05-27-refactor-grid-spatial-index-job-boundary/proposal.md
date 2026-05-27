# Change: Refactor Grid Spatial Index Job Boundary

## Why
当前 `GridSpatialIndexBuildSystem` 已经保持了正确的派生快照语义，但实现仍直接在系统内扫描 ECS、读取事实、销毁并重建持久容器、写入索引。这样很难把构建阶段迁移到 Job / Burst，也会在全量 rebuild 时产生不必要的 allocator 抖动。

本次变更先把 GridSpatialIndex 拆出清晰的数据边界：权威 Grid facts 仍来自 ECS，索引构建使用 job-ready 输入记录和独立 builder，最后由系统发布到现有查询容器。行为不变，不新增 terrain、dirty chunk、双缓冲或新的事实写入路径。

## What Changes
- 提取 `GridSpatialIndexBuildInput` 等只含 unmanaged 数据的构建输入记录。
- 提取纯数据 builder，把输入记录转换为 cell occupants、chunk occupants 和 cell summary。
- `GridSpatialIndexBuildSystem` 保持 TickEnd 授权、派生快照和查询 API 不变，但内部改为 collect inputs -> build -> publish。
- 复用持久 Native 容器容量，避免每次 rebuild 都 dispose / new。
- 保留现有全量 rebuild 语义，不实现 dirty chunk、terrain chunk、cell entity authority 或双缓冲。
- 增加 EditMode 测试覆盖 builder 语义、容器复用、外部查询行为不变和不写权威事实。

## Impact
- Affected specs: `grid-spatial-index`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Systems/GridSpatialIndexBuildSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Grid/Components/GridSpatialIndexComponents.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GridSpatialIndexTests.cs`
- Affected docs:
  - `docs/Path/Domain/Grid/grid-spatial-index-path.md`
