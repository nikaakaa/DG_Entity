## 0. 前置确认

- [x] 0.1 确认该 change 已被用户批准后再开始实现。
- [x] 0.2 确认该 change 只做 request / result 生命周期，不实现 resolver / claim / arbitration / commit。
- [x] 0.3 确认本 tick 不做 request-result 递归闭环。
- [x] 0.4 确认上游失败统一转成 `BehaviorResult`，而不是各层各写一套结果。

## 1. 生命周期数据

- [x] 1.1 定义 request 终止状态。
- [x] 1.2 定义 request 已处理状态。
- [x] 1.3 定义 result 已消费状态。
- [x] 1.4 保留 `BehaviorResult.RequestId` 回链。
- [x] 1.5 保留 `BehaviorResult.Kind` 和 `Reason`。
- [x] 1.6 确认 request 生命周期字段不写权威事实。

## 2. Result 发射

- [x] 2.1 定义 request terminal 到 `BehaviorResult` 的转换规则。
- [x] 2.2 统一 resolver 失败的 result 语义。
- [x] 2.3 统一 claim 失败的 result 语义。
- [x] 2.4 统一 arbitration 失败的 result 语义。
- [x] 2.5 统一 commit 失败的 result 语义。
- [x] 2.6 确认成功路径不产生多个 result。

## 3. Runtime / Kernel 边界

- [x] 3.1 明确 runtime/kernel 只消费 matching result。
- [x] 3.2 明确 finished / failed / interrupted runtime 忽略 stale result。
- [x] 3.3 明确没有 BehaviorVm 授权时不恢复 runtime。
- [x] 3.4 明确 cleanup 不恢复 runtime。
- [x] 3.5 明确 runtime/kernel 不创建 request。

## 4. Cleanup

- [x] 4.1 定义 request 何时可清理。
- [x] 4.2 定义 result 何时可清理。
- [x] 4.3 定义已消费标记。
- [x] 4.4 清理系统不写权威事实。

## 5. EditMode 测试

- [x] 5.1 测试 resolver / claim / arbitration 失败统一映射为 result。
- [x] 5.2 测试 matching result 可恢复 runtime。
- [x] 5.3 测试 stale result 被忽略。
- [x] 5.4 测试 cleanup 后不重复消费。
- [x] 5.5 测试没有 BehaviorVm flag 时不恢复 runtime。
- [x] 5.6 测试本 tick 的 request 不触发同 tick 递归闭环。

## 6. 文档

- [x] 6.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md` 的 request-result 生命周期段落。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的当前链路。
- [x] 6.3 更新 `docs/Path/Infrastructure/Event/transient-event-path.md` 中与 BehaviorResult 的边界描述。
- [x] 6.4 递归检查 Path 双向依赖。

## 7. 验证

- [x] 7.1 运行相关 Unity EditMode 测试。
- [x] 7.2 运行全量 Unity EditMode 测试。
- [x] 7.3 运行 Path dependency checker。
- [x] 7.4 运行 `openspec validate add-behavior-request-result-lifecycle --strict --no-interactive`。
- [x] 7.5 手动验证：在 Unity 中创建等待 request 的 runtime，注入匹配结果、非匹配结果、stale result 和 cleanup 场景，确认结果只在授权 tick 恢复一次。