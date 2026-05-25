## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认本 change 只重整 resolver 输入边界，不实现 Claim / Arbitration / Motion / Commit。
- [x] 0.3 确认 `BehaviorRequest` 是 resolver 唯一输入，不再新增并行 resolve request。
- [x] 0.4 确认请求类型使用稳定 ID，不使用玩法请求 enum。
- [x] 0.5 确认 strategy 使用 ECS marker / tag，不使用 enum。
- [x] 0.6 确认 scope 使用 Domain 已有 scope tag / generic marker，不使用 enum。
- [x] 0.7 确认 resolver 失败只标记 terminal，不直接创建 `BehaviorResult`。

## 1. 数据模型

- [x] 1.1 在 `BehaviorRequest` 上增加 `Actor` 字段。
- [x] 1.2 在 `BehaviorRequest` 上增加 `Target` 字段。
- [x] 1.3 新增稳定请求类型 ID 组件或字段。
- [x] 1.4 保留 `RequestId` / `Runtime` / `Owner` / `Anchor` 回链字段。
- [x] 1.5 评估并保留 `CreatedTick`，用于后续 lifecycle 的 tick 边界。
- [x] 1.6 新增 resolver strategy marker：target scoped body。
- [x] 1.7 新增 resolver strategy marker：incident edge scoped body。
- [x] 1.8 新增 resolver scope marker 或 concrete generic 路径，读取已存在 Domain scope。
- [x] 1.9 保留 `BehaviorResolveEdgeFilter<TEdgeTag>` marker。
- [x] 1.10 删除 `BehaviorPropagationResolveRequest`。
- [x] 1.11 删除 `BehaviorResolverStrategy` enum。
- [x] 1.12 删除 `BehaviorResolverScope` enum。

## 2. Resolver 输出

- [x] 2.1 定义挂在 request entity 上的 `BehaviorResolveResult`。
- [x] 2.2 定义成功 / 失败 / 未处理状态。
- [x] 2.3 定义缺失 target 的失败原因。
- [x] 2.4 定义缺失 scope body 的失败原因。
- [x] 2.5 定义没有 candidate 的失败原因。
- [x] 2.6 定义缺失 strategy 的失败原因。
- [x] 2.7 定义多个互斥 strategy 的失败原因。
- [x] 2.8 保留 `BehaviorResolvedBody` buffer。
- [x] 2.9 保留 `BehaviorResolvedMember` buffer。
- [x] 2.10 保留 `BehaviorResolvedEdge` buffer。
- [x] 2.11 确认 resolver 成功不创建额外 output entity。
- [x] 2.12 确认 resolver 失败不创建 `BehaviorResult`。

## 3. TargetScopedBody

- [x] 3.1 修改查询，只处理带 target-scoped-body strategy marker 的 `BehaviorRequest`。
- [x] 3.2 当 request 未到期时跳过，具体到期规则由 lifecycle change 实现。
- [x] 3.3 当 `Target` 不可用时写入 resolve 失败状态。
- [x] 3.4 当 `Target` 不属于选中 scope body 时写入 resolve 失败状态。
- [x] 3.5 当命中 scope body 时写入 resolved body。
- [x] 3.6 当命中 scope body 时写入 resolved members。
- [x] 3.7 确认不读取或写入 motion / grid 事实。

## 4. IncidentEdgeScopedBody

- [x] 4.1 修改查询，只处理带 incident-edge-scoped-body strategy marker 的 `BehaviorRequest`。
- [x] 4.2 从 `Target` 优先，缺失时从 `Actor` 作为 origin。
- [x] 4.3 读取 origin 所属的选中 scope body。
- [x] 4.4 读取 origin body 成员的 `GraphIncidentEdge`。
- [x] 4.5 只接受带有 request edge filter marker 对应 edge tag 的 Graph edge。
- [x] 4.6 跳过 pending destroy / missing / endpoint 不可用的 edge。
- [x] 4.7 将另一端 member 解析到相同 scope body。
- [x] 4.8 写入 resolved edge。
- [x] 4.9 写入 resolved body。
- [x] 4.10 写入 resolved members。
- [x] 4.11 确认第一版只做一跳，不做深度 traversal。

## 5. 边界约束

- [x] 5.1 Resolver 不写 `GridPosition`。
- [x] 5.2 Resolver 不写 `TreeChild`。
- [x] 5.3 Resolver 不写 `GraphEdge`。
- [x] 5.4 Resolver 不写 `BodyMember`。
- [x] 5.5 Resolver 不写 `BodyDirtyTag<TScope>`。
- [x] 5.6 Resolver 不写 `PendingDestroy` 或 `DestroyRequest`。
- [x] 5.7 Resolver 不调用 `TransientEventWriter`。
- [x] 5.8 Resolver 不调用 `EntityLifecycle.TryRequestDestroy`。
- [x] 5.9 Resolver 不调用 Relation Protocol CRUD 写入口。

## 6. EditMode 测试

- [x] 6.1 测试 resolver 直接消费 `BehaviorRequest`。
- [x] 6.2 测试不创建 `BehaviorPropagationResolveRequest` 也能解析 target scoped body。
- [x] 6.3 测试 target scoped body 成功输出 body 和 members。
- [x] 6.4 测试 missing target 只标记 terminal，不创建 `BehaviorResult`。
- [x] 6.5 测试 wrong scope 只标记 terminal，不创建 `BehaviorResult`。
- [x] 6.6 测试 incident edge strategy 使用选中的 hard edge filter。
- [x] 6.7 测试未选中的 edge tag 被忽略。
- [x] 6.8 测试 incident edge strategy 只解析一跳。
- [x] 6.9 测试缺失 strategy 确定性失败。
- [x] 6.10 测试多个互斥 strategy 确定性失败。
- [x] 6.11 测试 strategy marker 替代 strategy enum。
- [x] 6.12 测试 scope marker / generic scope 替代 scope enum。
- [x] 6.13 测试 resolver 不写权威事实。

## 7. 文档

- [x] 7.1 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md` 的 resolver 输入模型。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 的实际链路。
- [x] 7.3 更新 Relation Graph Path，说明 resolver 只读 edge 和 incident index。
- [x] 7.4 更新 Relation Body Path，说明 resolver 只读 `Body<TScope>` / `BodyMember`。
- [x] 7.5 更新 Relation Protocol Path，说明 resolver 不调用写入口。
- [x] 7.6 递归检查 Path 双向依赖。

## 8. 验证

- [x] 8.1 运行相关 Unity EditMode 测试。
- [x] 8.2 运行全量 Unity EditMode 测试。
- [x] 8.3 运行 Path dependency checker。
- [x] 8.4 运行 `openspec validate add-behavior-propagation-resolver --strict --no-interactive`。
- [x] 8.5 手动验证：在 Unity 中创建带 `BehaviorRequest`、Actor、Target、strategy marker、scope marker、edge filter marker 的测试场景，确认 resolver 只追加候选，不产出最终 `BehaviorResult`。
