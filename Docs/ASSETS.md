# Meshy 资产记录 · v3（含 v2 角色绑定与动作）

本项目「灰烬边关 / Emberwatch」是原创奇幻世界观。v1 用 Meshy 生成 5 个静态角色；v2 在同一批模型上增加 Meshy 骨骼绑定与动作，并把场景改成原创的「青玉 + 象牙白 + 金 + 蓝水晶」明亮奇幻 MOBA 风格。**没有使用或复制《王者荣耀》的地图、名称或美术资产。**

完整任务记录在 `ArtSource/Characters/<id>/`；角色概念图在 `ArtSource/Concept/`；v3 地图美术源文件在 `ArtSource/MapV2/`。

## 0. v3 新增：高精度地图美术（树木、建筑、路面）

为了达到「王者荣耀式」的树木、建筑与路面观感，v3 **停止用基础几何体堆细节**，改为用 Meshy 生成概念图，再以 `meshy-smart-topology-latest`（三角拓扑）、`meshy-n1` 2K 基础色把四个主道具做成高精度 3D，并生成两张手绘材质。**全部为原创设计；没有使用或复制《王者荣耀》的具体素材、地图或名称。** 结果是原创程序化/生成式美术中更接近高端 MOBA 观感的一版，不等于商业成品的完整还原。

| 资产 | 概念/纹理任务 ID | 3D 任务 ID | 三角面 | 2K 贴图 / 效果 |
|---|---|---|---:|---|
| 玉华花树 `TreeBlossom` | `01a2b5f0-90a5-7295-bbf8-87dc05d162e1`（4） | `01a2b5f0-f228-77c9-8bb0-f78ce87ced1d`（20） | 21,642 | 1 × 2048²，枝干/分层树冠/花与垂灯；12 棵环绕地图 |
| 玉阙天门 `Gate`（v3 初版；随后被用户指定素材替换） | `01a2b5f1-8cb8-72ed-8907-e05a767bcdc6`（4） | `01a2b5f2-00ca-7606-abaf-87398a111922`（20） | 21,961 | 1 × 2048²，象牙白石柱、青瓦飞檐、金脊、红幡与琥珀顶珠；已从 Unity Resources 移除，源文件保留 |
| 星渊水晶圣坛 `Nexus` | `01a2b5f3-11a2-7226-895c-a18c9216e8f5`（4） | `01a2b5f3-79f3-7472-98ae-76d8ffe171ce`（20） | 21,597 | 1 × 2048²，白石刻花基座、金绿浮雕、蓝色晶簇与金环；替换旧程序化传送门 |
| 莲华塔座 `Pedestal` | `01a2b5f4-3f3f-77e7-a17c-6f031d538c85`（4） | `01a2b5f4-a756-72c9-a8e2-76070d3b19b0`（20） | 9,563 | 1 × 2048²，白石、金线、玉带三层圆台；替换 6 座塔台的堆叠圆柱 |
| 玉京主路纹理 `lane_albedo.png` | `01a2b5f2-8996-768a-bb96-4b0dd0513029`（text-to-image，4） | — | — | 1024²，象牙大理石方砖、金线云纹、玉嵌角、浅蓝符文与细苔 |
| 翠微玉草地纹理 `grass_albedo.png` | `01a2b5f5-a38a-72fc-a2b4-9846cb3e5ebd`（text-to-image，4） | — | — | 1024²，手绘笔触玉绿草甸、三叶草、苔与少量淡蓝白花 |

**v3 花费：** 6 张图（4 个道具概念 + 2 张材质图）× 4 = 24 credits；4 个 3D 模型 × 20 = 80 credits；合计 **104 credits**，余额从 906 → **802**。v3 没有修改角色或动画。

**v3 源文件位置：**

- `ArtSource/MapV2/Concepts/{tree_blossom,gate,nexus,pedestal}/image_0.png` + `meta.json`
- `ArtSource/MapV2/Props/{tree_blossom,gate,nexus,pedestal}/{model.glb,model.fbx,texture_0.png,thumbnail.png,meta.json}`
- `ArtSource/MapV2/Textures/{Lane,Grass}/{image_0.png,meta.json}`
- Unity 实际使用：`Assets/Resources/Props/{TreeBlossom,Nexus,Pedestal}/model.fbx` 与 `albedo.png`；`Assets/Resources/Props/TuffAshPortal/model.prefab` + `TuffAshPortalMesh.asset` + 2K `albedo.png` / `normal.png` / `metallic_smoothness.png`；`Assets/Resources/MapV2/Textures/{lane_albedo.png,grass_albedo.png}`。`lane_albedo.png` 与 `grass_albedo.png` 是从原图派生的 PNG，只有对比度/轻微色彩调整与缩放（无内容重绘）。

**v3 运行时接入（`Assets/Scripts/World/EnvironmentProps.cs`、`ArenaBuilder.cs`、`GameManager.cs`、`ArenaLayout.cs`、`MapArt.cs`）：**

- `EnvironmentProps.Place` 缓存并实例化 Resources 中的静态 FBX，去除导入碰撞体，把所有材质槽替换为 URP/Lit + 2K `albedo`（轻微提亮以补偿烘焙阴影）；按高度或最大水平边长归一化，并把脚底贴到 wrapper 原点，再由 wrapper 定位/旋转。静态道具的 Renderer 包围盒可用于归一化（动画角色仍用真实米制，不走这套缩放）。
- **树**：12 棵 `TreeBlossom` 以高度 3.55–4.05 m、不同 yaw 和轻微下沉替换旧圆球树；原程序化 `BuildRoundTree` 仅在道具缺失时回退。
- **建筑**：左侧出生门现为 `TuffAshPortal`（用户提供，详见 0.1），以最大水平边 4.65 m 居中跨在出生点（绕 Y 90° 使其通道沿兵线），点光与门外氛围保留；`Nexus` 以高度 2.65 m 放在向水面挑出的圆形观景台上（中心 x=13.46，避开敌人最后一步终点），`GameManager.AnimatePortal` 现在在 `PortalCrystal=null` 时只驱动灯光脉动（旧悬浮水晶改由模型自身表现）；6 座 `Pedestal` 以 2.5 m 直径放置，顶部高度 0.37 m，`ArenaLayout.PadTopY` 从 0.18 更新到 0.37，塔台碰撞体加大到 2.45 m 见方，选择/建造标记环移到地面外圈。
- **路面**：移除逐块独立石板与亮黄菱形，改为每段一条连续的高精度贴图石板面（世界纹理周期 6.4 m）+ 象牙/金侧缘 + 抬高金边；在转角圆台前 1.52 m 截断金边，避免金边在圆台上方交叉；5 个转角圆台改用同一手绘地砖的圆形纹样并保留金环/玉环。`lane_albedo` 经对比度/色彩增强以显现云纹、玉嵌与符文。
- **地面**：`MapArt.CreateMaterials` 优先载入 `grass_albedo.png` 作草地平铺（约 5×3.35 次），旧程序化草地保留为缺资源回退。
- **白名单外清理**：v2 的低模方尖碑与程序化布旗与新手绘素材风格不协调，v3 已移除；旧圆石、草簇、小花、中央青莲与水面莲花保留为点缀。初版玉阙天门的拱券/红幡已随 `Gate` 资源移出构建。
- **性能**：v3 约新增 360k 静态三角面（树 12×21.6k、门 22k、圣坛 21.6k、塔座 6×9.6k）；角色约 +110k；URP/Lit 无阴影的粒子/线仍沿用 v2。全部静态实例共享贴图/材质。
- **光照**：为配合新贴图，主光强度 1.55、环境 1.1、后处理曝光 +0.03、饱和 10，Bloom 0.32/阈值 1.08；旧 v2 参数仍可回溯（见上文 v2 记录与本会话）。

### 0.1 最新替换：左侧出生门改为用户提供的 Tuff Ash Portal

按用户提供的文件 `/Users/neocheng/Downloads/Meshy_AI_Tuff_Ash_Portal_20261205_texture_fbx.zip`，**左侧出生点**的玉阙天门已替换为 Tuff Ash Portal；右侧星渊水晶圣坛、莲华塔座、花树和路面保持 v3 不变。**没有调用新的 Meshy 创建任务，不新增 credits**；v3 后余额仍为实际查询的 **802**。

- 原始 zip 内容保存在 `ArtSource/CustomAssets/TuffAshPortal/Meshy_AI_Tuff_Ash_Portal_20261205_texture_fbx/`：`Meshy_AI_Tuff_Ash_Portal_20261205_texture.fbx`（97 MiB）、4096² 基础色 PNG、4096² 法线 PNG、2048² metallic/roughness PNG。此素材由用户直接从外部提供，任务 ID 与提示词不在本项目记录中。
- **网格优化**：原 FBX 是单个极高模网格——Unity 实测 **1,134,092 顶点 / 2,075,428 三角面**，带根旋转 X=270°、缩放 100。直接放入 WebGL 会造成包体与渲染负担过重。`Assets/Scripts/Editor/PortalDecimator.cs` 把导入变换烘焙进顶点，再按 UV 分块（8×8）感知的顶点聚类重建为 **72,585 顶点 / 115,834 三角面（原面数的 5.6%）**，生成轻量网格资源 `Assets/Resources/Props/TuffAshPortal/TuffAshPortalMesh.asset`（约 9.3 MB）与 `model.prefab`；原 2.07M 面 FBX 仅留在 ArtSource 作为源文件，不在 Resources / 构建里。
- **贴图与材质**：Resources 使用 2048² `albedo.png`（由 4K 基础色缩放）、2048² `normal.png`（由 4K 法线缩放）、2048² `metallic_smoothness.png`（R=metallic，A=1−roughness，合并而成）。`PortalAssetPostprocessor` 将 normal 设为 NormalMap、metallic_smoothness 设为线性；`EnvironmentProps.GetMaterial("TuffAshPortal")` 使用 URP/Lit，启用 `_NORMALMAP` 与 `_METALLICSPECGLOSSMAP`，真实使用法线与光滑度贴图。**WebGL 实测修正**：`_Metallic` 缩放到 0.12 —— 该构建没有反射探针/环境贴图，全金属度会让石雕在 WebGL 里发黑；降低金属贡献后基础色与法线在 WebGL 下正常显现，Editor 与 WebGL 外观一致。
- **位置**：`ArenaBuilder.BuildGate` 在出生点 `(-12.35, 0, 3.5)` 以最大水平边 4.65 m、绕 Y 90° 放置 `TuffAshPortal`（使通道横跨兵线、单位沿 +X 穿过）。保留原 SpawnLight、门外氛围粒子与灯效。旧 `Gate` 的 Resources 模型与贴图已删除；v3 的 `ArtSource/MapV2/Props/gate` 与上表任务记录保留供追溯，不计入当前包体。
- **验证**：Unity 导入后单测 + 全流程（详见 [`VALIDATION.md`](../VALIDATION.md)）；截图见 `Docs/Screenshots/02-preparation.png`、`04-combat.png` 与 WebGL 截图。截图中左侧出生门为灰蓝符文石雕 + 青色发光符文、悬浮晶体的 Tuff Ash Portal，圆形符文平台接在兵线起点；敌人从门前兵线出现，右侧水晶圣坛未改。
- **已知折衷**：UV 感知顶点聚类会在极小的薄片与晶体边缘产生少量细碎纹理/闪烁（3× 放大检查可见），在正常地图比例下不明显；如需要 100% 保留原网格拓扑，可换用全量 2.07M 面版本，但不建议 WebGL 使用。未对用户原始 zip 做任何修改。

## 1. 花费汇总

| 阶段 | 项目 | 次数 | 每次 | 合计 |
|---|---|---:|---:|---:|
| v1 | `text-to-image` 概念图 | 5 | 4 | 20 credits |
| v1 | `image-to-3d` 模型 | 5 | 20 | 100 credits |
| v2 | `rigging create` 绑定 | 5 | 5 | 25 credits |
| v2 | `animations create` 动作 | 7 次已扣费任务 | 3 / 动作 | 39 credits |
|  | **v2 新增** |  |  | **64 credits** |
| v3 | 高精地图：4 概念 + 2 纹理图 | 6 | 4 | 24 credits |
| v3 | 高精地图：4 个 `image-to-3d` 道具（T3/n1，2K） | 4 | 20 | 80 credits |
|  | **v3 新增** |  |  | **104 credits** |
|  | **累计（v1 + v2 + v3）** |  |  | **288 credits** |

- v1 后余额约 970；v2 共消耗 64 credits，按任务返回的 `consumed_credits` 推算余额约 **906**（未另行查询最新账面余额）。
- v3 前实际查询余额为 **906**（`balance get`，2026-12-27）；v3 任务返回的 `consumed_credits` 合计 **104**，因此 v3 后余额约 **802**。没有生成失败/重试；v3 任务全部 SUCCEEDED。
- 7 次动作任务明细：grunt 9、mage 6、ranger 6、ogre 首版 6、wolf 3、ogre 最终版 9；其中 ogre 首版任务虽成功但不含行走动作，最终改用一次新的 9-credit 任务。
- 曾有一次误用错误 rig task id 的 ogre 动作请求被 API 以 `404 not_found` 拒绝，未扣费、未创建任务。
- 地图美术没有新增 Meshy 费用：v2 的场景是运行时原创程序化几何体与生成纹理。

## 2. v1 基础资产（未改动）

| 角色 | 用途 | 概念图任务 | 3D 任务 |
|---|---|---|---|
| 星火法师 mage | 奥术塔 | `01a2b566-f185-7277-a715-794a6d665fc0` | `01a2b56b-41d0-731e-8f0f-1f6c1ddb6646` |
| 森语游侠 ranger | 游侠塔 | `01a2b567-531d-7793-b499-076434ff0295` | `01a2b56c-066e-7642-af9b-e8f0fc21d348` |
| 兽人掠夺者 grunt | 基础敌人 | `01a2b567-a9de-7051-be9e-276a2228b24b` | `01a2b56c-d8f3-74a6-80c7-ecb5a6abbc05` |
| 荒原座狼 wolf | 快速敌人 | `01a2b568-83be-76a1-b155-5153bd96a8ee` | `01a2b56e-4dd1-7252-b21c-5f75d8930d68` |
| 独眼食人魔 ogre | 精英 / 首领 | `01a2b568-dfbf-7157-b49c-a57dc336d624` | `01a2b56f-13c7-733a-8fed-34d38cc1ef2b` |

v1 的原始生成参数、概念提示词与面数记录保留在 `ArtSource/` 与任务 meta 中。最终 GLB 面数：mage 6,058；ranger 6,756；grunt 7,418；wolf 6,817；ogre 10,308 三角面，均为一张 2048² 基础色贴图。

## 3. v2 绑定任务

人类 / 类人角色用 biped 绑定并显式带手指（`--include-fingers`）；座狼用四足绑定，不传手指或 skeleton-template 参数。

| 角色 | 绑定任务 ID | 请求参数 | 实测关节数 | 结果 |
|---|---|---|---:|---|
| 兽人掠夺者 grunt | `01a2b5c1-4626-726b-b902-86c1e02776b8` | 1.9 m，biped，`--include-fingers` | 33 | SUCCEEDED |
| 星火法师 mage | `01a2b5c4-7de7-7376-8aa4-984b8e9c919f` | 1.85 m，biped，`--include-fingers` | 30 | SUCCEEDED |
| 森语游侠 ranger | `01a2b5c5-a7bb-7435-ac57-15705742821d` | 1.8 m，biped，`--include-fingers` | 38 | SUCCEEDED |
| 独眼食人魔 ogre | `01a2b5c6-c02d-72bf-ab1c-461451f8b963` | 2.8 m，biped，`--include-fingers` | 69 | SUCCEEDED |
| 荒原座狼 wolf | `01a2b5c7-cff0-76d7-8129-f21f0b673ac6` | 1.2 m，`--animation-type quadruped` | 31 | SUCCEEDED |

每个绑定任务还产出了 `Walking` / `Running` 等基础动画 FBX。grunt 的 walking/running/rigged 与 wolf 的 running 已下载保存在 `ArtSource/Characters/<id>/animated/`；Unity 最终只使用下表中的文件。

## 4. v2 动作任务与最终片段

| 角色 | 最终动作任务 ID | action_ids → 片段 | 时长（秒） | 最终用途 |
|---|---|---|---|---|
| 星火法师 | `01a2b5c4-ee56-731c-8028-6ccf4573dc55` | 0 `Idle`；129 `mage_soell_cast` | 4.000；2.267 | 待机循环；施法攻击 |
| 森语游侠 | `01a2b5c6-20bc-73ef-b77c-49f5cab8e916` | 0 `Idle`；224 `Archery_Shot` | 4.000；5.000 | 待机循环；拉弓放箭 |
| 兽人掠夺者 | `01a2b5c2-5bcf-7531-a630-40ad113df44e` | 669 `Slow_Orc_Walk_inplace`；178 `Hit_Reaction`；189 `dying_backwards` | 5.500；1.633；2.200 | 步行；短受击；死亡倒地 |
| 荒原座狼 | `01a2b5c8-782e-76e2-9a42-d23b774c4664` | 1250 `wolf_dead` | 1.267 | 死亡倒地 |
| 独眼食人魔 | `01a2b5d3-5bf7-742f-821a-0d861db51525` | 669 `Slow_Orc_Walk_inplace`；178 `Hit_Reaction`；189 `dying_backwards` | 5.500；1.633；2.200 | 步行；短受击；死亡倒地 |

补充：

- 座狼的 `Running` 循环（0.37 秒）来自它自己的四足绑定任务 `basic_animations.running_fbx_url`，而不是动作库片段。它与 wolf 主模型同属一次绑定，已实测能正常混合。
- ogre 首版动作任务 `01a2b5c7-1803-745d-b1ac-b4451f803b23`（action 178、189，6 credits）成功并保留在 `ArtSource/Characters/ogre/animated/animation.fbx` / `.glb`；因不含行走片段，最终用含 669/178/189 的 `walk_hit_death.fbx` / `.glb` 替换了 Unity 使用的模型。
- 下载 Meshy 动画资产时，默认下载只保存 GLB，FBX 作为 alternate format 被跳过；使用 `--asset animation_fbx_url -o <file>` 单独取回 FBX。绑定自带动画用 `--asset basic_animations.walking_fbx_url` / `running_fbx_url`。

## 5. Unity 最终使用的文件

```text
Assets/Resources/Characters/
  Mage/model.fbx          mage 动作 FBX（Idle + mage_soell_cast）
  Ranger/model.fbx        ranger 动作 FBX（Idle + Archery_Shot）
  Grunt/model.fbx         grunt 动作 FBX（Slow_Orc_Walk_inplace + Hit_Reaction + dying_backwards）
  Ogre/model.fbx          ogre 最终动作 FBX（同上三个原生片段）
  Wolf/model.fbx          wolf 动作 FBX（wolf_dead）
  Wolf/clips/Running.fbx  wolf 绑定自带 Running
  Mage/albedo.png 等 5 张 2K 基础色贴图
ArtSource/Characters/<id>/animated/
  animation.glb / animation.fbx（各角色动作原始下载）
  ogre/animated/walk_hit_death.glb / .fbx（最终 ogre 动作）
  wolf/animated/running_bundled.fbx 等绑定素材
```

Unity 最终不再加载 grunt/ogre 的绑定自带步行 FBX；这些只作为源记录留在 `ArtSource/`。wolf 的 `Running.fbx` 是唯一的跨文件附加片段。

## 6. 导入与运行时播放

### 导入

`Assets/Scripts/Editor/CharacterModelPostprocessor.cs` 对 `Assets/Resources/Characters/` 下的 FBX 自动设置：

- `animationType = Legacy`、`importAnimation = true`
- `optimizeGameObjects = false`（保留完整骨骼层级供 Legacy clip 路径绑定）
- 关闭 blend shapes / cameras / lights / visibility 导入

`Packages/manifest.json` 增加 `com.unity.modules.animation`；`Assets/link.xml` 同时保留 `UnityEngine.AnimationModule`，确保 WebGL IL2CPP 运行时能创建和播放 Legacy `Animation`。

### CharacterVisualFactory

- Meshy 绑定任务已按目录目标高度（1.85 / 1.80 / 1.90 / 1.20 / 2.80 m）以真实米制输出、脚底在原点，因此 **不再用 Renderer.bounding box 推导缩放**；pivot 只应用 `extraScale`（例如首领 ×1.18）与 `YawOffset`。若用 `renderer.bounds` 在动画首帧采样前归一化，会把 Meshy 人类角色暂时的约 100 倍退化 rest 状态当成真实高度，导致角色缩成不可见。
- 包装层级：`wrapper → RigPivot（YawOffset / extraScale） → MeshyModel（FBX 实例 + CharacterAnimation）`。wrapper 在动画启动前就挂到最终父节点。
- `SkinnedMeshRenderer.updateWhenOffscreen = true`，避免 Meshy Legacy 人类角色缓存的超大包围盒造成裁剪与检查误判。
- 统一替换为 URP/Lit 材质并保留 2K 贴图；缺失模型时回退胶囊占位并记警告，正式测试要求 0 占位、`MissingAssetCount == 0`。

### 朝向（逐角色实测，修正 v1 的 180°）

| 角色 | FBX 原始前向（渲染实测） | `YawOffset` | wrapper 前向 |
|---|---|---:|---|
| mage / ranger / grunt / ogre | +Z | 0° | +Z |
| wolf | −X（四足导出的横向轴向） | 90° | +Z |

`TowerController` / `EnemyController` 用旋转后的根节点 `+Z` 指向瞄准目标或路线前进方向，因此模型正面与移动/攻击方向一致。`Docs/Screenshots/character-facing-front-proof.png` 是把五个 wrapper 以 identity 旋转摆成一排、从 +Z 回拍的实际渲染：五名角色都正面朝向镜头（包括修正后的座狼），不再是 v1 的 180° 反向。

### CharacterAnimation 与控制器

- `CharacterAnimation` 收集主 FBX 的原生 Legacy `AnimationState`，按真实 state 名直接播放（`CrossFade` 循环 / `Play + ClampForever` 单次），不再为原生片段添加重复 alias state，也不在人类角色首次采样前 `Stop()` 整个 rig。只有 wolf 的额外 `Running` 通过 `AddClip` 注册为 `EW_Move`。
- 人类动作 FBX 与绑定自带 walking FBX 即使骨骼路径同名，也不能跨 FBX 混用片段（实测 grunt 混用 Walking 会毁坏整个蒙皮）。故 grunt 与 ogre 都使用各自最终动作 FBX 内原生的 `Slow_Orc_Walk_inplace`；ogre 为此额外做了 9-credit 最终动作任务。
- `TowerController`：准备与战斗阶段播放 Idle；每次开火调用 `PlayAttack`，播放速度按 `AttackLength / (Interval × 0.95)` 计算并限制在 1–9×（游侠 5 s 的 `Archery_Shot` 压缩到约 0.62 s，法师约 1.08 s）；塔身持续朝向目标。
- `EnemyController`：初始化播放 Move；受到伤害且当前未处于受击时，以 1.35× 播放 `Hit_Reaction` 并夹取显示 0.25–0.6 s 后回到 Move（避免连续受击时一直重置、看不到步态）；击杀或漏怪时播放死亡片段，等待片段时长后销毁，替代 v1 的缩小旋转假死；无片段时保留 0.42 s 的缩小回退。移动仍由 `ArenaLayout` 路线驱动，动画本身无根位移。
- 运行时移动速度：grunt 2.4×、ogre 1.6×、wolf 1.15× 作用于对应步行/奔跑循环；塔攻击与死亡速度如上。v1 的程序化起伏、倾斜、受击缩放已移除。

## 7. 地图美术（程序化，无新增付费资产）

美术方向是原创的明亮奇幻 MOBA 风格：用青绿/翡翠草地衬托象牙白与金色的仪式性石板路，以深青蓝发光水面环绕岛屿，配蓝水晶、金环、符文与发光粒子。**这是《王者荣耀》明亮奇幻 MOBA 方向的原创诠释，不复制其具体地图布局、名称、纹理或任何素材，也不声称达到其商业美术产能。**

- 程序化生成三条可平铺 2D 纹理：草地、象牙大理石、带涟漪的水面，保存在运行时材质中（无外部图片文件）。
- 重写 `ArenaBuilder.cs`，新增 `MapArt.cs`：发光护城河与滚动水面、27×18 m 青玉岛、象牙/金色石板主路、逐块石板与转角圆形法阵、6 座玉白石金塔台、巨型拱门（象牙柱、分块拱、绯红旗、余烬王冠水晶、点光与粒子）、蓝水晶传送门（月环、倾斜金环、4 枚环绕碎片、蓝核水晶、点光与粒子）、中央青莲花园与漂浮宝珠、12 棵圆冠玉树（部分花树）、3 座方尖塔、4 面旗帜、8 处水晶岩、6 处水面莲花、36 丛草、34 朵花、漂浮光点。全部由运行时网格与共享材质构建。
- 光照改为暖金主光 1.45、冷蓝补光 0.42、三色环境光 1.05、雾；URP 后处理为 Bloom（0.3，阈值 1.08）、Vignette 0.17、ColorAdjustments（曝光 0、对比 6、饱和 8）。相机位置/角度与 `ArenaLayout` 的逻辑坐标保持不变，世界点击坐标仍与 v1 一致。
- 每个塔台视觉由无碰撞层的多层圆柱/金环/玉环/镶嵌组成；可点击碰撞体改为每座一个显式 `BoxCollider`（2.0 × 0.4 × 2.0 m），仍由 `PhysicsModule` 保留。`ArenaLayout` 的路径、6 个塔台、出生点、传送门坐标与数值平衡均未改动。

## 8. 验证与证据

- 自动测试（v3 最终重跑）：EditMode **12/12**；PlayMode **7/7**（50.06 s）。PlayMode 的 `CharacterPresentationPlayModeTests`：全部五角色必需片段加载（含片段长度与 move 名称）；正面朝向渲染证明与骨骼变化；攻击/受击/死亡共 7 个单次动作各自 0.28 s 内骨骼确实变化。`FullGameFlowPlayModeTests` 的资源检查校验骨骼跨度与 pivot 米制比例（动画蒙皮包围盒比实际轮廓大，故不用于判 ±2%）；v3 新地图在 Victory 流程中实际渲染，v3 最终一轮经济通关为 19/20 生命、投入 550、余 166 金币。
- 图片证据：`Docs/Screenshots/character-facing-front-proof.png`、`TestArtifacts/character-facing-front-proof.png`；新地图/四名角色在 `Docs/Screenshots/01-menu.png`–`08-defeat.png` 与 WebGL 截图中可见。
- 正常经济通关的 v3 最终 PlayMode 记录：**19/20 生命**、花费 **550** 金币、结束剩 **166** 金币、执行 13/18 步购买。波次、弹道、奖励与移动均为真实运行，仅用 5× 时间倍率缩短等待。v2 某轮为 20/172，均为合理通关波动。
- WebGL 与 macOS 的实际验证、构建日志和未验证项见 [`VALIDATION.md`](../VALIDATION.md)。
