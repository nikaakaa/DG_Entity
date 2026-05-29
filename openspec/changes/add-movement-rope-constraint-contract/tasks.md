## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、当前 active changes、`behavior-movement-reducer`、`behavior-consequence-plan`、`behavior-service-modular-contracts`、`gameplay-effect`、`relation-graph` specs。
- [x] 1.2 阅读相关 Path：`behavior-movement-reducer-path.md`、`behavior-consequence-plan-path.md`、`relation-graph-path.md`、`gameplay-effect-path.md`。
- [x] 1.3 确认本 change 不与 `add-behavior-static-config-contract` 和 `add-behavior-static-config-tables` 的收尾范围冲突。
- [x] 1.4 创建 change `add-movement-rope-constraint-contract`。
- [x] 1.5 编写 `proposal.md`，明确本 change 只做 RopeConstraint 模块契约，不写代码。
- [x] 1.6 编写 `design.md`，记录 RopeConstraint 与 GE / Relation Graph / Movement Reducer / Plan / Commit / 静态配置的边界。
- [x] 1.7 编写 `behavior-movement-rope-constraint` spec delta。
- [x] 1.8 运行 `openspec validate add-movement-rope-constraint-contract --strict --no-interactive`。
- [x] 1.9 获得用户批准后才进入实现阶段。

## 2. RopeConstraint 模块契约

- [x] 2.1 定义 RopeConstraint 是 `Service/Behavior/Modules/Movement/RopeConstraint` 下的 concrete module adapter。
- [x] 2.2 明确 RopeConstraint 不新增 `RopeRequest`、不修改 VM、不修改主管线阶段顺序。
- [x] 2.3 明确 RopeConstraint 系统接入点位于 movement contribution producer 之后、Movement Contribution Reducer 之前。
- [x] 2.4 明确 RopeConstraint 只输出 `BehaviorMovementContribution`、approved terminal 和 Trace。
- [x] 2.5 明确 RopeConstraint 不创建 final plan、不写 `GridPosition`、不创建 `BehaviorResult`。

## 3. 只读输入契约

- [x] 3.1 定义 RopeConstraint 可读取当前 tick `BehaviorMovementContribution` snapshot。
- [x] 3.2 定义 RopeConstraint 可读取 `GraphEdge + RopeEdgeTag` snapshot。
- [x] 3.3 定义 RopeConstraint 可读取 endpoint `GridPosition` 和 `EntityLifecycle.CanUse`。
- [x] 3.4 定义 RopeConstraint 可读取 ropeable / can-translate / pushable 等 approved capability view。
- [x] 3.5 明确 GE / tag 只提供能力或参数派生视图，不执行 rope 求解。

## 4. 不可形变曼哈顿约束

- [x] 4.1 定义 v0 使用曼哈顿距离，且固定 ropeLength = 1。
- [x] 4.2 定义 v0 correction 只支持 cardinal 方向。
- [x] 4.3 定义 slack / taut / violated / blocked / unresolved 等 outcome 语义。
- [x] 4.4 定义同 endpoint correction 同向合并、反向或垂直冲突 unresolved。
- [x] 4.5 定义 fixed iteration budget、visited 或等价 snapshot 规则，避免环 / 分叉死循环。
- [x] 4.6 明确超过预算或复杂拓扑无法稳定时不写 movement correction。
- [x] 4.7 定义主动端 / 被动端为传播轮次内的角色，而不是长期身份。
- [x] 4.8 定义任一端不可移动且 proposed movement 会违反距离 1 时，阻止相关位移，不使用单端加倍力模型。

## 5. 模块化可配置边界

- [x] 5.1 定义静态配置可声明 RopeConstraint `ModuleId`、input kind、output kind、result reason、stage 接入和必要 capability id。
- [x] 5.2 明确静态配置不得携带本次执行 endpoint、方向、距离、blocker、winner 或 correction。
- [x] 5.3 明确 runtime concrete module execution 仍通过 ECS systems，不通过 runtime mutable registry、reflection scan、EventBus 或 hidden queue。
- [x] 5.4 明确如需将 RopeConstraint 加入 Luban 表源，必须只加静态 id / declaration 数据，不加运行时值。

## 6. 实现任务（批准后）

- [x] 6.1 新增 RopeConstraint components / buffers，表达 rope input snapshot、edge violation、endpoint correction candidate、reduction / outcome。
- [x] 6.2 新增 `RopeCapabilityQuery` 或等价只读 helper，集中读取 ropeable / movement capability。
- [x] 6.3 新增 RopeConstraint collect / decide / apply 系统或等价单系统内三段结构。
- [x] 6.4 实现 pure decider：输入 snapshot，输出 correction / unresolved，不访问 `EntityManager`。
- [x] 6.5 将 correction 写为 `BehaviorMovementContribution`，并带 source association / priority / stable sort。
- [x] 6.6 添加 Trace / terminal 写入，复用 `BehaviorRequestTerminalWriter`。
- [x] 6.7 确认没有写 `GridPosition`、`GraphEdge`、`RopeEdgeTag`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation cue。

## 7. EditMode 测试（批准后）

- [x] 7.1 测试：无 movement contribution 时 RopeConstraint 不产生 correction。
- [x] 7.2 测试：无 `RopeEdgeTag` 时 RopeConstraint 不产生 correction。
- [x] 7.3 测试：movement 后仍满足曼哈顿 rope length 时不产生 correction。
- [x] 7.4 测试：movement 后违反 ropeLength = 1 且另一端 ropeable / 可移动时产生 cardinal movement contribution。
- [x] 7.5 测试：任一端不可 ropeable / 不可移动且 proposed movement 会违反距离 1 时 terminal 或 unresolved，不写权威事实。
- [x] 7.6 测试：同 endpoint 同向 correction 合并。
- [x] 7.7 测试：同 endpoint 反向 correction unresolved。
- [x] 7.8 测试：同 endpoint 垂直 correction unresolved，不产生 diagonal。
- [x] 7.9 测试：chain propagation 在 fixed iteration budget 内产生后续 correction。
- [x] 7.10 测试：环或超过预算不死循环，输出 unresolved。
- [x] 7.11 测试：RopeConstraint 输出的 correction 与玩家 movement 一起进入 Movement Reducer。
- [x] 7.12 测试：RopeConstraint 不创建 / 删除 / retag `GraphEdge` 或 `RopeEdgeTag`。
- [x] 7.13 测试：RopeConstraint 不写 `GridPosition`、`BehaviorConsequencePlan`、`BehaviorResult` 或 transient event。
- [x] 7.14 通过 Unity MCP 运行相关 EditMode 测试；如果 Unity MCP 未连接，停止并让用户运行，禁止 batchmode。

## 8. 文档（批准后）

- [x] 8.1 新增或更新 RopeConstraint Path 文档，记录当前实现路径、依赖和被依赖关系。
- [x] 8.2 更新 `behavior-movement-reducer-path.md`，说明 RopeConstraint 只在 reducer 前输出 movement contribution。
- [x] 8.3 更新 `behavior-consequence-plan-path.md`，说明 RopeConstraint 不创建 private plan 或 commit。
- [x] 8.4 更新 `gameplay-effect-path.md` 或相关文档，说明 GE 只提供 ropeable 能力 / 参数视图，不执行 rope 求解。
- [x] 8.5 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 9. 手动验证（批准后）

- [ ] 9.1 手动验证：创建 A-B-C 三个 grid entity，并用已有 `RopeEdgeTag` 连接 A-B、B-C。
- [ ] 9.2 手动验证：让 A 产生一次 Move contribution，确认 RopeConstraint 在 reducer 前为 B / C 产生 correction。
- [ ] 9.3 手动验证：确认最终位移仍通过 Movement Reducer、Movement Solve、Plan Arbitration 和 Commit。
- [ ] 9.4 手动验证：移除 B 的 ropeable / movement capability 后，确认 correction 不绕过能力边界。
- [ ] 9.5 手动验证：制造环形 RopeEdge，确认不会卡死，且超过预算后 unresolved。
- [ ] 9.6 手动验证：确认整个流程不创建或删除 `RopeEdgeTag`，不直接写 `GridPosition`。
- [ ] 9.7 手动验证：确认 A-B 距离固定为 1，A 主动移动会拉 B 跟随；B 不可移动时 A 的相关移动被阻止。

## 10. Final Validation（批准后）

- [x] 10.1 运行 `openspec validate add-movement-rope-constraint-contract --strict --no-interactive`。
- [x] 10.2 运行相关 Unity EditMode 测试。
- [ ] 10.3 确认所有任务真实完成后再把 checklist 改成 `- [x]`。
