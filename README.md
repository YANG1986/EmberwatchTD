# 灰烬边关 · Emberwatch TD

> **GitHub 仓库说明**：本仓库提交 Unity 工程代码、运行所需 `Assets/`、`Packages/`、`ProjectSettings/`、自动化测试、文档与截图。为控制仓库体积，`Library/`、`Builds/`、根目录交付 zip 和 `ArtSource/` 原始 Meshy 源素材（含 97 MiB 高模 FBX）不纳入 Git。克隆后用 Unity 2022.3.59f1c1 打开仓库根目录即可编辑/运行/构建；`Assets/Resources/` 已包含运行与构建所需的全部模型、贴图和优化后的 Tuff Ash Portal prefab。WebGL/macOS 打包文件在本机保留，或按下方“构建”重新生成。

一座边关，五波来敌。用**星火法师**与**森语游侠**守住最后的传送门——一款原创奇幻世界观的简单 3D 塔防游戏。

- **技术**：Unity 2022.3.59f1c1 · URP 14 · C# · UGUI
- **角色**：5 个 Meshy 生成、绑定并带真实骨骼动作的角色（2 个防御塔角色、3 个敌人角色；人类角色带手指骨骼，座狼为四足绑定）
- **内容**：1 张地图、6 座塔台、2 种防御塔（各 3 级）、5 波敌人（57 只，含食人魔首领）
- **v3 画面（最新）**：树木、传送门圣坛、塔座与地砖/草地换成 Meshy 手绘高精度素材，左侧出生门现为用户提供的 **Tuff Ash Portal** 符文石门（灰蓝石雕、青色发光符文与浮晶）；角色待机、行走、攻击、受击、死亡都是 Meshy 骨骼动画
- **已构建平台**：**WebGL 网页版**与 **macOS 独立应用**；工程可在 Unity 编辑器中直接运行
- **原创声明**：受经典奇幻 RTS / MOBA 的明亮奇幻方向启发，但角色、地图、名称与美术均为原创，不复制《魔兽争霸》或《王者荣耀》的任何现成美术或地图

![WebGL 战斗截图](Docs/Screenshots/webgl-combat.png)

## 直接玩

### 1. WebGL 网页版（推荐）

这个构建是一个**纯静态站点**，通过本地 HTTP 服务或任意静态托管即可运行；运行时不依赖 CDN、外部字体或网络素材。构建未使用特殊压缩，v3 约 85.1 MiB（89.3 MB），无需配置 `Content-Encoding` 响应头。

**在这台 Mac 上最简单的启动方式**（从项目根目录）：

```bash
./Open-Emberwatch-Web.command
```

它会在 `127.0.0.1:8765` 启动本地服务并打开默认浏览器。也可以手动运行：

```bash
cd Builds/WebGL
python3 -m http.server 8765 --bind 127.0.0.1
# 浏览器打开 http://127.0.0.1:8765/
```

> 不要直接双击 `Builds/WebGL/index.html`：浏览器会拦截 `file://` 下的 WebGL 数据加载。终端窗口需保持打开。
> 部署到网站时，把 `Builds/WebGL/` 的内容上传到任意 HTTPS 静态托管即可；服务器需要为 `.wasm` 返回 `application/wasm`（主流静态托管默认如此）。

打包文件：[`Emberwatch-WebGL.zip`](Emberwatch-WebGL.zip)。页面会按 16:9 居中适配；**双击游戏画面**可进入全屏。浏览器要求先点击页面后才能播放音频。

### 2. macOS 应用

在 Finder 中打开并双击 [`Builds/macOS/Emberwatch.app`](Builds/macOS/Emberwatch.app)。

- Apple Silicon / Intel 通用二进制（`x86_64` + `arm64`），ad-hoc 签名，未经过 Apple 公证；在其他 Mac 上首次打开可能需要在 Finder 里右键 ▸ 打开。
- 已在本机实际启动验证（2022.3.59f1c1，Metal / Apple M1）。

打包文件：[`Emberwatch-macOS.zip`](Emberwatch-macOS.zip)。

### 3. 在 Unity 里运行或修改

使用 **Unity 2022.3 LTS**（本机是 `2022.3.59f1c1`）打开本目录，载入 `Assets/Scenes/Boot.unity` 后点击 Play，或双击 [`Open-Emberwatch.command`](Open-Emberwatch.command)。`Boot.unity` 里只有一个标记物体；整个世界、角色、UI 与状态机都由代码在运行时创建，不依赖预制体。直接在一个空场景按 Play 也会由 `GameBootstrap` 启动同一局游戏。

## 操作

| 输入 | 作用 |
|---|---|
| 鼠标左键 | 点击空塔台选中；点击已建成的塔查看射程并准备升级 |
| 鼠标右键 | 清除选择 |
| `1` / `2` | 在选中的空塔台建造游侠塔 / 奥术塔 |
| `U` | 升级当前选中的防御塔 |
| `Space` | 立即开始下一波 |
| `Tab` | 切换 1× / 2× 速度 |
| `P` / `Esc` | 暂停 / 继续 |
| `M` | 音效静音 |
| 双击 WebGL 画面 | 进入 / 退出浏览器全屏 |

鼠标点击世界时，UI 会拦截自己的点击；选择空塔台后下方建塔卡才会亮起。暂停面板与结算面板会阻止误触世界。

![WebGL 升级与战斗画面](Docs/Screenshots/webgl-upgraded.png)

## 单局规则

- **流程**：主菜单 → 30 秒准备或手动开波 → 5 波 → 胜利/失败 → 再战一场或返回主菜单。波间准备 20 秒，可手动提前开始。准备倒计时受暂停控制。
- **资源**：初始金币 120，传送门生命 20；击杀奖励 + 清波奖励 `20 + 6 × 波次` 是全部收入。塔只能建在 6 个空塔台上，每台一座；不实现出售。
- **防御塔**：

| 防御塔 | 造价 | 射程 | 单次伤害 | 间隔 | 升级费用（→II / →III） | 特点 |
|---|---:|---:|---:|---:|---|---|
| 游侠塔（森语游侠） | 40 | 6.5 m | 9 | 0.65 s | 35 / 55 | 快速单体；伤害累计 ×1.45、×2.0，射程 +0.7、+1.4 m |
| 奥术塔（星火法师） | 65 | 6.0 m | 24 | 2.2 s | 55 / 80 | 2.4 m 范围爆炸；伤害累计 ×1.45、×2.0，半径 +0.3、+0.6 m，射程 +0.6、+1.2 m |

- **敌人**：

| 敌人 | 生命 | 移速 | 漏怪伤害 | 击杀金币 |
|---|---:|---:|---:|---:|
| 掠夺者（兽人） | 60 | 2.2 m/s | 1 | 6 |
| 荒原座狼 | 40 | 3.9 m/s | 1 | 5 |
| 食人魔卫兵 | 420 | 1.6 m/s | 4 | 25 |
| 独眼督军（首领） | 1,300 | 1.3 m/s | 10 | 80 |

- **波次**：1) 6 掠夺者；2) 6 掠夺者 + 5 座狼；3) 8 掠夺者 + 6 座狼；4) 6 掠夺者 + 6 座狼 + 1 食人魔卫兵；5) 6 掠夺者 + 6 座狼 + 1 独眼督军。共 57 只敌人。
- **索敌**：每次攻击在射程内选择路径进度最大的存活敌人；进度相同用实例 ID 稳定破平。
- **投射物**：游侠箭在目标飞行中死亡后消散；奥术弹飞到上一瞄准位置只结算范围伤害。任何敌人的击杀/漏怪都只会结算一次。第 5 波清空且生命 > 0 才胜利；生命先归零则失败。
- 数值集中在 [`Assets/Scripts/Core/Balance.cs`](Assets/Scripts/Core/Balance.cs)；规则数值有 EditMode 测试锁定，实际通关性有 PlayMode 测试覆盖。

## 画面与素材（v3）

| 准备阶段（六个防御塔角色） | 首领波与顶部血条 |
|---|---|
| ![准备阶段](Docs/Screenshots/02-preparation.png) | ![首领波](Docs/Screenshots/05-boss.png) |

- [概念图对照](Docs/Screenshots/concept-sheet.png) → [v1 的 Meshy 3D 角色预览](Docs/Screenshots/meshy-3d-sheet.png) → [五角色正面朝向实测图](Docs/Screenshots/character-facing-front-proof.png)
- **v3 高精度地图美术**：v2 只用基础几何体拼装的玉白/黄金场景不够接近商业 MOBA 的层次，因此本次按「概念图 → image-to-3d」新增 4 个 Meshy 高精道具：**玉华花树**（盘根错节的金褐树干、分层花叶、粉白花与垂灯，约 21.6k 三角面，地图上摆放 12 棵）、**玉阙天门**（象牙白石雕柱、青绿瓦飞檐、金脊金兽、绯红云纹幡与琥珀顶珠，约 22k 面）、**星渊水晶圣坛**（白石金玉浮雕圆台 + 悬浮蓝晶与金环，约 21.6k 面）、**莲华塔座**（白石/金线/玉带三层莲瓣圆台，约 9.6k 面，替换 6 座塔台底座）。全部为 2K 手绘感基础色贴图、URP/Lit。
- **最新替换（用户指定）**：左侧出生门的玉阙天门已替换为用户提供的 **Tuff Ash Portal**（灰蓝符文石雕、青色发光符文、悬浮晶体与圆形符文平台）。原始素材是 2,075,428 三角面的极高模；`PortalDecimator` 以 UV 分块感知的顶点聚类将其转为 **115,834 三角面**的轻量网格 prefab，保留 2K 基础色/法线/金属光滑度贴图并用 URP/Lit PBR 法线与金属贴图。右侧水晶圣坛、塔座、花树与路面不变；原玉阙天门已从 Resources 移除，源文件仍留在 `ArtSource/MapV2/Props/gate` 供追溯。
- **路面与草地也换成手绘材质**：兵线主路由 1024² 的 Meshy 生成纹理「象牙大理石方砖 + 金线云纹 + 玉嵌角 + 浅蓝符文 + 细苔」连续铺贴（世界周期 6.4 m），两侧是抬高金边与玉色灯线，5 个转角圆形广场用同一手绘纹样的圆形纹章并保留金环/玉环；草地用生成的玉绿草甸笔触纹理平铺。旧的亮黄菱形、低模方尖碑、程序化布旗已移除，避免与高精素材混搭时显得玩具化；水面、水面莲花、花草、光点与中央青莲小景仍在。
- **建筑与摆放**：天门以 4.65 m 最大水平边跨在出生点、圣坛以 2.65 m 高放在向护城河挑出的圆形观景台上（避开敌人最后一步终点）、莲华塔座 2.5 m 直径且顶面提高至 0.37 m；塔台碰撞体加大，选择环放到地面外圈。相机角度与路径、塔台平面坐标保持原样，世界点击仍用原坐标。原 v2 程序化树/地形代码保留为资源缺失回退。
- 角色改用真实 Meshy 骨骼动画：**法师/游侠** Idle 与施法/射箭；**兽人/食人魔** 步行、受击与倒地死亡；**座狼** Running 与倒地。塔在准备阶段也待机，开火时播放并加速攻速匹配的攻击动作；敌人在准备阶段外持续步行、偶尔受击缩身、死亡后倒地消失。贴图和模型仍是 2K 基础色、URP/Lit，每角色约 6–10k 三角面。
- 光照使用暖金主光 1.55、冷蓝补光 0.42、三色环境光 1.1、轻雾；URP 后处理为 Bloom 0.32（阈值 1.08）+ Vignette 0.17 + ColorAdjustments（曝光 +0.03、对比 6、饱和 10）。护城河仍是带滚动纹理的深青蓝发光水面。
- 音效共 12 个短促程序化合成片段（点击、建塔、升级、拒绝、弓、魔法、命中、金币、号角、传送门受击、胜利、失败），由运行时代码合成，没有外部音频文件或背景音乐。

## Meshy 制作过程

**v1：**按“概念图 → 用户确认 → 图生 3D”执行：

1. 用 Meshy `text-to-image`、`nano-banana-3` 生成 5 张透明底 3:4 全身概念图，共 20 credits；制作对照图并向用户展示确认。
2. 确认后用 `image-to-3d`、`meshy-smart-topology-latest`（当前对应 Meshy T3 Preview）、三角拓扑、`meshy-n1` 2K 基础色贴图，一次同时产出 GLB + FBX；每个 20 credits，共 100 credits。
3. v1 共 **120 credits**（余额从 1,090 降至 970）。

**v2：**为同一批角色执行 Meshy 绑定与动作生成：

1. 5 次 `rigging create`（各 5 credits，共 25）：法师、游侠、兽人、食人魔为 biped 且 `--include-fingers`（人类/类人角色带手指）；座狼为 `--animation-type quadruped`、1.2 m，不传手指参数。
2. 7 次成功扣费的 `animations create` 任务（共 39 credits）：法师 Idle + mage_soell_cast、游侠 Idle + Archery_Shot、兽人 Slow_Orc_Walk_inplace + Hit_Reaction + dying_backwards、座狼 wolf_dead、食人魔最终版 Slow_Orc_Walk_inplace + Hit_Reaction + dying_backwards；另有食人魔首版 6-credit 任务因不含行走片段被替换。座狼的 Running 直接来自其绑定任务自带的四足奔跑片段。
3. v2 新增共 **64 credits**（余额按任务扣费约 970 → 906）；地图美术无新增 Meshy 费用。累计制作 **184 credits**。

**v3（本次追加）：高精地图美术**

1. 4 张道具概念图 + 2 张手绘材质图，均使用 `nano-banana-3` 4 credits/张，共 24 credits；花树/天门/圣坛/莲座四个概念图和路面/草地两张手绘纹理图均已人工查看。
2. 4 个道具用 `image-to-3d`、`meshy-smart-topology-latest`、三角拓扑、`meshy-n1` 2K 基础色，每个 20 credits，共 80 credits；三角面/贴图/概念图/模型下载均保留在 `ArtSource/MapV2/`。四个模型全部从这些概念图生成，没有借用任何现有游戏素材。
3. v3 新增 **104 credits**，实际查询 v3 前余额 906，按任务扣费余额约 **802**；累计制作 **288 credits**。角色、平衡与规则的 v2 数值未改。
4. **后续替换**：用户提供了 `Tuff_Ash_Portal` 的 Meshy 下载 zip（2.07M 面、4K PBR 贴图），用于左侧出生门；该素材由用户直接提供，本项目没有为其创建新的付费任务，因此余额仍为 802。原玉阙天门任务费用保留在以上 104 credits 历史中。

全部任务 ID、action ID、片段时长、实测关节/面数、朝向与导入踩坑见 [`Docs/ASSETS.md`](Docs/ASSETS.md)。原始 GLB/FBX/贴图/任务记录保存在 `ArtSource/`；Unity 使用带骨骼动画的 FBX + `albedo.png`（GLB 留在 `ArtSource/` 供追溯）。

## 工程结构

```text
Assets/
  Scenes/Boot.unity             唯一场景（只有标记物体）
  Scripts/
    Core/                       GameBootstrap、GameManager、Balance、ProceduralAudio
    Combat/                     EnemyController、TowerController、Projectile
    World/                      ArenaLayout、ArenaBuilder、MapArt、EnvironmentProps、CharacterCatalog、CharacterVisualFactory、CharacterAnimation、VfxManager
    UI/                         UIFactory、GameUI
    Editor/                     EmberwatchEditorTools、CharacterModelPostprocessor、PortalAssetPostprocessor、PortalDecimator
  Resources/Characters/<Name>/  5 个动画 FBX + 基础色贴图；Wolf/clips/Running.fbx（座狼附加奔跑片段）
  Resources/Props/<Name>/       TreeBlossom、Nexus、Pedestal 高精 FBX；TuffAshPortal 的轻量 prefab+mesh 与 2K PBR 贴图
  Resources/MapV2/Textures/     v3 手绘路面 lane_albedo.png、草地 grass_albedo.png
  Resources/Fonts/              NotoSansSC-Regular.otf（WebGL 必需的内嵌中文字体）
  Resources/Materials/          RuntimeLit.mat、RuntimeSprites.mat（让运行时 Shader.Find 在玩家包中可用）
  WebGLTemplates/Emberwatch/    自绘全窗口加载页（无 Unity 页脚）
  Tests/EditMode/               12 项规则与布局测试
  Tests/PlayMode/               7 项真实 PlayMode 测试（含动画朝向/片段/骨骼变化证明与正常经济通关）
  link.xml                      WebGL IL2CPP 保留 PhysicsModule 与 AnimationModule
ArtSource/                      Meshy 原始 GLB/FBX/贴图/预览/概念图/任务记录（角色 + MapV2 高精地图）
Docs/                           ASSETS.md、Screenshots/、Licenses/
Builds/WebGL/                   最终网页构建（index.html + Build/）
Builds/macOS/                   最终 macOS 应用
TestArtifacts/                  测试 XML、日志、截图
Tools/serve_webgl.py            本地 HTTP 服务
Open-Emberwatch-Web.command     一键本地 WebGL 启动
```

关键入口：

- `GameBootstrap` 在所有场景加载后创建 `GameManager`；`GameManager` 持有一次运行的全部状态并提供 `TryBuild`、`TryUpgrade`、`StartNextWave`、`TogglePause`、`Restart` 等入口。UI、世界点击与测试都走同一套入口。
- `ArenaLayout` 是路径、6 个塔台、出生点与传送门的唯一数据源；`EnemyController` 按累计路程采样路径，`TowerController` 按路径进度选目标。
- `CharacterVisualFactory` 实例化动画 FBX，移除自带碰撞体、统一替换为 URP/Lit 材质；Meshy rig 已按目标米制输出，所以 pivot 只应用每角色的 `YawOffset` 与 gameplay `extraScale`，不再用动画首帧前的 Renderer 包围盒缩放（那个瞬态约 100 倍，是 v2 排查到的坑）。缺失资源时回退胶囊占位并记录，正式测试要求 5 个角色全部成功加载、0 占位。
- `CharacterAnimation` 使用 Meshy FBX 的原生 Legacy 动画状态：Idle/Move 循环、Attack/Hit/Death 单次播放；人类角色不跨 FBX 混用片段，不走重复 alias 状态；`TowerController`、`EnemyController` 负责实际触发与回切。
- `EnvironmentProps` 载入并归一化静态地图道具（玉华花树、用户提供的 Tuff Ash Portal、星渊水晶圣坛、莲华塔座），去除碰撞体后统一换 URP/Lit 材质；Tuff Ash Portal 额外启用法线与金属/光滑度贴图。`ArenaBuilder` 摆放 12 棵花树、左侧 1 座 Tuff Ash Portal、右侧 1 座水晶圣坛和 6 座莲华塔座，把路面/草地/圆台贴上手绘纹理；`MapArt` 提供程序化回退与点缀。
- `GameUI` 用 UGUI 运行时构建 HUD、主菜单、暂停、胜负面板、波次横幅与提示；`CaptureToPng` 在测试里临时切到 ScreenSpaceCamera 并渲染到 RenderTexture，解决无头 PlayMode 中 `WaitForEndOfFrame`/ScreenCapture 不可用的问题。正常游戏仍是 ScreenSpaceOverlay。

### WebGL 专项

- **中文字体**：WebGL 没有系统字体，`UIFactory` 优先加载捆绑的 Noto Sans SC（SIL OFL）；字体在 `TrueTypeFontImporter` 中设为 Dynamic，构建前会自动确认。
- **物理碰撞体**：`GameObject.CreatePrimitive` 在运行时给地面加 `BoxCollider`，每个塔台另挂显式 `BoxCollider`。IL2CPP 会剥掉未被显式引用的 Collider 类型，导致 WebGL 里世界点击完全失效；[`Assets/link.xml`](Assets/link.xml) 保留整个 `UnityEngine.PhysicsModule` 修复了这一点。v2 同一文件还保留 `UnityEngine.AnimationModule`，使 Legacy `Animation` 在 WebGL 玩家中可用；`Packages/manifest.json` 也加入了 `com.unity.modules.animation`。
- **Shader 体积/时间**：把 URP/Lit 放进 Always Included Shaders 曾让 WebGL 需要编译 **294,912** 个 ForwardLit 变体。现在由 `Resources/Materials/RuntimeLit.mat`（含 `_EMISSION`）引用所需变体，`Always Included` 只保留 Sprites/Default，构建可在约 2–3 分钟内完成（第二次增量更快）。
- **UI 点击**：世界点击的“是否点在 UI 上”在 WebGL 里不使用可能过期的 `EventSystem.IsPointerOverGameObject()`，而是每次点击用 `EventSystem.RaycastAll` 做一次当前鼠标位置的射线检查。
- **模板**：`Assets/WebGLTemplates/Emberwatch/index.html` 设置 16:9 居中、暗色加载页、中文进度、错误提示、favicon 与自定义标题；页面中没有 Unity 的 logo 页脚。

## 构建

在 Unity 菜单里：

- **Tools ▸ Emberwatch ▸ Build WebGL** → `Builds/WebGL/`
- **Tools ▸ Emberwatch ▸ Build macOS** → `Builds/macOS/Emberwatch.app`

命令行（Unity 退出码可能不可靠，下面只是入口）：

```bash
UNITY=/Applications/Unity/Hub/Editor/2022.3.59f1c1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -projectPath "$(pwd)" \
  -executeMethod Emberwatch.EditorTools.EmberwatchEditorTools.BuildWebGLFromCommandLine
"$UNITY" -batchmode -quit -projectPath "$(pwd)" \
  -executeMethod Emberwatch.EditorTools.EmberwatchEditorTools.BuildMacFromCommandLine
```

WebGL Build Support 模块是后装到本机编辑器的（`2022.3.59f1c1` 的官方 China 安装包）；工程本身只通过上面的菜单/命令行构建，不依赖该安装步骤的源码。普通 Unity 2022.3 LTS 需要在 Hub 里勾选 WebGL Build Support 才能出网页版；只需 macOS 版则不需要。

## 验证

- **EditMode：12 / 12 通过**。覆盖初始资源、波次编成、塔与升级数值、敌人数值、清波奖励、生命扣减、胜负条件、索敌优先与稳定破平、地图塔台距离、路径采样、角色目录。
- **PlayMode：7 / 7 通过**（约 50.06 s）：
  - 5 个 Meshy 动画 FBX + 贴图全部加载，无占位回退；蒙皮骨骼跨度处于目录米制高度包络内，pivot 比例与脚底原点正确；
  - 新增 `CharacterPresentationPlayModeTests`：必需片段（Idle / Attack / Move / Hit / Death）全部加载且长度正确；真实渲染证明五名角色正面朝向 +Z（含修正后的座狼），并验证骨骼在播放中确实发生变化；攻击、受击、死亡共 7 个单次片段在 0.28 s 内各自移动了骨骼；
  - 真实运行时全流程：开始 → 建 6 座塔并升到 3 级 → 暂停/恢复 → 2× 速度 → 5 波（含独眼督军）→ 胜利 → 重开，并保存 8 张 1600×900 截图；
  - 漏怪扣生命 → 生命归零失败 → 重启复位；
  - **正常经济通关**：最终 v3 PlayMode 运行中，从真实初始 120 金币开始，只按击杀与清波收入购买/升级（不调用加钱或直接伤害），执行 13/18 步建造顺序打完 5 波，**剩余 19/20 生命**；该局共投入 550 金币，结束时还剩 **166 金币**，说明无需作弊即可通关且仍有运营余量。该测试用 5× 时间倍率压缩 CI 等待，移动、弹道、奖励、波次与动画播放均为真实运行。
- **WebGL 实际浏览器冒烟**：Chrome 159（headless new，SwiftShader 软件 WebGL2）加载 v3 自定义模板；真实鼠标点击“开始守卫” → 点击空塔台 #2 → 点击游侠塔卡片（金币 120→80，游侠出现在莲华塔座上）→ 升级到 II 级（累计投入 75，面板显示伤害 13.1 / 射程 7.2 m，余额 45）→ 准备倒计时结束后第 1 波自动开始，约 30 s 后的战斗截图为场上 2 只兽人、金币 69、生命 20/20（游侠 II 级）。v3 高精树/天门/圣坛/塔座与手绘路面、角色和动画在浏览器中正常显示，4 次点击日志无异常。截图见 `Docs/Screenshots/webgl-*.png`（1600×813）。
- **macOS**：`Emberwatch.app` 为本机 + 通用二进制（x86_64+arm64，约 157.6 MiB），ad-hoc 签名验证通过；实际启动后在 Metal/Apple M1 下保持运行，`Player.log` 无异常，随后已退出测试实例。
- **构建体积**：WebGL 构建 89,271,767 bytes，macOS 构建 165,252,243 bytes；二者均由最终代码与 v3 高精地图资源重新构建。
- 完整证据、命令、发现并修复的问题和仍未验证项见 [`VALIDATION.md`](VALIDATION.md)。测试 XML 在 `TestArtifacts/editmode-results.xml`、`TestArtifacts/playmode-results.xml`。

## 已知限制

- 只有**键鼠**操作；没有手柄、触屏或手机布局。WebGL 构建在手机浏览器上不保证可用，不视为支持平台。
- 1 张地图、5 波、2 种塔；没有出售、存档、排行榜、设置菜单或多张地图。静音状态不持久化。
- 没有背景音乐；音效是简短的运行时合成片段。WebGL 需先点击页面才允许启动 AudioContext（开始按钮已是用户手势）。
- 角色动作来自 Meshy 的 Legacy 片段，切换是简单交叉淡入/硬切，没有 IK、脚步对齐、攻击命中帧精确同步或材质级特效；攻击投射物在开火逻辑发生的瞬间生成，早于弓弦视觉释放完。游侠 / 法师的动作对象若恰好站在树后可能有少量遮挡。
- 地图的树木、水晶圣坛与塔座是 Meshy 生成的原创高精静态道具，路面/草地是 Meshy 生成的 2 张手绘材质，其余水面、莲花、花草和光点是程序化点缀。**左侧出生门现为用户提供的 Tuff Ash Portal**（源 2,075,428 面，UV 感知顶点聚类后 115,834 面，保留 2K 基础色/法线/光滑度材质）；它在 3× 放大下极小的晶体/薄片边缘可能有少量纹理噪点。它比 v2 显著更接近高端 MOBA 的树木、建筑与路面层次，但仍是有限道具集、以 2K 基础色为主的贴图（用户提供的 Tuff Ash Portal 额外带法线与金属/光滑度贴图）和静态场景，**不能保证与《王者荣耀》当前版本成品美术等效**，也没有复制其任何具体地图、素材或名称。
- WebGL 构建未开启压缩（v3 约 85.1 MiB，方便任意静态服务器直接运行），首次加载需要数秒；没有加入 Service Worker 或移动端优化。WebGL 冒烟的关卡进度只到第 1 波中段；完整 5 波由 PlayMode 自动测试覆盖。
- 仅验证了 Chrome 159（无头 + SwiftShader 软件渲染）；没有在 Safari、Firefox、带真实 GPU 的桌面浏览器或线上托管上逐一复测。
- 没有构建 Windows 版；本机 Unity 只安装了 Mac 与 WebGL 构建模块。

## 许可与版权

- `Noto Sans CJK SC` 使用 **SIL Open Font License 1.1**，许可证见 [`Docs/Licenses/NotoSansCJK-OFL.txt`](Docs/Licenses/NotoSansCJK-OFL.txt)。
- 角色由 Meshy 生成并绑定/动作化；v3 地图的花树、天门、圣坛、莲座与两张手绘材质也由 Meshy 生成。任务 ID、片段时长、花费与提示词记录见 `Docs/ASSETS.md`。所有提示词均要求原创设计，未复制现有游戏角色或《王者荣耀》的地图与素材。
- 运行时代码、程序化场景、UI、粒子与音效为本项目原创；未引入第三方付费素材或 Unity Asset Store 资产。
