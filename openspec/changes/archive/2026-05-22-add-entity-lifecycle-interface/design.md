## Context

本变更只处理 ECS 实体生命周期基础设施，不处理 Relation、Tree、Behavior 的业务语义。

外部系统需要两个稳定入口：

```text
CanUse(entity)
TryRequestDestroy(target, reason)
```

## Goals / Non-Goals

- Goals:
  - 用一个底层接口判断实体是否可被普通外部操作使用。
  - 用一个底层接口提交延迟删除请求。
  - 让上层系统依赖基础设施接口，而不是复制 `PendingDestroy` 判断。
- Non-Goals:
  - 不增加命令总线。
  - 不增加服务层。
  - 不增加通用验证框架。
  - 不改变 `DeferredDestroySystem` 的两阶段删除语义。
  - 不处理业务死亡、血量、行为状态。

## Decisions

- Decision: 接口放在 Destroy 基础设施附近。
  - Reason: `PendingDestroy`、`DestroyRequest`、`DestroyOnTick` 都属于当前 Destroy 基础设施；接口只依赖 Unity ECS 和 Destroy 组件。
- Decision: 第一版只提供静态方法。
  - Reason: 不需要状态、不需要注册、不需要新的系统或对象生命周期。
- Decision: `CanUse` 的语义只包含存储存在和非 PendingDestroy。
  - Reason: 业务合法性仍由各领域系统自己判断，例如 self edge、tree cycle。
- Decision: `TryRequestDestroy` 对不可用目标返回 false 且不创建 request。
  - Reason: 外部提交删除时不用重复判断，也不会对已经 PendingDestroy 的实体重复排队。

## Manual Verification

```text
1. 创建一个普通 entity，调用 CanUse，应返回 true
2. 给该 entity 添加 PendingDestroy，调用 CanUse，应返回 false
3. 对普通 entity 调用 TryRequestDestroy，应创建 DestroyRequest
4. 对 PendingDestroy entity 调用 TryRequestDestroy，应返回 false 且不创建 DestroyRequest
5. 通过 Relation / Tree request 操作 PendingDestroy 目标，应消费 request 但不修改权威事实
```
