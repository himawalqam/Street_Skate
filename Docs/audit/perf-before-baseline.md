# 《禁忌力学》20 关 Prefab 指纹基线（before）

- 采集器：`perf_stage_fingerprint.py v1.0.1`｜归一化 `n2`｜排除白名单 `ew2`
- 采集时间：2026-12-03T16:00:34+08:00｜Git HEAD：`41766426f7f76dd8422ba2bab8dccc40bf8357cf`
- 方法：离线只读解析 .prefab/.unity/.asset/.meta/.cs.meta 文本；不打开 Unity、不修改 Assets
- 关卡数：20｜公共 Prefab：8｜关卡 Definition：20
- 所有数值均为 **离线实测**（文本解析），非运行时测量；优化收益一律标注「估算，未构建实测」

## 总指纹

```
overallFingerprint = 9becab4d4cdc1b35a84dfade8248e734ede9fae2f2961220bacdd658035718de
```

| 层 | 全局 sha256 |
| --- | --- |
| L1 | `db6678ef62df19d26787e7f1875071a62571ae089410288c6894d532c653a9d6` |
| L2 | `7eaa91fcee440f2ec7e5bef2bb654f8c2a4c161479c785c44cabfd450850920e` |
| L3 | `e537648152c55d3c12293324fe208ed430a8d1177efcbf3683bbea42aa0cfc06` |
| L4 | `638e0cb81223927d2d81bfc3c788d1743f56fd2aab28d2b2b75c45125d314d95` |
| L5 | `0eeda757b6696fdb2253020e3a64bc4d4235a861efe33893e6ba9cd2cc1f0196` |
| L6 | `047c2742e09b7b5663b2034af998f7153b2029afb265caf5ac6161c5d721a684` |
| L7 | `0c8d226b12bc385c23270b4c14cb5015b88760718cc0de683655d2a54fbcd580` |
| L8 | `37c8ae1d7caf589d200add843106d4c9a75f89f333590a784880ae5c20455a88` |

> 总指纹 = sha256(8 个全局层哈希按层序拼接)；每关另有独立层哈希与关级指纹（见 json）。

## 逐关数值表（离线实测）

| 关 | 字节 | GO | Transform | MonoBehaviour | SpriteRenderer | Tilemap | Collider2D | 唯一guid | SrcPrefab | 主要机关 | 关级指纹(前12) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| 01_FIRSTPUSH | 1477599 | 235 | 237 | 14 | 114 | 32 | 43 | 52 | 2 | RooftopLandingSwitch.cs x2, RooftopStreetLineCrossing.cs x1, RooftopDistrictArt.cs x1, 76c392e4 x1 | `e8f537bfa18f` |
| 02_RAILSCHOOL | 2623834 | 513 | 528 | 47 | 293 | 57 | 78 | 70 | 15 | HazardTrigger.cs x10, SkateboardHazard.cs x7, FallingObjectHazard.cs x4, RooftopLoopTrack.cs x2 | `8c803aac3195` |
| 03_ROOFTOPSTEPS | 3021005 | 562 | 580 | 51 | 344 | 53 | 78 | 72 | 18 | HazardTrigger.cs x11, SkateboardHazard.cs x9, FallingObjectHazard.cs x7, RooftopStampBridge.cs x2 | `394ee7cfced3` |
| 04_MORNINGCIRCUIT | 2997294 | 602 | 618 | 51 | 370 | 54 | 75 | 71 | 16 | HazardTrigger.cs x12, FallingObjectHazard.cs x6, RooftopLoopTrack.cs x4, ElectricArcHazard.cs x4 | `a20f69ec0aa1` |
| 05_LOADINGDOCKS | 2914538 | 576 | 592 | 47 | 349 | 57 | 72 | 70 | 16 | HazardTrigger.cs x12, ElectricArcHazard.cs x6, SkateboardHazard.cs x5, FallingObjectHazard.cs x3 | `c23547f5bbef` |
| 06_CRANEYARD | 3221752 | 608 | 624 | 48 | 375 | 55 | 73 | 75 | 16 | HazardTrigger.cs x11, CraneHazard.cs x7, FallingObjectHazard.cs x4, SkateboardHazard.cs x3 | `61f33b9e9472` |
| 07_SCAFFOLDLINE | 4574918 | 928 | 952 | 68 | 617 | 66 | 146 | 76 | 24 | HazardTrigger.cs x17, SteamHazard.cs x10, SkateboardHazard.cs x9, RooftopLift.cs x7 | `9c473cda1164` |
| 08_SHIFTCHANGE | 3259888 | 822 | 843 | 79 | 541 | 57 | 130 | 76 | 21 | RooftopBreakawayDeck.cs x20, HazardTrigger.cs x15, FallingObjectHazard.cs x7, SteamHazard.cs x7 | `888d23c9774a` |
| 09_WATERFRONT | 4237695 | 826 | 858 | 96 | 503 | 83 | 135 | 77 | 32 | RooftopMaintenanceTrolley.cs x24, HazardTrigger.cs x19, SkateboardHazard.cs x11, FallingObjectHazard.cs x8 | `73bf8161861c` |
| 10_BREAKWATER | 4400974 | 1013 | 1043 | 88 | 653 | 88 | 115 | 80 | 30 | HazardTrigger.cs x20, RooftopCrouchDuct.cs x15, ElectricArcHazard.cs x9, SkateboardHazard.cs x9 | `f587ec33cb5b` |
| 11_CONTAINERROOFS | 4300732 | 1022 | 1049 | 83 | 672 | 79 | 137 | 81 | 27 | HazardTrigger.cs x20, RooftopBrakeBridge.cs x12, CraneHazard.cs x8, FallingObjectHazard.cs x7 | `abdb92e88a42` |
| 12_HARBORCIRCUIT | 4286602 | 1131 | 1160 | 93 | 699 | 75 | 104 | 76 | 29 | HazardTrigger.cs x23, RooftopUpdraft.cs x18, SteamHazard.cs x11, FallingObjectHazard.cs x7 | `9235a1bfb3e5` |
| 13_AMBERLINE | 3758801 | 996 | 1021 | 75 | 664 | 61 | 157 | 82 | 25 | HazardTrigger.cs x18, RooftopGrindInterlock.cs x10, ElectricArcHazard.cs x7, SkateboardHazard.cs x6 | `99b36048517d` |
| 14_SUNSETRELAY | 4340704 | 1004 | 1037 | 104 | 660 | 77 | 151 | 83 | 33 | HazardTrigger.cs x24, RooftopSpringPlate.cs x22, SteamHazard.cs x8, SkateboardHazard.cs x7 | `e090e1b12279` |
| 15_LONGSHADOWS | 5447064 | 1159 | 1198 | 105 | 771 | 93 | 131 | 88 | 39 | HazardTrigger.cs x23, SkateboardHazard.cs x13, RooftopStuntBeacon.cs x12, CraneHazard.cs x7 | `bd3bcca40f20` |
| 16_LASTLIGHT | 10064060 | 2394 | 2453 | 195 | 1616 | 161 | 362 | 98 | 59 | HazardTrigger.cs x40, SkateboardHazard.cs x15, FallingObjectHazard.cs x14, ElectricArcHazard.cs x14 | `8030a6131f64` |
| 17_NEONENTRY | 10841609 | 2336 | 2391 | 189 | 1571 | 162 | 349 | 98 | 55 | HazardTrigger.cs x38, SteamHazard.cs x15, RooftopLift.cs x12, ElectricArcHazard.cs x12 | `8766c038ab1d` |
| 18_NIGHTFREIGHT | 10222616 | 2366 | 2424 | 194 | 1595 | 162 | 367 | 98 | 58 | HazardTrigger.cs x39, SkateboardHazard.cs x18, FallingObjectHazard.cs x15, RooftopLift.cs x12 | `1d5552e99fe9` |
| 19_SKYLINERELAY | 10892822 | 2393 | 2449 | 189 | 1609 | 166 | 348 | 98 | 56 | HazardTrigger.cs x38, SkateboardHazard.cs x16, ElectricArcHazard.cs x13, SteamHazard.cs x11 | `5b1d75ad8c52` |
| 20_MIDNIGHTRUN | 10597335 | 2357 | 2415 | 190 | 1585 | 162 | 356 | 98 | 58 | HazardTrigger.cs x37, FallingObjectHazard.cs x15, SkateboardHazard.cs x15, SteamHazard.cs x11 | `c4fd40cbb884` |

## 公共 Prefab / 首页场景（离线实测）

| 对象 | 字节 | GO | MB | SR | 唯一guid | 指纹(前12) |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| StreetSkate/Campaign/Hazards/Crane Hazard.prefab | 60252 | 25 | 10 | 6 | 9 | `4a9ec788dc33` |
| StreetSkate/Campaign/Hazards/Electric Arc Hazard.prefab | 167072 | 21 | 10 | 2 | 9 | `4e6af944a2bc` |
| StreetSkate/Campaign/Hazards/Falling Object Hazard.prefab | 44332 | 18 | 10 | 2 | 12 | `099e4668a748` |
| StreetSkate/Campaign/Hazards/Pooled Hazard Projectile.prefab | 2398 | 1 | 0 | 1 | 1 | `217288181d4d` |
| StreetSkate/Campaign/Hazards/Skateboard Hazard.prefab | 41795 | 17 | 10 | 1 | 10 | `3ace85c52e28` |
| StreetSkate/Campaign/Hazards/Steam Hazard.prefab | 284656 | 23 | 10 | 4 | 9 | `bce7130ded28` |
| StreetSkate/Campaign/Shared/Campaign HUD.prefab | 514724 | 204 | 243 | 0 | 32 | `4a7d5c67260d` |
| StreetSkate/Campaign/Shared/Player.prefab | 40942 | 16 | 1 | 13 | 12 | `0746fbfab248` |
| Assets/Scenes/ForbiddenMechanicsHome.unity | 252462 | 102 | 125 | 0 | 28 | `83ad0b29b5ff` |

## 引用完整性（离线实测）

| 指标 | 值 |
| --- | ---: |
| `.meta` guid 全集 | 503 |
| 扫描文件数 | 29 |
| guid 引用总处数 | 68758 |
| 未解析 guid 个数 | 23 |
| 未解析引用处数 | 6454 |

> after 的未解析 guid 集合必须是 before 的子集；离线不判定真断链（需 Editor 侧白名单）

| 未解析 guid | 出现次数 |
| --- | ---: |
| `a97c105638bdf8b4a8650670310a4cd3` | 5844 |
| `fe87c0e1cc204ed48ad3b37840f39efc` | 243 |
| `5f7201a12d95ffc409449d95f23cf332` | 107 |
| `4e29b1a8efbd4b44bb3f3716e73f07ff` | 45 |
| `76c392e42b5098c458856cdf6ecaaaa1` | 21 |
| `4f231c4fb786f3946a6b90b886c48677` | 21 |
| `1344c3c82d62a2a41a3576d8abb8e3ea` | 20 |
| `86710e43de46f6f4bac7c8e50813a599` | 20 |
| `073797afb82c5a1438f328866b10b3f0` | 20 |
| `45e653bab7fb20e499bda25e1b646fea` | 19 |
| `f453f694addf4275988fac205bc91968` | 19 |
| `ac0b09e7857660247b1477e93731de29` | 19 |
| `6ad980451443d70438faac0bc6c235a0` | 19 |
| `72ece51f2901e7445ab60da3685d6b5f` | 19 |
| `306cc8c2b49d7114eaa3623786fc2126` | 5 |
| `a79441f348de89743a2939f4d699eac1` | 3 |
| `0cd44c1031e13a943bb63640046fad76` | 2 |
| `dc42784cf147c0c48a680349fa168899` | 2 |
| `59f8146938fff824cb5fd77236b75775` | 2 |
| `3245ec927659c4140ac4f8d17403cc18` | 1 |
| `2a4db7a114972834c8e4117be1d82ba3` | 1 |
| `3312d7739989d2b4e91e6319e9a96d76` | 1 |
| `1aa08ab6e0800fa44ae55d278d1423e3` | 1 |

## 关卡定义主表（离线实测）

- 文件：`StreetSkate/Campaign/Rooftop Campaign.asset`｜sha256 `2b5da24cd17bb34b90473ff0e69b8f081a01504f55d6113bbfec4b5a604e970d`｜关卡数 20｜`unlockAllLevels: True`
- twoStars 前 4：[2100, 5800, 8000, 9200]｜threeStars 前 4：[3800, 10100, 13800, 15700]

## 关卡 → Prefab 映射（离线实测）

| stageId | stagePrefabGuid | 文件 |
| --- | --- | --- |
| 01_FIRSTPUSH | `e3a39bf4ddd3e904e9383ebfc6a3965d` | StreetSkate/Resources/Campaign Stages/01_FIRSTPUSH.asset |
| 02_RAILSCHOOL | `42fd4ee2bd7776e4594c71f34a23e512` | StreetSkate/Resources/Campaign Stages/02_RAILSCHOOL.asset |
| 03_ROOFTOPSTEPS | `6caf26b10ac392644bcf21ba8114d99d` | StreetSkate/Resources/Campaign Stages/03_ROOFTOPSTEPS.asset |
| 04_MORNINGCIRCUIT | `069eea2c837991748a9f8f303606495f` | StreetSkate/Resources/Campaign Stages/04_MORNINGCIRCUIT.asset |
| 05_LOADINGDOCKS | `256ec22f2e96e9f4abd6a8ed5a115289` | StreetSkate/Resources/Campaign Stages/05_LOADINGDOCKS.asset |
| 06_CRANEYARD | `7e94778ef2f7757448ef2039f7633088` | StreetSkate/Resources/Campaign Stages/06_CRANEYARD.asset |
| 07_SCAFFOLDLINE | `d7ffae69c71a68f4788755f25e0d03ac` | StreetSkate/Resources/Campaign Stages/07_SCAFFOLDLINE.asset |
| 08_SHIFTCHANGE | `8f5c5ee9211e4304397550a5ae398b1c` | StreetSkate/Resources/Campaign Stages/08_SHIFTCHANGE.asset |
| 09_WATERFRONT | `cb866c6bbd722ab44b842137301d6b58` | StreetSkate/Resources/Campaign Stages/09_WATERFRONT.asset |
| 10_BREAKWATER | `f88905cc738b1844ab57a8c0355ab9f9` | StreetSkate/Resources/Campaign Stages/10_BREAKWATER.asset |
| 11_CONTAINERROOFS | `b7825500a84aa9249b437dd09c5376cb` | StreetSkate/Resources/Campaign Stages/11_CONTAINERROOFS.asset |
| 12_HARBORCIRCUIT | `3b58c2643b4656a4fb2dc6921ce38c00` | StreetSkate/Resources/Campaign Stages/12_HARBORCIRCUIT.asset |
| 13_AMBERLINE | `68292a7f2049504488da01deedbd6430` | StreetSkate/Resources/Campaign Stages/13_AMBERLINE.asset |
| 14_SUNSETRELAY | `98af2913cca05cb4eabab829fb8584cf` | StreetSkate/Resources/Campaign Stages/14_SUNSETRELAY.asset |
| 15_LONGSHADOWS | `b04ba1b09629a5a4cafef70d18c8d6ea` | StreetSkate/Resources/Campaign Stages/15_LONGSHADOWS.asset |
| 16_LASTLIGHT | `5344c416e3d39b14fa4aff526a9daa54` | StreetSkate/Resources/Campaign Stages/16_LASTLIGHT.asset |
| 17_NEONENTRY | `eeb8ede75b1c4aa4687ceb73b07cc609` | StreetSkate/Resources/Campaign Stages/17_NEONENTRY.asset |
| 18_NIGHTFREIGHT | `6a9bbde54c9096445acfbefcdb829189` | StreetSkate/Resources/Campaign Stages/18_NIGHTFREIGHT.asset |
| 19_SKYLINERELAY | `7fdaa4079fc772a4c9ebb432b94f2c04` | StreetSkate/Resources/Campaign Stages/19_SKYLINERELAY.asset |
| 20_MIDNIGHTRUN | `335544a1980b88e44914106b9022537f` | StreetSkate/Resources/Campaign Stages/20_MIDNIGHTRUN.asset |

## 使用方式

```bash
# 改动后重采（同一采集器 / 同一归一化规则）
python Docs/audit/perf_stage_fingerprint.py --label after
# 生成差异报告
python Docs/audit/perf_stage_fingerprint.py --compare before after
```

任何差异都必须对应一张已批准的变更单；无变更单差异一律判 REGRESSION。

## 已知口径说明

- 本工程 MeshCompression 开启：m_VertexData._typelessdata 与 m_IndexBuffer 为空，几何数据位于 m_CompressedMesh.m_Vertices/m_Triangles.m_Data；L6 对原始声明 + 压缩几何 hex + 文件字节 sha256 做组合指纹
- L5 使用『层级路径 + 本地坐标』而非世界坐标（离线不做矩阵变换，避免臆造）
- 浮点统一量化 1e-4（比颜色 1/255 更严格）；含 guid 的引用保留 `guid:fileID`；纯 `{fileID:N}` 归一化为 `@GO:对象路径`。
- 计入 `--- !u!<cls> &<fid> stripped` 剥离块（PrefabInstance 引用）；因此 Transform/MonoBehaviour 计数可能略高于不含 stripped 的手工统计，以本采集器为准。n1/ew1 因遗漏此类块已废弃。
