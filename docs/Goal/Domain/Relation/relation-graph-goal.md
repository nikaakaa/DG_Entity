# 鍏崇郴鍥炬灦鏋勭洰鏍?
## 鐩爣

寤虹珛涓€濂楃敤浜庤涓轰紶鎾€佸姏浼犳挱銆佽繛鎺ヤ紶鎾€佺數璺紶鎾拰澶栭儴鍏崇郴娓呯悊鐨勫叧绯诲浘妯″瀷銆?
杩欏妯″瀷瑕佽В鍐筹細

```text
琛屼负涓嶈鍥哄畾缁戝畾鍒扮粍鍚堜綋鏍戦€掑綊
鎺ㄥ姩銆佸姏銆佺‖杩炴帴銆佺怀瀛愩€佹帴瑙︺€佺數璺彲浠ユ寜鍥句紶鎾?缁勫悎浣撴爲鍙礋璐ｅ己褰掑睘銆佸垹闄よ竟鐣屽拰淇濆瓨杈圭晫
鍥鹃亶鍘嗙粨鏋滃彲浠ヨ Body銆乀ree 鎴栧悗缁?Resolver 璇诲彇
鍒犻櫎缁撴瀯杈圭晫鏃惰兘鍙戠幇骞舵竻鐞嗚法杈圭晫鍏崇郴
```

## 鏍稿績缁撹

鍏崇郴绯荤粺鎸変笁灞傜悊瑙ｏ細

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

鍚箟锛?
```text
Tree 琛ㄨ揪寮哄綊灞炪€佸垹闄よ竟鐣屻€佷繚瀛樿竟鐣?Graph 琛ㄨ揪琛屼负浼犳挱銆佸姏浼犳挱銆佺‖杩炴帴銆佺怀瀛愩€佺數璺€佹帴瑙?Body 琛ㄨ揪琛屼负銆佷紶鍔涖€乸ush銆佷綅绉婚潰瀵圭殑浣滅敤鍗曚綅
```

Graph 鏄渶搴曞眰鏉冨▉杈逛簨瀹烇紝涓嶄繚鐣欓暱鏈?Group 姒傚康銆傞渶瑕佺紦瀛樻椂鐢卞叿浣撴ā鍧楁壙鎷咃紝渚嬪 Body 缁存姢 HardBody锛孴ree 鍚庣画缁存姢 subtree cache銆?
## Body 涓庤涓鸿竟鐣?
琛屼负璇锋眰鍙互浠?entity銆乼ree node銆乥ody 鎴?edge 鍙戣捣銆俻ush銆乫orce銆乵ove 绛夐渶瑕佷綔鐢ㄥ埌涓栫晫鐨勮姹傦紝鏈€缁堝簲瑙ｆ瀽鍒?Body銆?
```text
鍗曚釜 pushable entity -> SingleEntityBody
HardEdgeTag 杩為€氱粨鏋?-> HardBody
璺ㄦ爲浼犲姏 -> 娌?Relation Graph 浼犳挱鍒扮浉閭?Body
灞€閮ㄩ儴浠惰涓?-> 閫氳繃 BodyMember / Tree / GraphEdge 鏌ュ洖缁嗚妭
```

涓嶆槸锛?
```text
鎵€鏈夎涓洪粯璁や粠 Subject 鑷姩鍗囩骇鎴?group 琛屼负
鍗曚綋 entity 鍜岀粍鍚堝垰浣撳湪浼犻€掑眰璧颁袱濂楄矾寰?Tree 鐖跺瓙閫掑綊榛樿鍚炴帀琛屼负浼犳挱瑙勫垯
Graph 妯″潡鑷繁缁存姢 Body 鎴栨淳鐢?cache
```

Body 涓嶆浛浠?Tree ownership锛屼笉鏇夸唬 GraphEdge 杩炴帴浜嬪疄銆傚畠鏄敱缁撴瀯鍜屽叧绯讳簨瀹炵淮鎶ゅ嚭鏉ョ殑浣滅敤鍗曚綅銆?
## 鏉冨▉浜嬪疄

鍏崇郴鍥剧殑绗竴鎬т簨瀹炴槸 edge entity锛?
```text
GraphEdge(A, B)
涓氬姟 edge tag / data component
```

褰撳墠鏈€灏忕粍浠讹細

```csharp
public struct GraphEdge : IComponentData
{
    public Entity A;
    public Entity B;
}

public struct GraphIncidentEdge : IBufferElementData
{
    public Entity Edge;
}
```

褰撳墠涓氬姟 edge tags锛?
```text
StructureEdgeTag
HardEdgeTag
HealthEdgeTag
RopeEdgeTag
CircuitEdgeTag
ContactEdgeTag
DeleteBoundaryEdgeTag
```

鍚屼竴鏉?edge 鍙互鎸傚涓笟鍔?edge components銆備笉鍚屼笟鍔″鏋滈渶瑕佹柟鍚戙€侀暱搴︺€佺數闃汇€佺怀闀裤€佹帴瑙︽硶绾跨瓑鏁版嵁锛屽簲瀹氫箟鑷繁鐨?edge data component锛屼笉浣跨敤鍏变韩 enum / bitmask銆?
## 鐢熷懡鍛ㄦ湡涓庣储寮?
Graph 鐢熷懡鍛ㄦ湡鍙鐞嗕笁绫昏姹傦細

```text
GraphCreateRequest
GraphRetagRequest
GraphDestroyRequest
```

Graph create / retag 鍙啓 edge entity 涓婄殑 `GraphEdge` 鍜?edge tags銆侴raph destroy 閫氳繃 `EntityLifecycle.TryRequestDestroy` 杩涘叆 Deferred Destroy銆?
Graph incident index 鏄?endpoint 涓婄殑娲剧敓绱㈠紩锛?
```text
GraphIncidentEdge(Edge)
```

绱㈠紩鍙粠褰撳墠鍙敤 GraphEdge 閲嶅缓锛岃烦杩?PendingDestroy edge 鍜屼笉鍙敤 endpoint銆傜储寮曠敤浜庤娑堣垂鑰呮煡閭绘帴杈癸紝涓嶆槸鏂扮殑鏉冨▉浜嬪疄銆?
## DoD

```text
GraphEdge 鍙互琛ㄨ揪杩炴帴浜嬪疄
鍏蜂綋涓氬姟璇箟鐢?edge entity 涓婄殑 tag / data component 琛ㄨ揪
鍚屼竴鏉?edge 鍙互甯﹀涓笟鍔?edge components
鍙互鍒涘缓鍜屽垹闄?graph edge
鍙互淇敼宸叉湁 graph edge 鐨勪笟鍔?edge tags
鑷幆 GraphCreateRequest 浼氳娑堣垂浣嗕笉鍒涘缓 edge
鍒犻櫎 graph edge 閫氳繃 Deferred Destroy 寤惰繜鎻愪氦
PendingDestroy edge 涓嶈繘鍏ユ櫘閫?incident index
鍙互涓?endpoint 寤?GraphIncidentEdge index
Graph 涓嶅啓 Body銆乀ree 鎴栨棫 group cache 浜嬪疄
Tree membership 涓嶄細鑷姩鐢熸垚 GraphEdge
Unity TestFramework 瑕嗙洊鏍稿績瑙勫垯
鐢ㄦ埛瀹屾垚鎵嬪姩绔埌绔獙璇?```

## 鑷姩娴嬭瘯鑼冨洿

```text
CreateRequest_CreatesEdgeWithEdgeTags
GraphEdge_CanCarryMultipleEdgeTags
CreateRequest_ConsumesInvalidEndpointRequest
CreateRequest_ConsumesSelfLoopRequest
CreateRequest_ConsumesPendingEndpointRequest
DestroyRequest_EnqueuesDeferredDestroyForGraphEdge
DestroyRequest_ConsumesMissingEdgeRequest
DestroyRequest_ConsumesPendingEdgeRequestWithoutCreatingDestroyRequest
GraphRetagRequest_UpdatesTagsWithoutChangingEndpoints
GraphRetagRequest_PreservesHealthEdgeTagAsAuthority
GraphRetagRequest_ConsumesMissingEdgeRequestWithoutCreatingEdge
GraphRetagRequest_ConsumesPendingEdgeRequestWithoutChangingTags
GraphRetagRequest_ConsumesMalformedEdgeWithoutChangingTags
IncidentIndex_AddsEdgeToBothEndpointBuffers
IncidentIndex_ReplacesStaleBuffers
IncidentIndex_SkipsPendingDestroyEdge
IncidentIndex_SkipsEdgeWhenEndpointIsPendingDestroy
IncidentIndex_WaitsForActiveGameplayOrCleanupFlag
LifecycleSystem_WaitsForActiveGameplayFlag
GraphLifecycle_DoesNotCreateEdgeFromTreeMembershipAlone
```

## 鎵嬪姩绔埌绔獙璇?
```text
1. 鍒涘缓 A / B 涓や釜 entity銆?2. 鍒涘缓甯?HardEdgeTag 鐨?GraphCreateRequest(A, B)銆?3. 鎺ㄨ繘 ActiveGameplay锛岀‘璁ょ敓鎴?GraphEdge(A, B) 涓?edge 甯?HardEdgeTag銆?4. 鎺ㄨ繘 ActiveGameplay 鎴?Cleanup锛岃 GraphIncidentIndexBuildSystem 閲嶅缓绱㈠紩銆?5. 纭 A / B 鐨?GraphIncidentEdge buffer 閮藉寘鍚 edge銆?6. 瀵硅 edge 鍙?GraphDestroyRequest銆?7. 鎺ㄨ繘 ActiveGameplay锛屽啀鎺ㄨ繘 Cleanup銆?8. 纭 edge 杩涘叆 PendingDestroy 鍚庝笉鍐嶅嚭鐜板湪 A / B 鐨?GraphIncidentEdge buffer 涓€?```

## 鏆備笉澶勭悊

```text
瀹屾暣 rope 姹傝В
瀹屾暣鐢佃矾鍔熺巼璁＄畻
瀹屾暣 motion island 鐗╃悊姹傝В
杩愯鏃惰嚜瀹氫箟鏃犻檺鍏崇郴绫诲瀷
Burst / Job 鎬ц兘浼樺寲
GraphEdge 涓庣幇鏈?Tree 閾捐〃鐨勫叏闈㈣縼绉?GraphTraversal resolver / Scope 浠茶
```
