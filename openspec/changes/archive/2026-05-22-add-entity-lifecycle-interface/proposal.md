# Change: 新增实体生命周期基础接口

## Why

外部系统现在需要在多个地方自行判断目标是否处于 `PendingDestroy`，也会在多个地方手写 `DestroyRequest` 创建逻辑。这个判断和删除提交属于最底层实体生命周期基础设施，不应该落到 Relation、Tree 或任何业务系统里。

## What Changes

- 新增最小实体生命周期接口，用一个地方判断实体是否可操作。
- 新增统一删除请求提交入口，用一个地方创建 `DestroyRequest`。
- Relation / Tree 等请求消费系统只调用基础设施接口，不拥有 `PendingDestroy` 判断规则。
- 不新增服务层、命令总线、验证框架或业务抽象。

## Impact

- Affected specs: `entity-lifecycle`
- Affected code: ECS Destroy 基础设施、RelationLifecycleSystem、TreeLifecycleSystem、EditMode tests
- Affected docs: Deferred Destroy Path、Relation Graph Path、Tree Path、Behavior VM Path
