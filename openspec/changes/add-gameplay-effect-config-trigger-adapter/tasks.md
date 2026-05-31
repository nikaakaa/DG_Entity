## 1. Proposal 准备
- [x] 1.1 阅读 `openspec/AGENTS.md`。
- [x] 1.2 阅读 `openspec/project.md`。
- [x] 1.3 运行 `openspec list`。
- [x] 1.4 运行 `openspec list --specs`。
- [x] 1.5 阅读 `gameplay-effect` 当前 spec。
- [x] 1.6 阅读 `gameplay-pipeline-contract` 当前 spec。
- [x] 1.7 阅读 `behavior-program-runtime` 当前 spec。
- [x] 1.8 检查当前 GE C# provider、GE components、GE system group 和 BehaviorStartRequest 入口。
- [x] 1.9 创建 change `add-gameplay-effect-config-trigger-adapter`。

## 2. GE 静态配置表规划
- [x] 2.1 定义 `GameplayEffectDefinition` 表源，包含 effect id、duration、priority、stack / refresh 占位策略和 enabled。
- [x] 2.2 定义 `GameplayEffectGrantedTag` 表源，包含 effect id、tag id、desc。
- [x] 2.3 定义 `GameplayEffectModifier` 表源，包含 effect id、modifier channel id、op、value、priority、desc。
- [x] 2.4 定义 GE 相关 id 必须通过 IdRegistry 显式分配数字 id。
- [x] 2.5 定义 GE 运行时只消费 generated provider / catalog，不读 Excel / Luban JSON。
- [x] 2.6 定义 GE 表源不能包含 target entity、direction、blocker、winner、current cell、resolver output 或 plan output。

## 3. GE Trigger Adapter 规划
- [x] 3.1 定义 GE core 不创建 `BehaviorStartRequest`，只维护 active effect 和派生视图。
- [x] 3.2 定义 GE Trigger Adapter 读取 active effect / tag view / modifier view 后创建标准 `BehaviorStartRequest`。
- [x] 3.3 定义 trigger 聚合点位于 GE view rebuild 之后、BehaviorStartRequestSystem 之前。
- [x] 3.4 定义 trigger 候选必须先 collect，再 reduce / dedupe / budget，再 apply。
- [x] 3.5 定义最小去重 key 为 `Target + TriggerEventId + BehaviorDefinitionId + Tick`。
- [x] 3.6 定义 Trigger Adapter 不写 Grid / Graph / Body / GE source authority / BehaviorResult。
- [x] 3.7 定义 Trigger Adapter 不直接创建 `BehaviorRequest`，只创建 `BehaviorStartRequest`。
- [x] 3.8 定义 Trigger Adapter 不读取或修改 Behavior VM stack。

## 4. Trigger 表源规划
- [x] 4.1 定义 `GameplayEffectTriggerBinding` 表源，包含 effect id、trigger event id、behavior definition id、owner binding id、anchor binding id、enabled。
- [x] 4.2 定义第一版 trigger event 推荐支持 `OnApplied` 和 `OnActiveTick`。
- [x] 4.3 定义周期字段使用 tick 数，不使用 frame time。
- [x] 4.4 定义 trigger binding 不配置运行时方向、范围查询结果、target entity 列表或 resolver 结果。
- [x] 4.5 定义 trigger binding 的 behavior id 必须指向已有 `BehaviorDefinition` id。
- [x] 4.6 定义 trigger binding 的 target / owner binding 是静态绑定策略 id，不是运行时实体值。

## 5. Ropeable 接入规划
- [x] 5.1 定义 `Ropeable` 是 GE granted gameplay tag 的正式数据来源。
- [x] 5.2 定义 RopeConstraint 只读 `OwnedGameplayTag(Ropeable)` 或等价 GE 派生 tag view。
- [x] 5.3 定义 `RopeableTag` 只作为迁移 / 测试兼容事实。
- [x] 5.4 定义 GE 不遍历 `RopeEdgeTag`，不计算 rope distance，不写 movement contribution。
- [x] 5.5 定义 RopeConstraint 继续作为 Movement module 在 Movement Reducer 前聚合 correction。

## 6. Spec Delta
- [x] 6.1 编写 `gameplay-effect` delta，修改 GE provider / execution exclusion 语义并新增 GE 配置表与 trigger adapter requirement。
- [x] 6.2 编写 `gameplay-pipeline-contract` delta，修改 stage contract / adapter boundary，加入 GE Trigger Adapter 聚合点。
- [x] 6.3 确保每个 requirement 至少有一个 `#### Scenario:`。
- [x] 6.4 确保 MODIFIED requirement 复制完整原 requirement 内容，不丢现有 scenario。

## 7. 静态配置表实现
- [x] 7.1 新增 `gameplay_effect_static_config.xml`，定义 GE definition / granted tag / modifier / trigger binding 表。
- [x] 7.2 将 GE schema 加入 `Config/Luban/luban.conf`。
- [x] 7.3 扩展显式 IdRegistry 数据，加入 GE、tag、modifier channel、trigger event、trigger policy、entity binding id。
- [x] 7.4 新增 Python Excel 写表脚本，写入 GE 示例表。
- [x] 7.5 示例表包含 `Ropeable` GE granted tag。
- [x] 7.6 示例表包含 `OnApplied` 与 `OnActiveTick` trigger binding。
- [x] 7.7 新增 GE catalog 生成脚本，校验 id kind、重复行、运行时字段禁入。
- [x] 7.8 生成 GE runtime provider / trigger binding catalog 到 `Service/Gameplay/Effect/StaticConfig/Generated`。
- [x] 7.9 新增 GE 静态配置生成 PowerShell 入口。
- [x] 7.10 运行 Python 写表、Luban 生成和 GE catalog 生成。

## 8. Runtime 实现
- [x] 8.1 新增 GE trigger id / binding 运行时结构。
- [x] 8.2 新增 `GameplayEffectSpecProvider` 统一入口，生产优先读 generated catalog。
- [x] 8.3 将 `GameplayEffectApplySystem` 切到统一 provider。
- [x] 8.4 将 RWE / 调试入口的 GE spec 校验切到统一 provider。
- [x] 8.5 新增 `GameplayEffectTriggerAdapterSystem`，运行在 GE view rebuild 后、BehaviorStartRequestSystem 前。
- [x] 8.6 Trigger Adapter 只读取 GE state / view，不修改 GE source authority。
- [x] 8.7 Trigger Adapter 按 `Target + TriggerEventId + BehaviorDefinitionId + Tick` 去重。
- [x] 8.8 Trigger Adapter 只创建标准 `BehaviorStartRequest`，不创建 `BehaviorRequest`。
- [x] 8.9 Trigger Adapter 支持 `EffectTargetAsOwner` 与 `EffectInstigatorAsOwner` 绑定。
- [x] 8.10 Trigger Adapter 支持 `OnApplied` 与 `OnActiveTick`。

## 9. 自动测试
- [x] 9.1 新增 Python generator 测试：GE provider catalog 可生成并稳定。
- [x] 9.2 新增 Python generator 测试：错误 id kind 会失败。
- [x] 9.3 新增 Python generator 测试：runtime-only 字段会失败。
- [x] 9.4 新增 EditMode 测试：generated GE provider 能解析 Ropeable spec。
- [x] 9.5 新增 EditMode 测试：GE core apply / lifecycle / view 不创建 `BehaviorStartRequest`。
- [x] 9.6 新增 EditMode 测试：Trigger Adapter 聚合后创建一个标准 `BehaviorStartRequest`。
- [x] 9.7 新增 EditMode 测试：重复 active effects 同 tick 去重。
- [x] 9.8 新增 EditMode 测试：Ropeable GE granted tag 可被 `GameplayTagViewQuery` 读取。
- [x] 9.9 新增 EditMode 测试：generated 代码不放进 Behavior Pipeline 目录。

## 10. 文档与验证
- [x] 10.1 更新 `gameplay-effect-path.md`。
- [x] 10.2 更新 `gameplay-pipeline-contract-path.md`。
- [x] 10.3 更新 `behavior-vm-runtime-path.md`。
- [x] 10.4 更新 `behavior-movement-rope-constraint-path.md`。
- [x] 10.5 运行 Python generator 测试。
- [x] 10.6 运行 `openspec validate add-gameplay-effect-config-trigger-adapter --strict --no-interactive`。
- [x] 10.7 通过 UnityMCP 运行相关 EditMode 测试，禁止 batchmode。
- [x] 10.8 写清楚 RWE / 手动 E2E 验证步骤。

## 11. 校验
- [x] 11.1 运行 `openspec validate add-gameplay-effect-config-trigger-adapter --strict --no-interactive`。
- [x] 11.2 修复所有 OpenSpec 校验问题。
- [x] 11.3 最终说明列出推荐确认项和后续实现顺序。
