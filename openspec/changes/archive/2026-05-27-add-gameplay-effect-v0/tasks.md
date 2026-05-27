## 1. 规格与边界

- [x] 1.1 确认本 change 实现通用 Gameplay Effect v0，而不是 Relation Link 专项。
- [x] 1.2 确认 GE 是 Service/Gameplay 权威玩法状态，不属于 Behavior Runtime 私有状态。
- [x] 1.3 确认本 change 不实现 periodic / triggered executor。
- [x] 1.4 确认本 change 不让 GE 自动创建 BehaviorRequest。
- [x] 1.5 确认本 change 不实现 Attribute、Damage、Heal、Cost、Cooldown。
- [x] 1.6 确认本 change 不实现 stack / refresh / replace 策略。
- [x] 1.7 确认本 change 不实现 tag hierarchy 查询。

## 2. Static Spec Provider

- [x] 2.1 新增 `GameplayEffectSpecId`。
- [x] 2.2 新增 GE static registry 或等价 provider。
- [x] 2.3 spec 支持 `DurationTicks`。
- [x] 2.4 spec 支持 granted tag 列表。
- [x] 2.5 spec 支持 modifier 列表。
- [x] 2.6 spec 支持 priority。
- [x] 2.7 static registry 不依赖 Luban，后续可替换 provider。

## 3. Core Components

- [x] 3.1 新增 `GameplayEffectApplyRequest`。
- [x] 3.2 新增 `ActiveGameplayEffect`。
- [x] 3.3 新增 `GameplayEffectRemoveRequest`。
- [x] 3.4 新增 active effect id 或等价稳定 tie-break 字段。
- [x] 3.5 active effect 记录 source、instigator、target、spec、start tick、expire tick 和 state。
- [x] 3.6 `DurationTicks = 0` 表达无限持续。
- [x] 3.7 所有 runtime component 满足 Unity ECS unmanaged 约束。

## 4. Apply Lifecycle

- [x] 4.1 新增 GE apply system。
- [x] 4.2 apply system 只在 ActiveGameplay tick 运行。
- [x] 4.3 缺少 ActiveGameplay 时 apply request 等待。
- [x] 4.4 apply system 验证 spec 存在。
- [x] 4.5 apply system 验证 target 可用。
- [x] 4.6 apply system 创建 active effect。
- [x] 4.7 apply system 写 start tick 和 expire tick。
- [x] 4.8 apply system 消费 apply request。
- [x] 4.9 apply system 不写 Grid / Tree / Graph / Body / Destroy / BehaviorRequest。

## 5. Tag View

- [x] 5.1 新增 `GameplayTagId`。
- [x] 5.2 新增 active GE granted tag 数据。
- [x] 5.3 新增 target 上的 owned tag 派生视图。
- [x] 5.4 tag view 按 target 聚合 active GE granted tags。
- [x] 5.5 同 tag 多来源时 count 累加。
- [x] 5.6 移除或过期一个 GE 后，只减少该 GE 的 tag 贡献。
- [x] 5.7 v0 只支持精确 tag id 匹配。
- [x] 5.8 tag view 不作为权威来源。

## 6. Modifier View

- [x] 6.1 新增 modifier channel id。
- [x] 6.2 新增 modifier op：Add / Override。
- [x] 6.3 新增 active GE modifier 数据。
- [x] 6.4 新增 target 上的 modifier aggregate 派生视图。
- [x] 6.5 Add modifier 使用 int 求和。
- [x] 6.6 Override modifier 使用 priority 选择最高值。
- [x] 6.7 Override priority 相同时使用 spec id / active effect id 稳定 tie-break。
- [x] 6.8 modifier view 不实现 Attribute base/current 或 clamp。
- [x] 6.9 modifier view 不作为权威来源。

## 7. Expire / Remove Lifecycle

- [x] 7.1 新增 GE expire / remove system。
- [x] 7.2 expire / remove system 只在 ActiveGameplay tick 运行。
- [x] 7.3 finite duration active effect 到期后标记 expired。
- [x] 7.4 infinite duration active effect 不自动过期。
- [x] 7.5 remove request 按 active effect entity 标记 removed。
- [x] 7.6 expired / removed active effect 标记 tag / modifier view 需要更新。
- [x] 7.7 expired / removed active effect 通过 EntityLifecycle 清理。
- [x] 7.8 remove request 被消费。

## 8. EditMode 测试

- [x] 8.1 测试 apply request 在缺少 ActiveGameplay 时等待。
- [x] 8.2 测试 apply request 在 ActiveGameplay 创建 active effect。
- [x] 8.3 测试 missing spec 不创建 active effect。
- [x] 8.4 测试 unavailable target 不创建 active effect。
- [x] 8.5 测试 finite duration 写入 start tick / expire tick。
- [x] 8.6 测试 duration 0 不自动过期。
- [x] 8.7 测试 granted tag 生成 owned tag count。
- [x] 8.8 测试同 tag 多 GE count 累加。
- [x] 8.9 测试一个 GE 过期后 tag count 只减少对应贡献。
- [x] 8.10 测试 Add modifier 聚合。
- [x] 8.11 测试 Override modifier priority 选择。
- [x] 8.12 测试 Override tie-break deterministic。
- [x] 8.13 测试 remove request 移除 active effect 并更新 tag / modifier view。
- [x] 8.14 测试 GE lifecycle 不直接写 Grid / Tree / Graph / Body / BehaviorRequest。

## 9. Goal / Path 文档

- [x] 9.1 新增 `docs/Goal/Service/Gameplay/Effect/gameplay-effect-goal.md`。
- [x] 9.2 更新 `docs/Goal/layered-implementation-roadmap.md` 的 Layer 10。
- [x] 9.3 更新 Behavior 相关 Goal 中 GE 与 Behavior pipeline 的边界。
- [x] 9.4 实现阶段新增 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`。
- [x] 9.5 实现阶段更新 Path 双向依赖链。
- [x] 9.6 实现阶段运行 Path 依赖检查脚本。

## 10. 验证

- [x] 10.1 运行 `openspec validate add-gameplay-effect-v0 --strict --no-interactive`。
- [x] 10.2 实现阶段运行相关 Unity EditMode 测试。
- [x] 10.3 实现阶段确认 Unity Console 无新增 error。
- [x] 10.4 手动验证：通过调试入口或临时测试入口提交 GE apply request，推进 Full Tick 后确认 active effect 存在。
- [x] 10.5 手动验证：确认 granted tag 可被 inspection 读取。
- [x] 10.6 手动验证：确认 modifier aggregate 可被 inspection 读取。
- [x] 10.7 手动验证：推进到 duration 到期或提交 remove request 后，active effect 和派生视图清理。
