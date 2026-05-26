# Grid 绌洪棿绱㈠紩鐩爣

## 鐩爣

Grid 妯″潡璐熻矗 2D 绂绘暎鏍间笘鐣岄噷鐨勭┖闂翠簨瀹炪€佸湴褰簨瀹炶竟鐣屽拰绌洪棿鏌ヨ瑙嗗浘銆?
瀹冭瑙ｅ喅锛?
```text
entity 鑷繁鍦ㄥ摢涓?cell
鍝簺 entity 浼氳鎸夊潗鏍囨煡璇㈠埌
鍝簺 entity 浼氶樆鎸¤繍鍔?鏅€氬瘑闆嗗湴褰㈡斁鍦ㄥ摢閲?绌哄矝鍧椼€佷紶閫佸甫銆侀櫡闃辩瓑鐗规畩鍦板潡濡備綍琛ㄨ揪
琛屼负鍚庢灉姹傝В濡備綍鐢?O(1 + k) 鐨勬柟寮忔寜 cell 鏌ュ眬閮ㄥ€欓€?```

杩欓噷鐨?`k` 鏄洰鏍?cell 鍐呭疄闄呰繑鍥炵殑 entity 鏁伴噺銆傛煡璇笉鑳芥瘡娆℃壂鎻忓叏鍥俱€?
## 鏍稿績缁撹

鎺ㄨ崘杈圭晫锛?
```text
鍔ㄦ€佸疄浣撶┖闂?= entity 涓婄殑鏉冨▉浜嬪疄
鏅€氬瘑闆嗗湴褰?= chunk entity + cell buffer 鐨勬潈濞佷簨瀹?绌洪棿鏌ユ壘 = 浠庢潈濞佷簨瀹炴壒閲忔瀯寤虹殑娲剧敓绱㈠紩
```

GridSpatialIndex 鏄綋鍓?tick 鐨勫彧璇荤┖闂村揩鐓э紝涓嶆槸鏉冨▉浜嬪疄銆?
## 鏉冨▉浜嬪疄

鍔ㄦ€?entity 鐨勭┖闂翠簨瀹烇細

```csharp
public struct GridPosition : IComponentData
{
    public int2 Value;
}

public struct GridQueryableTag : IComponentData
{
}

public struct GridBlockerTag : IComponentData
{
}

public struct GridLayer : IComponentData
{
    public int Value;
}
```

褰撳墠浠ｇ爜閲屽凡鏈?`GridPresenceTag`锛岀洰鏍囪涔変笂瀹冨簲琚悊瑙ｄ负 `GridQueryableTag`锛氬弬涓庣┖闂存煡璇紝鑰屼笉鏄崰鐢ㄦ牸瀛愩€傚悗缁鏋滈渶瑕佹敼鍚嶏紝蹇呴』閫氳繃 OpenSpec 鍋氬懡鍚嶈縼绉汇€?
鏅€氬瘑闆嗗湴褰㈢殑绌洪棿浜嬪疄锛?
```text
GridChunk entity
GridChunkCoord
GridTerrainCell buffer
```

`GridTerrainCell` 琛ㄨ揪鍩虹鍦板舰锛屼緥濡傛櫘閫氬湴闈€佹按銆佽櫄绌恒€乵ove cost銆乼errain flags 鍜屽厑璁歌繘鍏ョ殑 actor mask銆?
鐗规畩鍦板潡鎴栨湁鐙珛鐢熷懡鍛ㄦ湡鐨勭┖闂村璞′粛鏄櫘閫?entity锛?
```text
绌哄矝鍧?= GridPosition + GridQueryableTag + TerrainProvider
浼犻€佸甫 = GridPosition + GridQueryableTag + ConveyorDirection
闄烽槺 = GridPosition + GridQueryableTag + CellEffect
瑙掕壊 = GridPosition + GridQueryableTag + GridBlockerTag + ActorKind
```

浼犻€佸甫銆侀櫡闃卞拰鍦伴潰鏁堟灉鍙互鍙備笌绌洪棿鏌ヨ浣嗕笉闃绘尅绉诲姩銆?
## 娲剧敓绱㈠紩

GridSpatialIndex 浠庡綋鍓嶅彲鐢ㄧ殑 Grid facts 鎵归噺鏋勫缓锛?
```text
GridPosition + GridQueryableTag
-> GridSpatialIndex
-> cell / chunk -> entities
```

鏌ヨ鐩爣锛?
```text
GetEntitiesAt(cell) = O(1 + k)
HasAnyBlocker(cell) = O(1)
GetBlockersAt(cell) = O(1 + kb)
GetEntitiesInChunk(chunk) = O(1 + kc)
```

鍏朵腑 `kb` 鏄?blocker 鏁伴噺锛宍kc` 鏄?chunk 鍐呰繑鍥炴暟閲忋€?
绗竴鐗堝彲浠ョ敤 `NativeParallelMultiHashMap<CellKey, GridOccupantRecord>` 瀹炵幇銆傚悗缁珮鎬ц兘褰㈡€佹槸 chunked sorted arrays + cell summary / range锛?
```text
worldCell
-> chunkCoord + localCell
-> chunk record
-> localCell summary
-> occupant range / blocker range
```

## Tick 蹇収瑙勫垯

GridSpatialIndex 鏄?tick 蹇収銆?
鎺ㄨ崘娴佺▼锛?
```text
Tick N 寮€濮?-> GridSpatialIndex 琛ㄧず褰撳墠 GridPosition 蹇収
-> Resolver / 琛屼负鍚庢灉姹傝В鍙 GridSpatialIndex
-> Plan Arbitration 鍐冲畾鏈€缁堣鍒?-> Commit 缁熶竴鍐?GridPosition
-> TickEnd 鎴栦笅涓€娆℃巿鏉冪绾块噸寤?GridSpatialIndex
```

琛屼负鍚庢灉姹傝В杩囩▼涓笉鑳藉疄鏃朵慨鏀?GridSpatialIndex銆侰ommit 鎵嶈兘鍐?`GridPosition`銆侴ridSpatialIndex 閲嶅缓鍚庢墠琛ㄧず鏂颁綅缃€?
瀹炵幇鍙互鍏堝仛闃舵闅旂锛涘悗缁负浜?Job 骞惰鍜岃鍐欓殧绂伙紝鍙互鍗囩骇涓虹墿鐞嗗弻缂撳啿锛?
```text
ReadIndex
WriteIndex
Swap
```

## 鍦板舰涓庨樆鎸?
鍦板舰闃绘尅鍜屽疄浣撻樆鎸″垎寮€锛?
```text
鍦板舰闃绘尅 = GridTerrainCell / TerrainProvider
瀹炰綋闃绘尅 = GridBlockerTag
```

琛屼负鍚庢灉姹傝В / Placement 闇€瑕佺患鍚堝垽鏂細

```text
1. chunk terrain 鏄惁鍏佽 actor kind 杩涘叆
2. cell 涓婃槸鍚︽湁 TerrainProvider entity 瑕嗙洊鎴栬ˉ鍏呭湴褰?3. cell 涓婃槸鍚︽湁澶栭儴 GridBlockerTag entity
4. cell 涓婃槸鍚︽湁 CellEffect锛屼緥濡備紶閫佸甫銆侀櫡闃便€佸姞閫熷甫
```

鈥滃彧鏈夋煇绫?entity 鑳借繘鍏ユ櫘閫氬湴鍧椻€濆睘浜庤鍒欏眰璇诲彇 `ActorKind / MoveKind` 涓?`TerrainAllowedMask` 鍚庡仛鍒ゆ柇锛屼笉鍐欐鍦?Grid 绱㈠紩閲屻€?
## 缁勫悎浣撲笌澶氭牸杩愬姩

绗竴鐗堜笉闇€瑕佸崟涓?entity 鎸佹湁澶?cell footprint銆傚鏍肩粍鍚堜綋鐢卞涓?member entity 鍚勮嚜鎸佹湁 `GridPosition` 琛ㄨ揪銆?
琛屼负鍚庢灉姹傝В闈㈠缁勫悎浣撴椂锛?
```text
1. 灞曞紑 BodyMember 寰楀埌 movingSet
2. 璁＄畻 targetCells 骞跺幓閲?3. 瀵规瘡涓?targetCell 鏌?GridSpatialIndex
4. blockerCount 涓?0 鏃剁洿鎺ラ€氳繃瀹炰綋闃绘尅妫€鏌?5. blockerCount 澶т簬 0 鏃跺彧鏋氫妇璇?cell 鐨?blockers
6. blocker 灞炰簬 movingSet 鏃跺拷鐣ヨ嚜韬棫鏍硷紝鍚﹀垯浣滀负澶栭儴闃绘尅鎴?push candidate
```

鍥犳缁勫悎浣撶Щ鍔ㄦ鏌ョ洰鏍囧鏉傚害搴旀帴杩戯細

```text
O(target cell 鏁伴噺 + 鍛戒腑 cell 鐨勫眬閮ㄥ€欓€夋暟閲?
```

涓嶈兘閫€鍖栨垚鎸夌洰鏍?cell 鎵弿鍏ㄥ浘銆?
## Chunk

Grid 浣跨敤涓栫晫 cell 鍧愭爣浣滀负鏉冨▉鍧愭爣銆?
鎺ㄨ崘 chunk 璁＄畻锛?
```text
chunkCoord = floorDiv(worldCell, ChunkSize)
localCell = worldCell - chunkCoord * ChunkSize
```

蹇呴』鏀寔璐熷潗鏍囷紝涓嶈兘渚濊禆 C# 鏁存暟闄ゆ硶鐨勫悜闆舵埅鏂€?
绗竴鐗堟帹鑽?`ChunkSize = 32`锛屽悗缁闇€璋冨弬搴旈€氳繃 OpenSpec 鏄庣‘褰卞搷鑼冨洿銆?
## 璁捐杈圭晫

```text
cell 榛樿涓嶆槸 entity锛屽彧鏄?int2 鍧愭爣
chunk 鍙互鏄?entity锛岀敤浜庡湴褰€丄OI銆乨irty銆乻napshot 鍜岀敓鍛藉懆鏈?鐗规畩鍦板潡鍙互鏄?entity锛岀敤浜庣嫭绔嬬敓鍛藉懆鏈熴€佽涓恒€佸彲鐮村潖銆佸彲杩炴帴鎴栧彲鏌ヨ瀵硅薄
GridSpatialIndex 涓嶆槸鏉冨▉鏉ユ簮锛屽彲浠ヤ涪寮冨苟閲嶅缓
GridSpatialIndex 涓嶈礋璐ｈ繍鍔ㄥ悎娉曟€э紝鍙彁渚涘眬閮ㄥ€欓€?Grid 绯荤粺涓嶅啓 GridPosition 鐨勮繍鍔ㄧ粨鏋?Commit 鎴栧叿浣撹鍒欑郴缁熸墠鍐?GridPosition / terrain 鍙樻洿浜嬪疄
Resolver / 琛屼负鍚庢灉姹傝В / Cache 涓嶈兘鎶婃淳鐢熺储寮曞綋鎴愪簨瀹炴潵婧?```

## DoD

```text
鍙互閫氳繃 world cell 蹇€熸煡璇?queryable entities
鍚屼竴 cell 鍙互鏈夊涓?queryable entity
GridBlockerTag 鍙湪鍚屾椂鏈?GridPosition + GridQueryableTag 鏃跺弬涓庨樆鎸＄储寮?GridLayer + StableEntityId 鎻愪緵绋冲畾鎺掑簭
PendingDestroy / 涓嶅彲鐢?entity 涓嶈繘鍏ョ储寮?绱㈠紩鏌ヨ涓嶆寜 cell 鎵弿鍏ㄥ浘
绱㈠紩鍦ㄨ涓哄悗鏋滄眰瑙ｆ湡闂村彧璇?鏅€氬湴褰㈠拰鍔ㄦ€?entity 鍗犵敤浜嬪疄鍒嗙
绌哄矝鍧椼€佷紶閫佸甫銆侀櫡闃辩瓑鍙綔涓?queryable entity 琛ㄨ揪
chunk 璁＄畻鏀寔璐熷潗鏍?```

## 鑷姩娴嬭瘯鑼冨洿

```text
GridSpatialIndex_GetEntitiesAtCellReturnsOnlyMatchingCell
GridSpatialIndex_DoesNotIncludeNonQueryableEntity
GridSpatialIndex_DoesNotIncludePendingDestroyEntity
GridSpatialIndex_BlockerRequiresQueryableEntity
GridSpatialIndex_AllowsMultipleEntitiesInSameCell
GridSpatialIndex_SortsByLayerThenStableEntityId
GridSpatialIndex_NegativeCellUsesFloorDivChunk
GridSpatialIndex_RebuildProducesTickSnapshot
GridSpatialIndex_DoesNotWriteGridPosition
```

鍚庣画鍦板舰 chunk 娴嬭瘯锛?
```text
GridTerrainChunk_ReadsTerrainByWorldCell
GridTerrainChunk_SupportsNegativeChunkCoord
GridTerrainChunk_AllowedMaskControlsPlacementRule
GridTerrainProviderEntity_OverridesOrModifiesBaseTerrain
```

## 鎵嬪姩绔埌绔獙璇?
鎵嬪姩楠岃瘉涓嶆浛浠ｈ嚜鍔ㄦ祴璇曘€?
```text
1. 鍦ㄦ祴璇?world 涓垱寤轰袱涓悓 cell 鐨?queryable entity锛屼竴涓?blocker锛屼竴涓紶閫佸甫 entity銆?2. 閲嶅缓 GridSpatialIndex銆?3. 鎸?cell 鏌ヨ锛岀‘璁や袱涓?entity 閮借兘琚繑鍥炪€?4. 鏌ヨ blocker锛岀‘璁ゅ彧杩斿洖甯?GridBlockerTag 鐨?entity銆?5. 绉婚櫎浼犻€佸甫鐨?GridBlockerTag 鍚庣‘璁ゅ畠浠嶅彲鏌ヨ浣嗕笉闃绘尅銆?6. 鍒涘缓璐熷潗鏍?cell 鐨?entity锛岀‘璁?chunk/local cell 璁＄畻姝ｇ‘銆?7. 淇敼 entity 鐨?GridPosition 鍚庯紝鍦ㄧ储寮曢噸寤哄墠纭鏃у揩鐓т笉鍙橈紱閲嶅缓鍚庣‘璁ゆ柊浣嶇疆鍙煡銆?```
