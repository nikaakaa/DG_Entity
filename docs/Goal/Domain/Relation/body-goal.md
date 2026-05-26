# Body 鏋舵瀯鐩爣

## 鐩爣

Body 鏄笘鐣岄噷鐨勫彲浣滅敤鍗曚綅銆?
瀹冭В鍐筹細

```text
鍗曚釜鍙?pushable 瀹炰綋鍜岀粍鍚堝垰浣撳湪琛屼负銆佷紶鍔涖€乸ush銆佷綅绉讳腑璧板悓涓€绉嶈涔?琛屼负灞備笉闇€瑕佸尯鍒嗗崟浣?entity 鍜岀粍鍚?group
缁撴瀯褰㈡垚鍚庯紝涓栫晫閲屽瓨鍦ㄥ彲琚綔鐢ㄧ殑 Body entity
Body 鏈夊畬鏁寸敓鍛藉懆鏈燂紝鑰屼笉鏄竴娆¤姹傞噷鐨勪复鏃惰В鏋愮粨鏋?Subject 涓嶅啀浣滀负鐙珛棰嗗煙姒傚康瀛樺湪
```

## 鏍稿績缁撹

```text
Entity = 鍘熷瓙浜嬪疄瀵硅薄
Tree = ownership / 淇濆瓨杈圭晫 / 鍒犻櫎杈圭晫
Graph = 杩炴帴浜嬪疄 / 浼犳挱璺緞
Body = 琛屼负銆佷紶鍔涖€乸ush銆佷綅绉荤湅鍒扮殑浣滅敤鍗曚綅
```

Body 鍙互浠ｈ〃锛?
```text
鍗曚釜 pushable entity
HardEdgeTag 杩為€氬舰鎴愮殑缁勫悎鍒氫綋
鏈潵 Tree subtree 褰㈡垚鐨勫彲绉诲姩缁撴瀯
鏈潵 Contact / Circuit / Rope 绛変笟鍔″舰鎴愮殑浣滅敤鍗曚綅
```

## 娉涘瀷 Body Scope

鐩爣璇箟涓紝Body 涓嶆槸鍏ㄥ眬鍞竴鐨勪竴濂楁垚鍛樿鍥撅紝鑰屾槸鎸夎涓轰綔鐢ㄨ涔夊垎 scope 鐨勪綔鐢ㄥ崟浣嶏細

```text
Body<TScope>
```

`TScope` 琛ㄧず琛屼负灞備細娑堣垂鐨勬渶灏忎綔鐢ㄥ崟浣嶈涔夛紝渚嬪锛?
```text
RigidBodyScopeTag
HealthBodyScopeTag
```

鍚屼竴涓?entity 鍙互鍚屾椂灞炰簬涓嶅悓 scope 鐨?Body锛?
```text
A 灞炰簬 Body<RigidBodyScopeTag>
A 灞炰簬 Body<HealthBodyScopeTag>
```

鍚屼竴涓?entity 鍦ㄥ悓涓€涓?scope 涓嬪彧鑳藉睘浜庝竴涓?Body锛?
```text
A 涓嶈兘鍚屾椂灞炰簬涓や釜 Body<RigidBodyScopeTag>
```

`TScope` 绫诲瀷搴旇惤鍦?Domain 鍏叡 Body scope 濂戠害涓€侭ehavior 鍙互娑堣垂杩欎簺 scope 绫诲瀷骞跺０鏄庤姹傜洰鏍囷紝浣?Body lifecycle 涓嶅弽鍚戜緷璧?Service / Behavior 绋嬪簭闆嗐€?
## 鐢熷懡鍛ㄦ湡

Body 鏄?ECS entity锛屽叿鏈夊畬鏁寸敓鍛藉懆鏈燂細

```text
鍒涘缓 Body
鍐欏叆 BodyMember buffer
鏇存柊 Body 鎴愬憳
鍚堝苟 Body
鎷嗗垎 Body
閿€姣?Body
浜х敓 Body lifecycle result / event
```

Body 涓嶆槸 Tree ownership锛屼篃涓嶆槸 GraphEdge 鏉冨▉浜嬪疄銆傚畠鍙互鐢?Tree / Graph / Contact 绛変簨瀹炴淳鐢熷拰缁存姢锛屼絾琛屼负銆佷紶鍔涘拰浣嶇Щ绯荤粺闈㈠悜 Body 浣滀负鎵ц鍗曚綅銆?
鍥犳锛?
```text
Tree 璐熻矗璋佸睘浜庤皝銆佷繚瀛樿竟鐣屻€佸垹闄よ竟鐣?Graph 璐熻矗璋佽繛鎺ヨ皝銆佹部鍝簺杈逛紶鎾?Body 璐熻矗褰撳墠浠€涔堜笢瑗夸綔涓轰竴涓暣浣撹浣滅敤
```

## 鎴愬憳瑙勫垯

Body 涓嬬殑鎴愬憳鏄疄浣擄細

```text
Body entity
-> BodyMember(Entity)
```

`BodyMember` 涓嶉渶瑕佹寜 scope 娉涘瀷鍖栥€俿cope 鐢?Body entity 涓婄殑 `BodyTag<TScope>` 琛ㄨ揪锛屾垚鍛?buffer 鍙褰?entity銆?
鍗曚釜 pushable 瀹炰綋涔熷簲鏈夊崟浣?Body锛?
```text
Body<RigidBodyScopeTag>
-> BodyMember(A)
```

Rigid relation 褰㈡垚鐨勭粍鍚?Body锛?
```text
Body<RigidBodyScopeTag>
-> BodyMember(A)
-> BodyMember(B)
-> BodyMember(C)
```

浼犲姏銆乸ush銆佷綅绉荤湅鍒扮殑鏄?Body锛岃€屼笉鏄垎鍙夊鐞?entity / group銆?
## Source 涓?Edge 瑙勫垯

entity 渚?source tag 瀹氫箟鎴愬憳璧勬牸锛?
```text
BodySourceTag<TScope>
```

edge 渚т笟鍔?tag 瀹氫箟浼犳挱瑙勫垯锛?
```text
HardEdgeTag / HealthEdgeTag / RopeEdgeTag
```

Body lifecycle 璇诲彇 source 涓?edge 浜嬪疄锛宮aterialize 瀵瑰簲 scope 鐨?Body锛?
```text
BodySourceTag<RigidBodyScopeTag> + GraphEdge(A, B) + HardEdgeTag
-> A 鍜?B 鍦?RigidBodyScopeTag 涓嬭繛閫?-> Body<RigidBodyScopeTag>
```

濡傛灉鍚庣画瑕佹妸 `HardEdgeTag` 鏀规垚鏇村噯纭殑 `RigidEdgeTag`锛岄渶瑕侀€氳繃鐙珛 OpenSpec 澶勭悊鍛藉悕杩佺Щ銆?
濡傛灉 edge 杩炴帴鍒版病鏈?`BodySourceTag<TScope>` 鐨?entity锛岃 scope 鐨勪紶鎾湪杩欓噷鎴柇锛屼笉浼氳嚜鍔ㄦ妸鏃?source 鐨?entity 鎷夎繘 Body銆?
edge tag 涓嶇瓑浜?`TScope`銆俙TScope` 鏄涓轰綔鐢ㄥ崟浣嶈涔夛紝edge tag 鏄?Graph 涓婄殑鍏崇郴浜嬪疄銆傛煇涓?`TScope` 鍙互閫夋嫨璇诲彇涓€绫绘垨澶氱被 edge tag锛屼絾杩欎釜鏄犲皠蹇呴』鐢卞叿浣?Body scope lifecycle / policy 鏄庣‘澹版槑銆?
## 琛屼负杈圭晫

琛屼负璇锋眰鍙互浠?entity銆乼ree node銆乥ody 鎴?edge 涓哄叆鍙ｏ紝浣?push / force / move 绛夐渶瑕佷綔鐢ㄥ埌涓栫晫鐨勮涓烘渶缁堝簲瑙ｆ瀽鍒?Body銆?
```text
Behavior Request
-> Actor / Caster
-> Target
-> Intent
-> Propagation / Boundary / Params
-> Resolve Target to Body or Bodies
-> Solver / Commit 鍐欎簨瀹?```

Body 涓嶆浛浠?Actor銆傞潪鐗╃悊琛屼负涓讳綋鍙互浠嶇劧鏄櫘閫?entity / tree node / behavior runtime owner銆?
## 鐪熸澶嶆潅鐐?
Body 鏂瑰悜鎺ュ彈浠ヤ笅澶嶆潅搴︼細

```text
Hard relation 鏂板鏃?Body 鍚堝苟
Hard relation 绉婚櫎鏃?Body 鎷嗗垎
Body 鍚堝苟 / 鎷嗗垎鍚庣殑鐘舵€佽縼绉?绛夊緟涓殑琛屼负缁撴灉濡備綍鍥為摼鍒版柊 Body
琛ㄧ幇灞傚浣曡窡闅?Body identity
灞€閮ㄩ儴浠惰涓哄浣曢€氳繃 Tree / member / edge 鏌ュ洖缁嗚妭
```

杩欎簺澶嶆潅搴︿笉鍐嶇敤 Subject 鎴栦复鏃?group cache 鎺╃洊锛岃€屽簲鐢?Body lifecycle 鍜?resolver 閫愭鎵挎媴銆?
## DoD

```text
鏂板 Body<TScope> entity 缁勪欢鍜?BodyMember buffer
鍗曚釜鍙綔鐢ㄥ疄浣撹兘鎸?TScope 鎷ユ湁鍗曚綋 Body
Rigid / Health 绛?scope 鑳芥寜鍚勮嚜 source 涓?edge 瑙勫垯褰㈡垚 Body
鍚屼竴 entity 鍦ㄥ悓涓€ TScope 涓嬫渶澶氬睘浜庝竴涓?Body
鍚屼竴 entity 鍙湪涓嶅悓 TScope 涓嬪睘浜庝笉鍚?Body
Body 鍚堝苟鍜屾媶鍒嗘湁鏄庣‘ scope 鍙瘑鍒殑浜嬩欢鎴栫粨鏋?Unity Entities closed generic component 鏈夋樉寮忔敞鍐岋紝閬垮厤杩愯鏈?TypeManager 鏃犳硶璇嗗埆
琛屼负璇锋眰涓嶅啀渚濊禆 Subject 姒傚康
Grid 浣嶇Щ鍙互浣滅敤浜?BodyMember 闆嗗悎
浼犲姏鍜?push 鍙互鎶婂崟浣?Body 涓庣粍鍚?Body 褰撲綔鍚岀被鍗曚綅
Body 涓嶆敼鍙?Tree ownership
Body 涓嶇粫杩?GraphEdge 鏉冨▉浜嬪疄
Unity TestFramework 瑕嗙洊鏍稿績鐢熷懡鍛ㄦ湡瑙勫垯
鐢ㄦ埛瀹屾垚鎵嬪姩绔埌绔獙璇?```

## 鏆備笉澶勭悊

```text
瀹屾暣杩炵画鐗╃悊
瀹屾暣 rope 姹傝В
瀹屾暣鐢佃矾鍔熺巼姹傝В
澶嶆潅 Body 鐘舵€佽縼绉荤瓥鐣?缃戠粶鍚屾鍜屽洖婊?Burst / Job 鎬ц兘浼樺寲
```
