# Change: 新增 Movement Rope Constraint 模块契约

## Why

不可形变绳子需要在 movement contribution 聚合前根据已有 `RopeEdgeTag` 关系约束传播位移修正，但当前 Movement Reducer 明确不实现 rope constraints，也不能被扩成通用约束求解器。
需要先定义一个模块化、可配置、但不越界的 RopeConstraint 契约，让后续实现只接入已批准的 Behavior / Movement 管线。

## What Changes

- 新增 `behavior-movement-rope-constraint` capability，定义 RopeConstraint 是 Movement 业务族下的 concrete module adapter，不是独立行为、不是 GE、不是 Relation Graph authority。
- 明确 RopeConstraint v0 只读已有 `RopeEdgeTag` 图、当前 tick movement contribution、endpoint grid / capability snapshot，并输出非权威 rope correction movement contribution、terminal 或 Trace。
- 明确 RopeConstraint 不创建、不删除、不 retag `GraphEdge` / `RopeEdgeTag`，不写 `GridPosition`，不创建 final plan、private commit、private result lifecycle 或 hidden queue。
- 明确模块可通过静态配置 / catalog 声明 `ModuleId`、输入 / 输出 kind、结果 reason、阶段接入和必要契约，但静态配置不得携带本次执行的 endpoint、方向、距离、blocker、winner 或 correction。
- 明确 v0 采用曼哈顿距离、固定 ropeLength = 1 的不可形变相邻约束、fixed iteration budget、复杂冲突 unresolved；具体代码实现和测试在 proposal 批准后进行。
- 明确 v0 中主动端是当前轮已有 proposed movement 的 endpoint，被动端是通过 rope edge 接收 correction 的另一端；任一端点不可移动时，相关 rope constraint 阻止本 tick 的相关位移，而不是只拉另一端继续走。

## Impact

- Affected specs:
  - `behavior-movement-rope-constraint`（新增）
  - 后续实现将受 `behavior-movement-reducer`、`behavior-consequence-plan`、`behavior-static-config` 已有边界约束
- Affected docs after approval:
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - 可能新增 `docs/Path/Service/Behavior/behavior-movement-rope-constraint-path.md`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
  - 若需要 module static declaration，再更新行为静态配置表源 / 生成 catalog；不得改 VM 或主管线顺序

## Approval Notes

本 change 当前只建立契约。proposal 阶段不写 C# 实现，不修改 Unity 代码。实现前必须由用户明确批准。
