## 1. 基础设施接口

- [x] 1.1 新增实体可操作判断接口。
- [x] 1.2 新增统一删除请求提交接口。
- [x] 1.3 确保接口不依赖 Relation / Tree / Behavior。

## 2. 接入点

- [x] 2.1 RelationLifecycleSystem 使用基础设施接口判断 endpoint / edge。
- [x] 2.2 RelationLifecycleSystem 使用基础设施接口提交 DestroyRequest。
- [x] 2.3 TreeLifecycleSystem 使用基础设施接口判断外部 request 目标。

## 3. Tests

- [x] 3.1 增加 EditMode 测试覆盖 CanUse。
- [x] 3.2 增加 EditMode 测试覆盖 TryRequestDestroy。
- [x] 3.3 增加 EditMode 测试覆盖 Relation pending target request 被消费但不生效。
- [x] 3.4 增加 EditMode 测试覆盖 Tree pending target request 被消费但不生效。
- [x] 3.5 运行 Unity EditMode 测试。

## 4. Documentation / Validation

- [x] 4.1 更新 Path 文档。
- [x] 4.2 运行 Path dependency checker。
- [x] 4.3 运行 `openspec validate add-entity-lifecycle-interface --strict --no-interactive`。
