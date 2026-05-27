## 1. Proposal Validation

- [x] 1.1 读取 `openspec/project.md`、活跃 changes、`gameplay-effect`、`relation-protocol`、`relation-graph`、`relation-body`、`runtime-world-editor` 和 `behavior-move-push` specs。
- [x] 1.2 确认本 change 使用 GE view -> Relation Protocol bridge，不让 GE 或 Runtime World Editor 直接写 Relation / Body / Move authority。
- [x] 1.3 运行 `openspec validate add-ge-port-relation-bridge --strict --no-interactive`。

## 2. Gameplay Effect 通用查询与 Port GE Catalog

- [x] 2.1 新增 `GameplayTagViewQuery` 或等价只读 helper，封装对 `OwnedGameplayTag` 的精确 tag 查询。
- [x] 2.2 确认 helper 属于 GE 通用读取能力，不包含 Port / Rooted / Pushable 等具体玩法语义。
- [x] 2.3 确认 helper 只读 GE view，不读取 concrete spec id，不读取或修改 `ActiveGameplayEffect`。
- [x] 2.4 在具体玩法 / debug catalog 中新增 `PortTagIds`，集中定义 `Port.Right`、`Port.Down`、`Port.Left`、`Port.Up` tag id。
- [x] 2.5 在具体玩法 / debug catalog 中新增 `PortEffectSpecIds`，集中定义四个方向 port GE spec id。
- [x] 2.6 新增 `PortEffectSpecRegistration` 或等价 helper，注册四个 port GE spec，每个 spec 只授予一个方向 port tag。
- [x] 2.7 确认 port GE spec 不包含 modifier，不创建 BehaviorRequest，不写 Relation / Body / Grid。

## 3. Relation Bridge 数据与系统

- [x] 3.1 新建 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/RelationBridge` 目录。
- [x] 3.2 新增 `GameplayRelationPortBridgeSystem`，挂到 ActiveGameplay 授权链路。
- [x] 3.3 Bridge 读取 `OwnedGameplayTag`、`GridPosition`、`GridPresenceTag`，筛选拥有方向 port 的可用 entity。
- [x] 3.4 Bridge 按相邻互补方向匹配 candidate pair。
- [x] 3.5 Bridge 检查已有可用 `GraphEdge + HardEdgeTag`，避免重复提交同一 unordered endpoint pair。
- [x] 3.6 Bridge 通过 `RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()` 创建 request。
- [x] 3.7 Bridge 不写 `GraphEdge`、`BodyMember`、`BodyDirtyTag<TScope>`、`GridPosition`、`BehaviorRequest` 或 Presentation state。
- [x] 3.8 明确系统顺序；测试和文档固定为多 tick 验证步骤。

## 4. Runtime World Editor 调试入口

- [x] 4.1 增加选中实体 Apply Port Right GE 按钮。
- [x] 4.2 增加选中实体 Apply Port Down GE 按钮。
- [x] 4.3 增加选中实体 Apply Port Left GE 按钮。
- [x] 4.4 增加选中实体 Apply Port Up GE 按钮。
- [x] 4.5 按钮只创建 `GameplayEffectApplyRequest`，不创建 `GraphCreateRequest`。
- [x] 4.6 按钮提交或合并包含 `ActiveGameplay` 的 debug tick request。
- [x] 4.7 选中实体 inspection 显示当前 owned port tag 和已有 hard edge 概况。
- [x] 4.8 保留 layout `PortDirection` 字段，但明确它不是正式连接权威；如需要自动应用 GE，必须通过本 change 的 GE apply 入口。

## 5. EditMode Tests: GE Port

- [x] 5.1 测试 port GE apply 后 target 拥有对应 `OwnedGameplayTag`。
- [x] 5.2 测试 port GE 不创建 `GraphCreateRequest`、`GraphEdge`、`BodyMember` 或 `BehaviorRequest`。
- [x] 5.3 测试缺少 ActiveGameplay 时 port GE apply request 保留。
- [x] 5.4 测试 `GameplayTagViewQuery` 可以精确查询 port tag。
- [x] 5.5 测试 `GameplayTagViewQuery` 不把 parent-like tag 当作匹配。

## 6. EditMode Tests: Bridge

- [x] 6.1 测试 Right / Left 相邻互补 port 创建一个 `GraphCreateRequest + HardEdgeTag`。
- [x] 6.2 测试 Left / Right、Up / Down、Down / Up 四个方向都能匹配。
- [x] 6.3 测试非相邻 port 不创建 request。
- [x] 6.4 测试同向或不互补 port 不创建 request。
- [x] 6.5 测试任一 endpoint 缺少 `GridPresenceTag` 或不可用时不创建 request。
- [x] 6.6 测试已有可用 hard edge 时不重复创建 request。
- [x] 6.7 测试 bridge 不直接写 `GraphEdge`、`BodyMember`、`GridPosition` 或 `BehaviorRequest`。

## 7. EditMode Tests: Full Chain

- [x] 7.1 创建 Actor(0,0) 和 PushBox(1,0)，通过 GE apply 授予 Right / Left port。
- [x] 7.2 推进授权 tick，让 bridge 创建 Relation Protocol request。
- [x] 7.3 推进 Graph lifecycle，确认生成 `GraphEdge + HardEdgeTag`。
- [x] 7.4 推进 Graph incident index 和 Rigid Body lifecycle，确认两者进入同一个 `Body<RigidBodyScopeTag>`。
- [x] 7.5 创建 Actor Move Right request，推进 Move / Push 标准链路。
- [x] 7.6 确认组合体成员一起位移，不通过 PushRequest 旁路完成。
- [x] 7.7 在组合体前方放 Wall，确认任一成员目标格被阻挡时整体移动失败。

## 8. Documentation

- [x] 8.1 新增 `docs/Path/Service/Gameplay/relation-port-bridge-path.md`，记录 GE port view 到 Relation Protocol 的实际路径、依赖和测试清单。
- [x] 8.2 更新 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`，说明 GE 可以提供 port tag view，但不直接写 Relation。
- [x] 8.3 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明 GE port bridge 只通过 Relation Protocol 依赖 Graph。
- [x] 8.4 更新 `docs/Path/Domain/Relation/body-path.md`，说明组合体仍由 HardEdgeTag 驱动 RigidBodyScope 合并。
- [x] 8.5 更新 `docs/Path/Presentation/runtime-world-editor-path.md`，说明编辑器 port 调试入口只创建 GE apply request。
- [x] 8.6 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，增加 GE port 组合体 Move / Push E2E 验证。
- [x] 8.7 递归检查并修复相关 Path 双向依赖。
- [x] 8.8 运行 `python C:\Users\Lenovo\.codex\skills\update-path-docs\scripts\check_path_links.py D:\Unity_Project_1\DG_Entity\docs\Path`。

## 9. Manual End-to-End Verification Instructions

- [x] 9.1 在 Path 文档和最终说明中要求用户运行 `DG Entity/Debug/Setup Move Push Playtest`。
- [x] 9.2 在 Path 文档和最终说明中要求用户 Play `BootStrap` 进入 `MovePushDebug`。
- [x] 9.3 在 Path 文档和最终说明中要求用户用 Runtime World Editor 放置 `Actor(0,0)` 与 `PushBox(1,0)`。
- [x] 9.4 在 Path 文档和最终说明中要求用户选中 Actor，点击 `Apply Port Right GE`。
- [x] 9.5 在 Path 文档和最终说明中要求用户选中 PushBox，点击 `Apply Port Left GE`。
- [x] 9.6 在 Path 文档和最终说明中要求用户点击 `Full Tick`，确认 GE owned tag 出现。
- [x] 9.7 在 Path 文档和最终说明中要求用户再点击 `Full Tick`，确认 Graph hard edge 和 Rigid Body 合并。
- [x] 9.8 在 Path 文档和最终说明中要求用户选中 Actor 点击 `Move Right`，再推进 Full Tick。
- [x] 9.9 在 Path 文档和最终说明中要求用户确认 Actor 与 PushBox 作为组合体一起右移，且没有用 PushRequest 链路伪装组合体移动。
- [x] 9.10 在 Path 文档和最终说明中要求用户在组合体前方放 Wall，重复移动，确认整体 blocked。
- [x] 9.11 在 Path 文档和最终说明中要求用户全程确认没有 GE 直接写 `GraphEdge`、`BodyMember`、`GridPosition` 或 `BehaviorRequest`。

## 10. Completion

- [x] 10.1 运行相关 Unity EditMode 测试。
- [x] 10.2 运行 `openspec validate add-ge-port-relation-bridge --strict --no-interactive`。
- [x] 10.3 真实完成所有任务后再把 checklist 改为 `- [x]`。
- [x] 10.4 向用户说明自动测试结果和手动验证步骤。
- [x] 10.5 按项目要求创建 git commit。
