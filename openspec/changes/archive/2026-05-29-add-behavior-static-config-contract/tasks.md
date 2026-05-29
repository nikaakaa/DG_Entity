## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 current specs 和相关 Goal / Path 文档。
- [x] 1.2 确认活跃 change 与本 change 没有目录或 capability 冲突。
- [x] 1.3 创建 change `add-behavior-static-config-contract`。
- [x] 1.4 编写 `proposal.md`，明确这是行为管线静态配置和对象级最终仲裁契约，不是 Move / Push 配置化。
- [x] 1.5 编写 `design.md`，记录静态配置 / 运行时数据分离、模块静态声明、id / enum 边界、聚合点分层和对象级最终仲裁决策。
- [x] 1.6 编写 `behavior-static-config` spec delta。
- [x] 1.7 编写 `behavior-consequence-plan` spec delta。
- [x] 1.8 运行 `openspec validate add-behavior-static-config-contract --strict --no-interactive`。
- [x] 1.9 获得用户批准后才进入实现阶段。

## 2. Static Config Contract

- [x] 2.1 定义第一版静态配置字段范围，只包含稳定 id 和契约描述。
- [x] 2.2 明确静态配置不携带运行时方向、目标 entity、数值、当前 blocker 或 winner。
- [x] 2.3 明确运行时输入值由 request source 写入。
- [x] 2.4 明确 declaration 只能校验、翻译和声明契约。
- [x] 2.5 明确业务扩展点使用稳定 id，不继续扩大中心 enum。
- [x] 2.6 明确 Result 具体原因使用 `ResultReasonId`，粗分类使用 `ResultClassId` 或等价内置 id。
- [x] 2.7 明确本 change 涉及的现有 Result enum 语义直接迁移到 id，不保留桥接输出或双轨路径。
- [x] 2.8 新增并运行 EditMode 测试：静态配置不生成运行时值。
- [x] 2.9 新增并运行 EditMode 测试：配置缺少输入槽时 declaration 失败走 request-result lifecycle。

## 3. Module-Owned Catalog

- [x] 3.1 定义模块拥有静态声明的边界。
- [x] 3.2 定义构建 / 烘焙汇总统一 catalog 的边界。
- [x] 3.3 明确运行时主管线只读 catalog，不通过中心 switch 认识具体模块。
- [x] 3.4 明确 catalog 不执行模块算法，不保存权威状态。
- [x] 3.5 新增并运行 EditMode 测试：现有 Move / Push 模块声明可生成 catalog entry，Runtime 不依赖该模块具体类型。
- [x] 3.6 新增并运行 EditMode 测试：catalog helper 不引入 runtime mutable registry、reflection scan、EventBus 或隐藏队列。

## 4. Request Declaration Catalog

- [x] 4.1 定义 request type 到 input slot、resolver contract、policy、claim resource、module id 和 result reason 的映射边界。
- [x] 4.2 保持 declaration 运行在既有 request declaration stage。
- [x] 4.3 保持 declaration 不创建 contribution、plan、result、downstream request 或权威事实。
- [x] 4.4 明确 declaration 不主动计算运行时方向、目标或数值。
- [x] 4.5 新增并运行 EditMode 测试：catalog declaration 只写 approved declaration components。
- [x] 4.6 新增并运行 EditMode 测试：catalog declaration 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy`、`BehaviorResult` 或 transient event。

## 5. Aggregation Boundary

- [x] 5.1 明确 Claim Arbitration 只处理显式独占执行资源。
- [x] 5.2 明确 Module Reducer / Solver 处理同一模块内同类输入聚合。
- [x] 5.3 明确同一对象多种最终作用的冲突 / 共存由 Plan Arbitration 或 approved final arbitration seam 处理。
- [x] 5.4 明确跨模块 final effect conflict 不能由具体模块私下决定 winner。
- [x] 5.5 明确 Commit 是唯一写对应权威事实的边界。
- [x] 5.6 新增并运行 EditMode 测试：同一对象跨类型 final effect 通过 conflict key 进入最终仲裁。
- [x] 5.7 新增并运行 EditMode 测试：模块 reducer 不处理跨模块最终冲突。
- [x] 5.8 新增并运行 EditMode 测试：Plan Arbitration 不读取 raw module input 做模块内聚合。

## 6. Documentation

- [x] 6.1 更新 `docs/Goal/Service/Behavior/behavior-pipeline-static-config-goal.md`，补充对象级最终仲裁边界。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 VM 只消费静态 program data 和运行时 result，不知道具体模块。
- [x] 6.3 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，记录 Plan Arbitration 的 final object effect arbitration 职责。
- [x] 6.4 更新 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，记录静态配置不能绕过聚合点。
- [x] 6.5 递归检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 7. Validation

- [x] 7.1 运行 `openspec validate add-behavior-static-config-contract --strict --no-interactive`。
- [x] 7.2 运行 Unity EditMode 测试 `BehaviorProgramRuntimeFoundationTests`。
- [x] 7.3 运行 Unity EditMode 测试 `BehaviorServiceModularContractTests`。
- [x] 7.4 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`。
- [x] 7.5 运行 Unity EditMode 测试 `GameplayPipelineContractTests`。
- [x] 7.6 新增并运行静态配置契约相关 EditMode 测试。
- [x] 7.7 新增并运行 Result id 迁移相关 EditMode 测试，确认没有旧 enum 兼容输出或并行 result 路径。
- [x] 7.8 手动验证：阅读一个静态行为配置样例，确认它只声明 request、input slot 和 result branch，不包含运行时方向、目标或数值。
- [x] 7.9 手动验证：阅读一个模块静态声明样例，确认它只声明契约，不执行算法、不保存状态。
- [x] 7.10 手动验证：构造同一对象被不同 final effect 作用的设计样例，确认 winner / coexistence 只能落到 final arbitration / Plan Arbitration，不落到具体模块私有逻辑。
- [x] 7.11 手动验证：确认新增行为路径仍经过 declaration、resolver、module reducer / solver、Plan Arbitration、Commit 和 Result Lifecycle。
- [x] 7.12 如果 Unity MCP 未连接，停止并让用户运行 Unity EditMode 测试；禁止 batchmode 测试。
