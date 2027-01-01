# Fuji Spring World / 富士山春景

## 湖畔初练游戏

第1关已新增到 `Assets/Scenes/LakesideInitial.unity`。用 Unity 2022.3.62f3c1 打开后点击 **Play**，选择“开始挑战”：60秒内击打红蓝球并避开绿球，支持 VIVE PC VR 和无头显的鼠标试玩。详细操作见 [湖畔初练运行说明](docs/LakesideInitial-HowToPlay.md)。

当前 V5.1 按文字方案实现红蓝元素反馈：蓝球分支雷霆、红球数百颗独立火星、透明微碎片与独立金光；十连击叠加局部落光、羽毛和地面金环。三色能量球改为清透球心、亮边与克制星云，绿球误触保留暗色下坠。拳套、HUD、场景与玩法保持原有版本。成品在本机 `Builds/LakesideVisualReworkV51/LakesideInitial.exe`，须保留整个配套目录。两色五时刻拼图、动态片段、原图及验证数据见 [V5.1 验收记录](docs/Lakeside-Visual-Rework-V51.md)，历史基线见 [V5 记录](docs/Lakeside-Visual-Rework-V5.md)。

V5.1 仅修改第 1 关命中反馈及球体材质，保留原有玩法、计分、判定、时长、出球节奏及双手独立触觉。原有 333 条规则断言再次通过。五球同屏图为明确标注的独立视觉验收预览，不是正式关卡新增模式。动态证据使用固定模拟时钟，成品包性能另用正常窗口和真实时钟测量；VIVE 真机仍未验证。历史画面增强与交互过程分别保留在 [画面增强说明](docs/Lakeside-Visual-Polish.md) 和 [参考图对齐与交互更新](docs/Lakeside-Reference-Update.md)。

桌面：鼠标瞄准，左/右键出拳，空格开始，P或Esc暂停，R重试。VIVE：先确保 VIVE Console/SteamVR 及 OpenXR 运行时正常，控制器驱动拳套，扳机或近触选择按钮。

本项目构建入口已设为湖畔初练；下方保留原环境漫游场景的使用说明。自动化运行证据位于 `Previews/Lakeside-play-verification.json`，它验证桌面模拟与规则，VIVE真实手感及帧率仍需设备检查。

这是一个 Unity 2022.3.62f3c1 项目。项目根目录为当前 `bitting` 文件夹，后续游戏内容继续放入本项目的 `Assets` 中。

## 从 GitHub 获取项目

克隆仓库后，在 Unity Hub 中添加包含 `Assets`、`Packages`、`ProjectSettings` 的仓库根目录，用 Unity 2022.3.62f3c1 打开并等待资源导入、依赖包恢复。打开 `Assets/Scenes/LakesideInitial.unity` 后点击 **Play**，即可试玩湖畔初练。

完整策划方案、PDF、配图和操作说明见 [docs 资料目录](docs/README.md)。本仓库保留源项目及精选演示，`Library`、`Builds` 和其他本地生成目录不上传。克隆后可重新生成本版 Windows 程序：Unity 菜单 **Fuji Boxing > Build Visual Rework V5.1 Windows**，或调用 `FujiBoxing.EditorTools.LakesideBuild.BuildVisualReworkV51()`。

## 打开与运行

1. 在 Unity Hub 中选择 **Add project from disk**，指向本 `bitting` 文件夹，并用 Unity 2022.3.62f3c1 打开。
2. 打开 `Assets/Scenes/FujiSpringWorld.unity`。该场景已加入 Build Settings。
3. 点击 Unity 顶部的 **Play** 运行。

## 操作

- `W/A/S/D`：移动；鼠标：环视
- `Left Shift`：奔跑；`Space`：跳跃
- `Esc`：释放鼠标；左键点击游戏画面可重新锁定鼠标

## 场景区域

- 北：湖面、富士山与山麓松林
- 东：樱花坡与五重塔
- 南：芝樱花田、村落和入口
- 西：森林、溪流与木桥

场景已升级为细节版：扫描地表与岩石纹理、基于公开高程数据的富士山、分枝樱花与细节花簇透明纹理、密林及芝樱、实体瓦垄和栏杆、木构村屋、动态湖面平面反射、线性色彩与相机后处理。当前使用 Unity Built-in 渲染管线，无需额外付费资源或渲染包。运行提示可按 `H` 隐藏。当前效果与参考照片仍有差距，主要是植物整体形态、自然地貌过渡与建筑近景精度。

`Assets/FujiRealism` 保存新材质、纹理和网格，`Assets/Editor/FujiRealism.cs` 是细节场景生成入口，植被和建筑分别由同目录下的 `FujiVegetation.cs`、`FujiArchitecture.cs` 生成。可以直接在 Unity 中编辑并保存场景。**Fuji Scene > Build Detailed Spring World** 会重新生成细节场景，覆盖该场景的手动改动。原来的 **Rebuild Complete Scene** 是早期几何体版本，日常编辑请不要点击。

**Fuji Scene > Save Four Direction Previews** 可将当前 Unity 实际渲染输出到项目根目录 `Previews`。扫描贴图来源见 `Assets/FujiRealism/ASSET_SOURCES.md`。原始版本备份位于项目同级 `bitting-before-realism-20261215.zip`。
