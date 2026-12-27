# 灰烬边关 · v3 验证记录（高精地图美术 + 骨骼动画 + 用户 Tuff Ash Portal）

验证日期：2026-12-27（Asia/Shanghai）  
工程：`/opt/neo-ailab/EmberwatchTD`  
编辑器：Unity 2022.3.59f1c1 · URP 14.0.11 · uGUI 1.0.0 · Test Framework 1.1.33 · Animation 模块已启用  
浏览器：Google Chrome 159.0.8154.113（headless new，SwiftShader 软件 WebGL 2.0）

## 1. 结论摘要

| 检查项 | v3 结果 | 证据 |
|---|---|---|
| EditMode 规则/目录测试 | **12 / 12 通过**（0.0424 s） | `TestArtifacts/editmode-results.xml` |
| PlayMode 真实 Play 测试 | **7 / 7 通过**（50.06 s） | `TestArtifacts/playmode-results.xml` |
| 正常经济通关 | **19 / 20 生命**、投入 550、结束剩 **166 金币**、13/18 步购买 | 最终 PlayMode 日志、`StartingGold_WithEarnedIncomeOnly_ClearsAllFiveWaves` |
| 动画/朝向/单次动作 | 五角色必需片段加载；正面朝向实测图通过；7 个攻击/受击/死亡片段均驱动骨骼 | `CharacterPresentationPlayModeTests`、`Docs/Screenshots/character-facing-front-proof.png` |
| v3 高精地图道具 | v3 生成 4 个 `image-to-3d`（花树 21,642 / 天门 21,961 / 水晶圣坛 21,597 / 莲座 9,563 三角面）；**左侧天门已按用户提供素材换成 Tuff Ash Portal**，原天门移出包体 | `ArtSource/MapV2/`、`ArtSource/CustomAssets/TuffAshPortal/`、`Docs/ASSETS.md` |
| WebGL 构建 | 成功，**89,271,767 bytes**（约 85.1 MiB），errors=0 | `TestArtifacts/webgl-build.log`、`Builds/WebGL/` |
| WebGL 真实点击 | 通过：加载 → 开始 → 选台 → 建游侠塔 → 升 II 级 → 第 1 波自动开始，金币随击杀 45→69，场上 2 只兽人、传送门 20/20 | `Docs/Screenshots/webgl-*.png`、`webgl-portal2-click-*.log` |
| WebGL 交互日志 | 4 次 CDP 点击日志中 0 个异常/NullReference/缺失 Collider/Shader error | `TestArtifacts/webgl-portal2-click-*.log` |
| macOS 构建 | 成功，**165,252,243 bytes**（约 157.6 MiB）；x86_64+arm64，ad-hoc codesign valid | `TestArtifacts/mac-build.log`、`Builds/macOS/Emberwatch.app` |
| macOS 实际启动 | 通过：实际启动，进程存活，Metal / Apple M1，`Player.log` 无异常；随后终止测试实例 | 本机启动记录 |

> 地图美术是使用 Meshy 生成的原创高精道具 + 手绘材质的结果，在树木、建筑和路面上比 v2 显著更接近高端 MOBA 观感；它不复制任何商业游戏素材，也不应被理解为对《王者荣耀》成品美术的完整还原。未验证项见第 6 节。

## 2. v3 改了什么、实测看到了什么

- **树木**：12 个场景位置全部由 v2 的圆球冠程序化树替换为 Meshy **玉华花树**（概念图：盘根金褐树干、分层青绿花叶、粉白花、垂挂金灯；3D：21,642 三角面、静态网格、2K 贴图）。高度 3.55–4.05 m，按位置随机 yaw/高度/轻微下沉。实拍 `02-preparation.png` 与 `character-facing-front-proof.png` 中树冠、花叶、树干层次与投影明显不同于 v2 球体树，且无破损/漂浮。
- **建筑**：左侧出生门先由 v3 初版（玉阙天门）换成**用户提供的 Tuff Ash Portal**：源 FBX 1,134,092 顶点 / 2,075,428 三角面，经 UV 分块（8×8）感知顶点聚类为 72,585 顶点 / 115,834 三角面，烘焙为轻量 prefab；以 4.65 m 最大水平边、yaw 90° 跨在出生点。材质使用 2K 基础色 + 法线 + 金属/光滑度（URP/Lit，_Metallic 缩放 0.12，避免 WebGL 无环境反射时金属发黑）；右侧水晶圣坛保持 Meshy **星渊水晶圣坛**（白石金玉浮雕基座 + 悬浮蓝色晶簇与金环，21,597 面），高 2.65 m，安放在地图右缘向水面伸出的圆形观景台（中心 x=13.46，避开最后路点 x=12）；6 座塔台底座全部替换为 Meshy **莲华塔座**（白石/金线/玉带三层莲瓣圆台，9,563 面、直径 2.5 m），顶部实测对齐提高到 0.37 m（`ArenaLayout.PadTopY=0.37`），塔台点击碰撞体相应放大，选择/建造环移到地面外圈。实拍 `02-preparation`、`04-combat`、`05-boss` 及 WebGL 截图中塔站在新塔座上、单位正常经过天门、圣坛未挡住路径。
- **路面与草地**：新增 Meshy 手绘贴图 `lane_albedo.png`（象牙方砖+金线云纹+玉嵌角+淡蓝符文+细苔，1024²）与 `grass_albedo.png`（笔触玉绿草甸、三叶草、苔与少量小花，1024²）。兵线改为每段连续贴面（世界周期 6.4 m）、两侧抬高金边与玉色灯线；转角改用同一贴图的圆形纹章并保留金/玉环；金色边在圆台前 1.52 m 自动截断，修复了 v3 第一轮里金边在圆台上方交叉、以及亮黄菱形/旧方尖碑/布旗与精细道具风格不搭的问题。实拍主路从 v2 的平涂米色方板变为可见金云纹、石缝与玉石细节的手绘铺面；草地有可见的笔触与蓝白小花。
- **保留与移除**：保留蓝色滚动护城河、水面莲花、草簇、小花、圆石与中央青莲、路灯光点；旧程序化圆球树、堆叠圆柱塔台、方尖塔、旧石门、旧悬浮水晶和旧布旗不再出现在正常构建中（前两者代码保留为素材缺失回退，后三项移除）。旧 v2 角色/骨骼动画、路径与塔台平面坐标、UI 与数值规则未变。
- **游戏灯光与后处理**：主光 1.55、冷补光 0.42、环境光 1.1、轻雾；Bloom 0.32（阈值 1.08）+ Vignette 0.17 + ColorAdjustments（曝光 +0.03、对比 6、饱和 10）。道具材质用 2K 基础色贴图、轻微提亮与 0.2–0.3 光滑度，无烘焙光照文件。

v3 美术相关任务/花费（完整 ID 与源路径见 [`Docs/ASSETS.md`](Docs/ASSETS.md)）：4 张道具概念图 + 2 张手绘材质图（`nano-banana-3`，各 4，共 24）+ 4 次 `image-to-3d`（`meshy-smart-topology-latest`、三角拓扑、`meshy-n1` 2K，各 20，共 80）= **104 credits**。v3 前余额实际查询 906，v3 后按任务扣费约 802。v3 无角色或动画改动。

## 3. 自动测试

### EditMode（12 / 12，0.042 s）

仍覆盖资源、5 波编成 57 只、塔/升级数值与累计倍率、敌人属性、奖励/生命/胜负、索敌优先与稳定破平、6 个塔台在板内且距路 ≥2 m、路径采样、角色目录映射；`PadTopY` 由 0.18 改到 0.37 后全部通过。文件：`TestArtifacts/editmode-results.xml`。

### PlayMode（7 / 7，50.065 s）

`result=Passed, total=7, passed=7, failed=0`。测试文件：`FullGameFlowPlayModeTests.cs`、`NormalEconomyPlayModeTests.cs`、`CharacterPresentationPlayModeTests.cs`。

| 测试 | 耗时 s | 结果/验证 |
|---|---:|---|
| `AttackHitAndDeathClips_PlayAndMoveTheSkeleton` | 2.266 | 法师/游侠 Attack、兽人 Hit+Death、座狼 Death、食人魔 Hit+Death 共 7 个单次片段，0.28 s 内骨骼签名均变化 |
| `FrontViewProof_AnimatedCharactersStayIntactAndFaceTheCamera` | 0.713 | 五 wrapper identity 朝向、+Z 正面回拍并播放 Idle/Move；断言骨骼变化；输出并人工查看 `character-facing-front-proof.png`，五角色（含座狼 90° 修正）正面朝镜头、体型正确 |
| `RequiredAnimationClips_LoadForAllFiveCharacters` | 0.166 | 五角色 Idle/Attack/Move/Hit/Death 必需片段及长度；MissingAssetCount=0 |
| `AllFiveMeshyCharacters_LoadAtAuthoredMetreHeight` | 0.266 | 五角色蒙皮/骨骼跨度处于米制包络、pivot 比例正确、材质贴图存在 |
| `DefeatPath_LeakLowersLivesThenRestartResetsTheRun` | 2.924 | 不建塔漏怪扣血 → 生命 0 失败 → 重启复位 |
| `VictoryPath_BuildsUpgradesPausesAndClearsAllFiveWaves` | 19.083 | 建 6 塔满级、暂停/恢复、1×/2×、5 波含 1,300 血独眼督军、胜利/重开；生成 01–08 共 8 张 1600×900 截图；新版地图与角色在此真实渲染 |
| `StartingGold_WithEarnedIncomeOnly_ClearsAllFiveWaves` | 24.448 | 真实初始 120 金币、只靠击杀与清波收入、固定 13 步/18 上限策略；**19/20 生命、550 花费、166 剩余金币**。5× 时间倍率仅压缩 CI 等待，移动/弹道/奖励/动画均真实运行 |

**限制**：正常经济测试证明存在可通关路径，不是完整平衡或真人难度调查；不同一次运行中生命/余金可在合理范围波动（v2 某次为 20/172，本次最终 v3 为 19/166，均通关）。Unity 批处理测试写出 XML 后常不自行退出；脚本检测到 XML 后终止编辑器，须以 XML 结果为准。

PlayMode 截图（1600×900，`Docs/Screenshots/` 与 `TestArtifacts/`）：`01-menu`、`02-preparation`、`03-tower-selected`、`04-combat`、`05-boss`、`06-victory`、`07-pause`、`08-defeat`，已由图像工具逐张抽检（至少 02/04/05 及 WebGL 关键图直接查看）。

## 4. WebGL 构建与浏览器实测（v3）

- 构建：`BuildTarget.WebGL`、模板 `PROJECT:Emberwatch`、未压缩、512 MB。日志 `TestArtifacts/webgl-build.log`：`WebGL build succeeded ... result=Succeeded | errors=0 | size=89271767`。比 v2 65.2 MB 增加约 24 MB（四个 2K 贴图道具 + 两张手绘纹理 + 约 360k 静态三角面，随后天门换成用户提供的 Tuff Ash Portal 的 115,834 面轻量网格与 2K PBR 贴图）。
- 输出：`Builds/WebGL/{index.html, README-WebGL.txt, Build/}`；`README-WebGL.txt` 提示必须通过 HTTP 服务打开。`Assets/link.xml` 保留 `PhysicsModule` 与 `AnimationModule`；URP/Lit 变体仍靠 `Resources/Materials/RuntimeLit.mat` 保留，Noto Sans SC 中文字体保持内置。
- 实测环境：本地 `Tools/serve_webgl.py --no-browser`，`http://127.0.0.1:8765/`，Chrome 159 headless + SwiftShader WebGL 2.0，新 `chrome-profile-v3`；CDP 鼠标按下/释放间 140 ms；1600×813 截图。
- 步骤与结果：
  1. 加载完成，菜单背景可见 v3 高精地图；截 `webgl-portal2-menu.png` → `Docs/Screenshots/webgl-menu.png`。
  2. 点击“开始守卫”(800, 479)：进入第二轮准备，金币 120、20/20、波次 1/5、倒计时 27 s；截 `webgl-portal2-prep.png`（空间塔台显示新莲华塔座，无角色），对应 `webgl-preparation.png`。
  3. 点击空塔台 #2 (688, 416) → 选中（点击日志无异常）。
  4. 点击游侠塔卡片 (560, 752) → 游侠出现在塔座上，金币 120→80，射程环/面板显示 I 级（点击日志无异常）。
  5. 点击升级 (1110, 752) → II 级（累计投入 75；面板显示伤害 13.1、间隔 0.65 s、射程 7.2 m），金币 45，截 `webgl-portal2-upgraded.png`。
  6. 等准备倒计时结束自动开始第 1 波，约 30 s 后截 `webgl-portal2-combat.png`：场上 2 只兽人、金币 69、传送门 20/20，射程环、真实塔与敌人、路灯光效均正常（升级后的金币从 45 增至 69 为击杀收入）；左上出生门可见带青色符文的 Tuff Ash Portal。
- 4 次 CDP 点击日志（`TestArtifacts/webgl-portal2-click-{start,pad,ranger,upgrade}.log`）各自约 18.6 KB，扫描异常/NullReference/缺失 Collider/Shader error 的计数均为 **0**；仅存在已知环境提示（SwiftShader `GPU stall due to ReadPixels`、AudioContext autoplay）。
- 最终 WebGL 截图复制为 `Docs/Screenshots/webgl-{menu,preparation,upgraded,combat}.png`。
- **未做**：WebGL 里手动打满 5 波；真实 GPU 桌面 Chrome / Safari / Firefox / 公网静态托管复测；v3 静态模型只在 Chrome SwiftShader 下测了 WebGL，性能未作基准。 

## 5. macOS 构建与启动

- 构建日志 `TestArtifacts/mac-build.log`：`Build succeeded ... result=Succeeded | errors=0 | size=165252243`（约 157.6 MiB；v3 资产与 Tuff Ash Portal 使体积比 v2 增大）。
- `Builds/macOS/Emberwatch.app`：`CFBundleIdentifier=com.emberwatch.td`、`CFBundleShortVersionString=1.0.0`，`file` 显示为 **x86_64 + arm64** Mach-O 通用二进制；独立 `codesign --verify --deep --strict` 通过（ad-hoc；未公证）。
- 实际启动：`open -n Builds/macOS/Emberwatch.app` 后等待 10 s，测试实例 PID 18699 存活；`~/Library/Logs/Emberwatch Workshop/Emberwatch TD/Player.log` 显示 `Using device Apple M1 (high power)`、`Initializing Metal device caps: Apple M1`、`Metal RecreateSurface ... 2880x1740`、`[PhysX] Initialized`、`UnloadTime: 2.2265 ms`；日志中 Exception/Error/NullReference 为 0。随后终止实例。
- **未做**：macOS 独立应用中手动点击一局；其逻辑/UI 由 PlayMode 全流程与 WebGL 真实点击分别覆盖。

## 6. 动画/朝向的仍有效验证（v2 引入，v3 未回退）

- **朝向**：Meshy 绑定后，四类人角色 FBX 原始正面 +Z、座狼四足导出的正面为 −X；`CharacterCatalog.YawOffset` 设为 0（mage/ranger/grunt/ogre）与 90（wolf），Tower/Enemy 控制器把 +Z 朝向目标/运动方向。`character-facing-front-proof.png` 为五角色从 +Z 回拍，全部正面（v3 本轮重生成并人工查看）。修正了用户指出的“方向反了”。
- **原生片段**：法师/游侠 Idle+Attack；兽人/食人魔 Slow_Orc_Walk_inplace+Hit_Reaction+dying_backwards；座狼 Running（来自自身四足 rig 附带的 Running.fbx）+wolf_dead（动作库）。移动/攻击/受击/死亡片段全部真实驱动骨骼；攻击播放速度按射速换算（游侠 5 s→约 0.62 s），受击短暂后回 Move，死亡播放后销毁，无旧版程序化假动作。
- **关键踩坑（已修复并有复测）**：不能把 rig 自带 Walking 混入人类动作 FBX（会毁坏蒙皮，故兽人/食人魔改用各自最终动作包内原生片段，ogre 为此外加了 9-credit 最终动作任务）；`Animation.Stop()` / 首帧前的 Renderer.bounds 在 Meshy 人类 FBX 上会暴露约 100× 的退化 rest 状态，不能用于归一化；技能/动作库 ID、片段长度、rig 任务与消耗见 `Docs/ASSETS.md`。v3 中重开全部 7 项 PlayMode 测试，骨骼动画、朝向证明与正常经济通关均再次通过。

## 7. 未验证、限制与假设

- **尚未在真实 GPU 桌面 Chrome、Safari、Firefox、移动端或公网托管上测试 WebGL v3**；已测的是 Chrome 159 headless + SwiftShader。截图不证明真实 GPU 帧率。
- **视觉定位**：v3 使用 4 个高精 Meshy 道具 + 2 张手绘材质，在树木/建筑/路面层次上比 v2 明显更接近高端 MOBA；但仍是单场景、静态道具、有限贴图（多数为 `meshy-n1` 2K 基础色；用户提供的 Tuff Ash Portal 另有法线与光滑度贴图）、少量程序化点缀拼接，没有 AAA 动画师/环境艺术家级精修，不能保证与《王者荣耀》当前版本的成品品质等效；也未复制其具体地图与元素设计。用户提供的 Tuff Ash Portal 为控制 WebGL 包体，从 2,075,428 面优化到 115,834 面（UV 感知顶点聚类）；在 3× 放大下其薄片/晶体边缘可能存在少量纹理噪声，正常地图比例下不明显。
- 动画仍为 Legacy 片段/简单交叉淡切，无 IK、脚步对齐、攻击命中帧精确同步；攻击弹道按冷却生成；敌人受击为短暂缩身片段；Meshy 角色约 6–10k 三角面。
- WebGL 未压缩约 85.1 MiB（v3），无 Gzip/Brotli、分包、Service Worker 或自适应分辨率；SwiftShader 下加载与交互较慢；未测低端设备。
- 未做真人难度平衡验证；正常经济脚本虽然这次 19 生命通关，但不同运行会有小数波动，证明的是存在可通关路径而非平衡质量。没有 Windows 构建、手柄、触屏、存档、多地图或设置菜单。
- 未修改/验证 Unity 2022.3 以外的编辑器版本；WebGL Build Support 是后装到本机 2022.3.59f1c1 的。
- 已知 Unity 内部 `Hidden/Universal/HDRDebugView` 在 SwiftShader 下的不支持提示、浏览器 autoplay 提示仍可能出现，但未导致脚本异常或画面缺失。

## 8. 复跑入口与证据

```bash
UNITY=/Applications/Unity/Hub/Editor/2022.3.59f1c1/Unity.app/Contents/MacOS/Unity
# EditMode
"$UNITY" -batchmode -runTests -projectPath "$PWD" -testPlatform EditMode \
  -testResults "$PWD/TestArtifacts/editmode-results.xml" -logFile "$PWD/TestArtifacts/editmode-unity.log"
# PlayMode（可追加 -testFilter Emberwatch.Tests.CharacterPresentationPlayModeTests）
"$UNITY" -batchmode -runTests -projectPath "$PWD" -testPlatform PlayMode \
  -testResults "$PWD/TestArtifacts/playmode-results.xml" -logFile "$PWD/TestArtifacts/playmode-unity.log"
# 构建
"$UNITY" -batchmode -quit -projectPath "$PWD" \
  -executeMethod Emberwatch.EditorTools.EmberwatchEditorTools.BuildWebGLFromCommandLine
"$UNITY" -batchmode -quit -projectPath "$PWD" \
  -executeMethod Emberwatch.EditorTools.EmberwatchEditorTools.BuildMacFromCommandLine
```

- 结果 XML：`TestArtifacts/editmode-results.xml`（12/12）、`TestArtifacts/playmode-results.xml`（7/7）；日志同名 `*-unity.log`。
- 构建日志：`TestArtifacts/webgl-build.log`（89,271,767 bytes）、`TestArtifacts/mac-build.log`（165,252,243 bytes）；产物 `Builds/WebGL/`、`Builds/macOS/Emberwatch.app`。
- 截图与证明：`Docs/Screenshots/`（01–08 PlayMode 1600×900；`webgl-*.png` WebGL 1600×813；`character-facing-front-proof.png`；并保留 v1 概念图与 3D 预览图）。
- 资产来源/任务/花费/片段与时长：`Docs/ASSETS.md`、`ArtSource/MapV2/`、`ArtSource/Characters/`。
- 本地启动：`Open-Emberwatch-Web.command`（WebGL 需 HTTP，不可 `file://`）、`Open-Emberwatch.command`。
