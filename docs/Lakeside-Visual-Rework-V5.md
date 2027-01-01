# 湖畔初练 V5：五层球壳碎裂特效与验收记录

状态：本版已完成五层表现、五时刻原帧与拼图、1.64 秒动态片段、五张验收原图，以及 **333 条规则断言、15 项扫掠检查、Windows 构建 0 错误 / 0 警告、成品启动检查与正常窗口性能测量**。视觉效果交由用户评审；VIVE 真机仍未验证。

本轮以 `b03e1ad`（V4）为基线，按[原始 V5 派发稿](reviews/Lakeside-V5-Feedback-2027-01-01.md)仅返工第 1 关的命中反馈。沿用 Unity 2022.3.62f3c1 与 Built-in 管线。V4 的环境构图、无连续玻璃边框、拳套、HUD、球色/大小/绿色 ×、出生动画和边缘反馈保持基线；不扩展第 2–6 关，不修改出球时序、计分、判定、关卡时长或连击阈值。

## 五层表现与核对位置

有效命中时，正常目标的可见物立即隐藏，由 24 片真正有内外曲面和侧壁的球壳网格接替；逻辑目标仍按原会话处理。碎片向各自球面法线散射并翻滚，光点、光痕、局部闪光和弱冲击环分别控制时序，避免继续以大金圈作为主角。

| 层次 | 本版实现与理由 | 图像或动态核对位置 |
| --- | --- | --- |
| 1. 立体球壳 | 24 片五/六边形曲面单元；外半径 70mm、内半径 67mm，厚度 3mm。初始拼成原球形，前 150ms 保留球色，之后普通档在 150–390ms 逐步转金边，≥5 为 150–300ms，≥10 使用全金。带随机翻滚、纵深散射、缩小与淡出，约 700ms 退出。 | [0ms 原帧](../Previews/LakesideReworkV5/Sequence/Normal-000ms.png)核对拼球起点；[60ms](../Previews/LakesideReworkV5/Sequence/Normal-060ms.png)与 [150ms](../Previews/LakesideReworkV5/Sequence/Normal-150ms.png)核对弧面、厚边和前后分散；[300ms](../Previews/LakesideReworkV5/Sequence/Normal-300ms.png)核对转金，[600ms](../Previews/LakesideReworkV5/Sequence/Normal-600ms.png)核对收束。 |
| 2. 加色光点 | 60/90/120 颗程序柔边光点，球形散射、强阻尼。多数小亮点配少量大柔光点，球色/金色向暖白过渡并缩小淡出，寿命约 440–720ms。正常档以球色碎片为主，金点初始占比约三成；≥5 约六成；≥10 全金。 | 普通 [C](../Previews/LakesideReworkV5/C-Formal-Hit-150ms.png)、连击 5 [E](../Previews/LakesideReworkV5/E-Combo5-Hit-150ms.png)、连击 10 [F](../Previews/LakesideReworkV5/F-Combo10-Hit-150ms.png)的接触点四周；动态片段核对先快后慢与大小变化。 |
| 3. 金色光痕 | 8/12/14 条细金色光痕，250ms 内拉长、收细并退出；≥10 增加轻微弯曲。用独立细线形成散射方向感，不放大冲击环代替此层。 | [60ms](../Previews/LakesideReworkV5/Sequence/Normal-060ms.png)、[C](../Previews/LakesideReworkV5/C-Formal-Hit-150ms.png)接触点外侧的细长金线，以及 [F](../Previews/LakesideReworkV5/F-Combo10-Hit-150ms.png)的弧形光痕。300ms 时已退出。 |
| 4. 局部核心闪光 | 单次 100ms 的柔和加色面片，限定在接触位置；仅该局部柔光覆盖拳套接触区域以避免被遮住，其余粒子保持深度测试。桌面与 VR 使用同一尺寸、透明度与距离淡出。不新增真实光源、不做全屏白闪或震屏。 | [60ms 原帧](../Previews/LakesideReworkV5/Sequence/Normal-060ms.png)球心的柔和亮部。精确 0ms 时透明度从零开始，150ms 时已结束，不能用这两帧证明闪光强度。 |
| 5. 弱冲击环 | 约 1.4mm 起始线宽、最高约 .13 透明度，快速扩散并在约 280ms 内退出，维持辅助定位作用。 | [60ms](../Previews/LakesideReworkV5/Sequence/Normal-060ms.png)及 [C](../Previews/LakesideReworkV5/C-Formal-Hit-150ms.png)碎片外侧的淡细环；与光点、碎片相比应是最弱层。 |

[五时刻拼图](../Previews/LakesideReworkV5/NormalHit-Timeline.png)将同一次普通命中的 0 / 60 / 150 / 300 / 600ms 原帧排版展示。拼图只缩放排版并添加图外时间标签；各张 1920×1080 原帧同时保留，不修图、不用概念图替换背景。另在同一 60ms 时刻逐层临时隐藏并恢复，仅作诊断：球壳、光点、光痕、核心闪光、弱环分别产生 17,822 / 106 / 1,784 / 13,140 / 53 个有差异的像素（RGB 通道差值至少 2），证明五层实际参与了渲染。诊断见 [layer-visibility.json](../Previews/LakesideReworkV5/layer-visibility.json)，交付原图和动态源帧均保留完整五层。正常有效反馈最长约 720ms，低于 800ms 上限；600ms 允许少量短寿命尾部仍在淡出，不应解释成已完全清空。

## 分级、误触与数量口径

| 原有分级 | 球壳网格 | ParticleSystem 光点 | 光痕 | 核心 / 环 | 单次保守元素上限 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 普通 | 24 | 60 | 8 | 1 / 1 | 94 |
| 连击 ≥5 | 24 | 90 | 12 | 1 / 1 | 128 |
| 连击 ≥10 | 24 | 120 | 14 | 1 / 1 | 160 |
| 绿球误触 | 24 | 0 | 0 | 0 / 0 | 24 |

这里的“保守元素”把球壳网格、光点、光痕、核心面片和冲击环全部计入，比只计算 ParticleSystem 粒子更严格。最高档单次设计上限 160，低于 200。正常窗口成品包实测单次峰值 **160**、三次最高档并发峰值 **480**，其中真正的 ParticleSystem 光点为 **360**；见[成品性能报告](../Previews/LakesideReworkV5/performance.json)。计数包括当时启用的渲染元素与存活光点，不是可见像素数。

绿球误触使用暗绿/琥珀色碎片，慢速下坠并在约 660ms 内淡出；没有庆祝用金点、光痕、核心闪光或扩散环。沿用原有连击归零与 160ms 红色边缘警示。为保持原判定流程，误触后的绿色逻辑目标仍按既有方式变暗并保留 ×，直到原目标窗口结束，不将其当作有效击破提前删除。

≥10 沿用 V4 的边缘金晕，飘字内容、位置、描边及弹出机制沿用原表现。桌面与 VR 调用同一个特效入口与参数表。所有片段复用六个特效槽；初始化共 246 个渲染器，命中时不创建新的球壳、粒子系统或光痕对象。相机方向速度上限为 0.35m/s，在距相机 0.60m 以内开始距离淡出、0.50m 以内完全不可见；这属于实现约束，双眼舒适度仍需设备验证。

## 原始截图与动态证据

机位沿用 V4：位置约 `(-1.00, 12.6948, -54.00)`、旋转 `(3°, 7°, 0°)`、FOV `62°`。全部验收原图为同机位 1920×1080 的 Unity 相机运行输出，4×MSAA。

| 编号 | 文件 | 状态及用途 |
| --- | --- | --- |
| A | [五球预览](../Previews/LakesideReworkV5/A-VisualPreview-5Balls.png) | 2 蓝、2 红、1 绿，画面明确标注独立视觉验收预览。仅核对三色球、拳套、HUD 与 V4 构图；不是正式关卡新增出球模式。 |
| C | [普通命中 150ms](../Previews/LakesideReworkV5/C-Formal-Hit-150ms.png) | 正式回合首个有效接触，核对球色碎片、光点、细光痕与弱环。 |
| E | [连击 5 命中 150ms](../Previews/LakesideReworkV5/E-Combo5-Hit-150ms.png) | 原桌面拳套和扫掠接触连续命中取得连击 5，核对更密光点及更明显金色。 |
| F | [连击 10 命中 150ms](../Previews/LakesideReworkV5/F-Combo10-Hit-150ms.png) | 同一正式回合连续命中取得连击 10，核对全金、14 条弧形光痕与 V4 边缘金晕。 |
| D | [绿球误触 60ms](../Previews/LakesideReworkV5/D-Formal-GreenWarning-60ms.png) | 原绿球接触结果，核对暗色下坠碎片、连击归零和仍在持续的原红边警示。 |

D 的 60ms 图中，暗色碎片被原绿球与拳套遮住较多；补充 [D2：同一次误触 400ms](../Previews/LakesideReworkV5/D2-Formal-GreenFall-400ms.png)核对下坠阶段，此时原有 160ms 红边警示已结束。

另保留 [B：正式进行中](../Previews/LakesideReworkV5/B-Formal-Playing.png)，用于区别正式出球与 A 的独立预览。

动态证据为 [MP4](../Previews/LakesideReworkV5/V5-Hit-Comparison.mp4)及 [GIF](../Previews/LakesideReworkV5/V5-Hit-Comparison.gif)。内容选取同一正式回合首个命中与第十个连续命中，各约 0.8 秒，按普通 → 连击 10 直接衔接，总长 **1.64 秒**；原回合两个事件之间的等待被裁去。源帧按固定 100Hz 模拟运行、50fps 采样，并以模拟时间 1 倍速度播放；没有补画粒子、叠加特效或添加音轨。

这段视频证明生产特效的运动与分级差异，**不证明机器实时达到 50/100fps**，也不是人工操作或 VIVE 佩戴录像。请求时刻与实际特效年龄、会话得分/连击/命中、各层实时元素数见[采集清单](../Previews/LakesideReworkV5/capture-manifest.json)及[采集记录](../Previews/LakesideReworkV5/capture-evidence.txt)。采集工具不为截图直接设置成绩、连击、出球时间表或判定结果。

精确 0ms 原帧在接触回调中同步渲染，早于该帧后续 HUD 文本刷新，因此该帧顶栏仍可能显示命中前数字；60ms 起的图像已显示正常更新后的得分。特效年龄和会话成绩分别记录在采集清单中。

## 本版验证与真实时钟性能

| 检查 | 结果及证据 |
| --- | --- |
| 原有规则断言 | 333 条通过，规则断言源码保持基线；[本版运行报告](../Previews/LakesideReworkV5/play-verification.json)。 |
| 桌面交互回归 | 15 项扫掠检查、首球拳套动画接触、暂停/恢复、重试、三星彩局和目标复用通过。完整回合 20 命中、0 绿误触、2200 分、3 星；托管错误列表为空。 |
| V5 表现检查 | 两个新 Shader 编译通过；六槽复用、五层实时数量、无真实灯光、无阴影、三次并发保守数量、绿球无庆祝层均通过。 |
| V4 保护范围 | [范围检查](../Previews/LakesideReworkV5/scope-check.json)：**232 个受保护文件与 V4 内容一致，通过**。Game 的允许差异仅为有效命中立即隐藏可见目标，以及将原球色传入新特效；规则、会话、XR 触觉、出生动画、HUD、拳套、场景与既有资产保持基线。 |
| Windows 构建 | **Succeeded，0 错误 / 0 警告，409,483,330 字节（约 390.5 MiB）**；[构建报告](../Previews/LakesideReworkV5/build-report.txt)。 |
| 成品启动冒烟 | 本版成品启动 **25 秒仍运行**，场景加载后标记存在，托管异常 / Shader 错误匹配为空；[启动记录](../Previews/LakesideReworkV5/player-smoke.txt)。 |
| main 推送 | 最终提交短哈希与推送结果见最终交付答复和仓库记录。 |

性能测试单独运行 V5 Windows 成品包：**正常可见窗口**、1920×1080、4×MSAA 相机渲染，关闭固定捕获时钟、垂直同步和帧率上限，使用真实墙钟记录连续 Update 帧的间隔。每阶段还用 `OnPostRender` 核对相机绘制次数与采样次数一致；本报告 `batchMode=false`、`renderedCadenceVerified=true`。后台批处理模式仅用于启动冒烟，不作为帧率证据。先预热 2 秒，随后同一 Ready 场景测量约 2 秒基线，再测量约 3 秒反复同时播放三个最高档特效；两阶段都保持相同场景与静止拳套。测试只隔离命中特效开销，不改变正式规则或成绩。

| 实测项目 | 无特效基线 | 三个最高档同时播放 |
| --- | ---: | ---: |
| 测量帧数 / 时长 | 391 / 2.001s | 606 / 3.003s |
| 平均帧率 | 195.42 fps | 201.79 fps |
| 帧间隔中位数 / P95 | 5.04 / 5.88ms | 4.89 / 5.54ms |
| 最差帧间隔 | 6.79ms | 10.68ms |

设备为 **NVIDIA GeForce RTX 5060 Laptop GPU / Direct3D11**。实测单次 / 并发峰值 **160 / 480**：72 球壳 + 360 光点 + 42 光痕 + 3 核心 + 3 弱环。共重复 4 组、每组 3 次；池容量保持 6 槽，渲染器 246→246、表现层 Transform 529→529、场景灯光 1→1，错误列表为空。平均帧率比例为 **103.3%**；短测存在时钟及设备状态波动，这次小幅上升不应解释为特效提高了性能。本次样本未见持续帧率崩落，最差帧间隔仍单独列出。原始结果放在 [performance.json](../Previews/LakesideReworkV5/performance.json)。墙钟 Update 间隔不是 GPU 时间戳、光子延迟或头显帧率；不能据此宣称 VIVE 达到目标刷新率，也不能由克制闪光直接推导光敏感使用者的舒适或安全结论。

## Windows 打开与运行

Unity Hub 添加含 `Assets`、`Packages`、`ProjectSettings` 的 `bitting` 根目录，以 **Unity 2022.3.62f3c1** 打开 `Assets/Scenes/LakesideInitial.unity`，点击 Play。

重新生成本版 Windows 程序：菜单 **Fuji Boxing → Build Visual Rework V5 Windows**，或执行 `FujiBoxing.EditorTools.LakesideBuild.BuildVisualReworkV5()`。输出为 `Builds/LakesideVisualReworkV5/LakesideInitial.exe`。本机已生成该可运行目录并完成启动检查。运行时保留整个目录中的 Data、Mono、UnityPlayer 等配套文件；构建和 Unity 缓存不提交 Git，源码及证据随仓库提交。

桌面模式：鼠标瞄准，左/右键模拟左右拳，空格开始，P / Esc 暂停，R 重试。VIVE Pro 2 模式：先启动并确认 VIVE Console、SteamVR / 当前 OpenXR 运行时和双手追踪正常，再运行同一成品包或 Unity Play；控制器驱动同一套拳套表现，扳机或近触操作菜单。既有双手独立触觉代码继续保留，操作和校准见[运行说明](LakesideInitial-HowToPlay.md)。

本轮没有实际佩戴 VIVE Pro 2。双眼立体粒子、碎片近脸舒适度、手柄贴合、真实触觉及目标设备帧率均列为真机待验项。

## 资产与尚存限制

本轮未购买、下载新第三方资产，未增加后期包或更换管线。新增球壳为程序化三维网格，柔边点纹理由程序生成，两种 Shader 为项目内新增代码；既有场景素材许可继续见 [ASSET_SOURCES.md](../Assets/FujiRealism/ASSET_SOURCES.md)。

V5 采用解析散射和自定义薄壳着色，不是物理破碎求解或大型商业特效资产。碎片数量、亮度和寿命按本场景的可读性预算收敛；没有新增真实光源照亮周围环境，也不将局部闪光写成体积光。环境、拳套与景物精度沿用 V4，仍有程序化形态和重复感。本轮不承诺照片级或“一比一”复刻；最终美术效果及与后续目标间的遮挡，需结合原图和实际试玩评审。
