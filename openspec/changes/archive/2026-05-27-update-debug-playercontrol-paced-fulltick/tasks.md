## 1. 确认边界
- [x] 1.1 确认本变更只影响 Debug PlayerControl 测试场景，不修改正式 TickPipeline。
- [x] 1.2 确认链路 runner 仍使用现有 Full Tick 请求，不新增 tick 事实写入路径。
- [x] 1.3 确认手动 `Full Tick` 按钮保持一次点击一次请求。
- [x] 1.4 确认链路 runner 的停止条件是没有未终结 Move / Push 请求，而不是固定次数。

## 2. 代码实现
- [x] 2.1 将 `AutoFollowUpFullTicksAfterMove` 的预算语义替换为自动 Move / Push 链路 runner 语义。
- [x] 2.2 在 `MovePushDebugPlayerControl` 增加可配置链路节拍字段，默认 `0.5f`。
- [x] 2.3 在玩家成功创建 MoveRequest 和 auto Full Tick 后，启动链路 runner 并记录下一次允许 Full Tick 的时间。
- [x] 2.4 在无方向输入的 `Update` 中，仅当 runner 已启动且当前时间达到下一次节拍时才检查 pending Move / Push。
- [x] 2.5 到达节拍且存在未终结 Move / Push 请求时，创建一次 Full Tick 并安排下一次节拍时间。
- [x] 2.6 到达节拍但没有未终结 Move / Push 请求时，停止链路 runner。
- [x] 2.7 链路 runner 不递减次数预算，也不因为达到固定次数而停止。
- [x] 2.8 保持 `RuntimeWorldEditorUtility.CreateFullTickRequest` 作为唯一 Full Tick 创建入口。
- [x] 2.9 保持玩家在链路运行期间再次输入时沿用现有输入行为，不新增 busy / queue / cancel 策略。

## 3. 测试
- [x] 3.1 增加 EditMode 测试：成功移动后会启动链路 runner 并记录节拍间隔配置。
- [x] 3.2 增加 EditMode 测试：未到节拍时间时不会创建链路 Full Tick。
- [x] 3.3 增加 EditMode 测试：到达节拍时间且存在 pending Move / Push 时创建一次链路 Full Tick。
- [x] 3.4 增加 EditMode 测试：创建一次链路 Full Tick 后下一次节拍时间按间隔后移。
- [x] 3.5 增加 EditMode 测试：pending Move / Push 持续存在时可以跨多次节拍持续创建 Full Tick，不受 `3` 次限制。
- [x] 3.6 增加 EditMode 测试：没有 pending Move / Push 时停止链路 runner。
- [x] 3.7 更新 playtest setup 测试，确认默认链路节拍为 `0.5f` 且不再配置固定 follow-up 次数作为停止条件。

## 4. 文档
- [x] 4.1 更新 `debug-player-control-path.md` 当前流程，说明 Full Tick 链路 runner 按节拍持续推进 pending Move / Push。
- [x] 4.2 更新 `debug-player-control-path.md` 手动端到端验证步骤，要求观察约 `0.5s` 一次的 Push 联动推进。
- [x] 4.3 更新 `debug-player-control-path.md`，说明链路停止条件是没有未终结 Move / Push 请求。
- [x] 4.4 递归检查相关 Path 依赖，确认本次不需要修改上下游依赖链。

## 5. 验证
- [x] 5.1 运行 `openspec validate update-debug-playercontrol-paced-fulltick --strict --no-interactive`。
- [x] 5.2 运行 `MovePushDebugPlayerControlTests`。
- [x] 5.3 运行 `MovePushDebugPlaytestTests` 非 Explicit 测试。
- [ ] 5.4 手动验证：运行 `DG Entity/Debug/Setup Move Push Playtest`，Play `BootStrap` 进入 `MovePushDebug`。
- [ ] 5.5 手动验证：放置 `Actor(0,0)` 和 `PushBox(1,0)`，设置 Actor 为 Player，按 `D` 或右方向键。
- [ ] 5.6 手动验证：确认玩家输入创建第一个 Full Tick，随后 PushBox 在约 `0.5s` 节拍的链路 Full Tick 中移动到 `(2,0)`。
- [ ] 5.7 手动验证：确认还有 pending Move / Push 时链路 runner 会继续按节拍创建 Full Tick。
- [ ] 5.8 手动验证：确认没有 pending Move / Push 后不再继续创建链路 Full Tick。
