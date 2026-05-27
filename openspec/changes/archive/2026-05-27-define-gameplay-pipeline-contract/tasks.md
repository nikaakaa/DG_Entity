## 1. Proposal Validation

- [x] 1.1 读取 `openspec/project.md`、活跃 changes 和现有 specs，确认没有重复的 `gameplay-pipeline-contract` capability。
- [x] 1.2 明确本 change 只定义链路契约，不实现具体玩法闭环。
- [x] 1.3 运行 `openspec validate define-gameplay-pipeline-contract --strict --no-interactive`。

## 2. Documentation

- [x] 2.1 新增 `docs/Goal/Service/Gameplay/gameplay-pipeline-contract-goal.md`，描述统一 Gameplay Pipeline 阶段语义和 GAS 借鉴落点。
- [x] 2.2 新增 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，记录当前实现路径、依赖链、允许链路、禁止链路和测试清单。
- [x] 2.3 更新 `docs/Goal/README.md` 或 roadmap，引用 Gameplay Pipeline Contract。
- [x] 2.4 更新 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`，标注 GE 作为 Gameplay State / State View 的职责。
- [x] 2.5 更新 Behavior VM / Movement Reducer / Commit 相关 Path，标注它们依赖 Gameplay Pipeline Contract 的哪些阶段。
- [x] 2.6 更新 Relation Protocol / Presentation 相关 Path，标注它们与 adapter / cue / authority 的关系。
- [x] 2.7 递归检查 Path 双向依赖，运行 Path link checker。

## 3. Contract Tests

- [x] 3.1 复用或补充 GE contract test，确认 GE lifecycle 不创建 `BehaviorRequest` 且不写 Grid / Tree / Graph / Body / Presentation authority。
- [x] 3.2 复用或补充 Behavior contract test，确认 Resolver / Claim / Consequence / Plan 不直接创建 `BehaviorResult` 或写未授权权威事实。
- [x] 3.3 复用或补充 Presentation contract test，确认 Presentation 只消费 view / cue，不写 Domain / Gameplay authority。
- [x] 3.4 确认新增测试只使用 Unity TestFramework EditMode，不引入新测试框架。

## 4. Manual Review

- [x] 4.1 手动阅读 Gameplay Pipeline Contract Path，确认每个现有模块能归入一个阶段。
- [x] 4.2 手动检查 GAS 借鉴概念列表，确认每个概念都有明确落点或明确要求后续 OpenSpec。
- [x] 4.3 手动检查禁止链路，确认没有批准 GE、Behavior、Relation、Presentation 的旁路写入。
- [x] 4.4 在 Unity 中运行相关 EditMode contract tests。

## 5. Completion

- [x] 5.1 确认所有任务真实完成后，将 checklist 更新为 `- [x]`。
- [x] 5.2 运行 `openspec validate define-gameplay-pipeline-contract --strict --no-interactive`。
- [x] 5.3 说明用户如何验证：阅读 Path 文档、运行 OpenSpec 校验、运行相关 EditMode tests。
- [x] 5.4 按项目要求提交 git commit。
