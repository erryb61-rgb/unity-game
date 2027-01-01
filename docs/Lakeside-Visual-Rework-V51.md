# 湖畔初练 V5.1：红蓝元素特效与验收记录

状态：本版已完成并取证。**333 条规则断言、15 项扫掠检查、桌面交互回归、新 Shader 编译、Windows 构建 0 错误 / 0 警告及成品启动检查通过**；三种正常窗口三连爆均达到 V5 帧率九成门槛。VIVE 真机尚未验证。

本轮以 `1f6216b`（V5）为基线，按[原始 V5.1 调参稿](reviews/Lakeside-V51-Feedback-2027-01-01.md)执行。用户确认“按文字实现”；稿中提到的概念 GIF、球体对比图未提供，因此本版依据文字规定的配色、数量、形态与时序实现，不宣称与缺失参考素材逐帧一致。沿用 Unity 2022.3.62f3c1 和 Built-in 管线，仅修改第 1 关的命中表现与三色球体材质。

## 本版做了什么

| 项目 | 实现与设计理由 | 核对证据 |
| --- | --- | --- |
| 蓝球雷霆 | 普通 / ≥5 / ≥10 分别有 12 / 14 / 16 道主电弧，每道有分支、折线变化、白芯与蓝色外晕。电弧合并为两组网格绘制，保留丰富形态并控制开销。配合蓝白细小火花，形成与红球不同的元素反馈。 | [蓝球 150ms](../Previews/LakesideReworkV51/C-Blue-Hit-150ms.png)、[蓝球五时刻拼图](../Previews/LakesideReworkV51/BlueHit-Timeline.png)及蓝球动态。 |
| 红球烈焰粒子 | 普通 / ≥5 / ≥10 分别为 620 / 650 / 680 颗独立小火星，白黄、橙、红分层，向外爆开后留有上飘余烬。没有火焰团、烟雾团，爆发密度由可分辨的小粒子组成。 | [红球 150ms](../Previews/LakesideReworkV51/R-Red-Hit-150ms.png)、[红球五时刻拼图](../Previews/LakesideReworkV51/RedHit-Timeline.png)及红球动态。 |
| 微碎片 | 普通 / ≥5 / ≥10 为 220 / 240 / 260 颗有曲率和闭合厚度的透明微碎片，实际宽度约 7–11.7mm，约为 140mm 球径的 1/20–1/12。先继承球色与边缘亮感，300ms 后同批粒子转为蓝白光尘或橙色火星，避免 V5 大花瓣感。 | 两色 0 / 60 / 150ms 核对细碎散射，300 / 600ms 核对化尘与收束。 |
| 金光层 | 独立金光粒子 80 / 110 / 140 颗；少量大柔点约 23–29mm，多数小火星约 7–13mm，配合加宽、柔边渐隐的金色光痕。采用规定的绝对尺寸与分层，不声称每一颗都比 V5 放大 2–3 倍。 | 两色 150ms 原图、[五连击](../Previews/LakesideReworkV51/E-Combo5-Hit-150ms.png)、分层可见性报告。 |
| 局部金晕 | 核心短闪之外加入直径约 280mm、150ms 内退出的柔金晕，仅覆盖接触区域；不产生全屏白闪、频闪、震屏或真实灯光。 | 两色 60ms 原帧与动态，150ms 时金晕已结束，应以独立金点核对金光层。 |
| 十连击圣光 | 红蓝元素继续保留，再叠加 3 道局部下落光柱、12 片曲面羽毛和 2 道地面金环，最多 17 个元素、600ms 内退出。光柱避开顶栏，并以局部覆盖避免被拳套遮没；羽毛和地环保持正常深度测试。地环按击中方向投影到可见前景地面，以保留奖励提示的可见性。 | [十连击 150ms](../Previews/LakesideReworkV51/F-Combo10-Holy-150ms.png)与圣光动态；最终原帧中，光柱、羽毛及地环均单独测得可见像素。 |
| 绿球误触 | 沿用 24 片暗绿 / 琥珀色碎壳缓慢下坠、原有琥珀提示及 160ms 红边警示。没有雷霆、火星、金点或圣光庆祝；原逻辑目标按既有方式变暗并保留 × 至窗口结束。 | [误触 150ms](../Previews/LakesideReworkV51/D-GreenWarning-150ms.png)、[下坠 400ms](../Previews/LakesideReworkV51/D2-GreenFall-400ms.png)。 |
| 三色能量球 | 共用同一材质，仅换主色：清透球心、明亮菲涅尔边缘、克制的流动星云与星点。左上细长柔光斑与小亮点替代大白圆斑，下方有环境反光，上浅下深，蜂窝降为暗纹。使用原有外辉光，球尺寸与绿色 × 不变。 | [A：五球视觉预览](../Previews/LakesideReworkV51/A-VisualPreview-5Balls.png)，用于同时核对红、蓝、绿的识别与材质。 |

微碎片采用批量 Mesh 粒子，300ms 时切换为同一批粒子的 Billboard 光尘，不增加粒子数量。红蓝爆发总时长约 780ms，绿球碎壳约 660ms，圣光不超过 600ms。全部复用六个特效槽，无命中时新增对象、材质或光源，无实时特效阴影。相机方向速度上限为 0.35m/s；粒子中心在距相机 0.60m 以内逐步淡出、0.50m 以内不可见。桌面与 VR 使用同一生产参数，实际双眼舒适度仍待设备测试。

地面金环并非直接放在近处球心正下方：该处通常低于第一人称视野。它保留击中的左右方向，向可见前景投影约 3.4m 后向下检测地面，使用世界水平环。可见石板本身没有独立碰撞面，因此在较低的 Terrain 碰撞面之上，优先使用缓存石板 Renderer 顶部高度，并留约 15mm 余量，避免地环落到石板下方；没有为此新增碰撞体。此处是可读性取舍，不应描述成精确落在球心垂直投影位置。

## 原图、时序与动态的取证口径

验收原图全部是同机位 **1920×1080、4×MSAA 的 Unity 运行时相机输出**。没有后期修图、补画粒子、替换背景或使用概念图冒充实机。两张拼图只对原帧缩放排版、添加图外时间标签；各原帧保存在 `Sequence`：

- [蓝球五时刻拼图](../Previews/LakesideReworkV51/BlueHit-Timeline.png)：`Blue-000/060/150/300/600ms.png`。
- [红球五时刻拼图](../Previews/LakesideReworkV51/RedHit-Timeline.png)：`Red-000/060/150/300/600ms.png`。

运行时 `Spawn` 沿用原有随机数，将有效目标分配为红球或蓝球。采集工具选择正式回合里实际出现的首个蓝球与首个红球，不按会话初始排表猜颜色，也不修改随机数、目标颜色、出球时序、成绩或连击。普通、五连击、十连击均通过原桌面拳套动画与扫掠接触取得。A 图明确标注为独立五球视觉验收预览，不是正式关卡新增出球模式；另保留 [B：正式进行中](../Previews/LakesideReworkV51/B-Formal-Playing.png)。

精确 0ms 在接触回调中同步渲染，可能早于同帧后续 HUD 文本刷新；60ms 起反映正常刷新后的得分。实际特效年龄、球种、命中、连击及各层计数分别记录在[采集清单](../Previews/LakesideReworkV51/capture-manifest.json)和[采集记录](../Previews/LakesideReworkV51/capture-evidence.txt)中。

| 动态 | MP4 | GIF |
| --- | --- | --- |
| 蓝球普通命中 | [Blue-Hit.mp4](../Previews/LakesideReworkV51/Blue-Hit.mp4) | [Blue-Hit.gif](../Previews/LakesideReworkV51/Blue-Hit.gif) |
| 红球普通命中 | [Red-Hit.mp4](../Previews/LakesideReworkV51/Red-Hit.mp4) | [Red-Hit.gif](../Previews/LakesideReworkV51/Red-Hit.gif) |
| 十连击圣光 | [Combo10-Hit.mp4](../Previews/LakesideReworkV51/Combo10-Hit.mp4) | [Combo10-Hit.gif](../Previews/LakesideReworkV51/Combo10-Hit.gif) |
| 三段合辑 | [V51-Elemental-Comparison.mp4](../Previews/LakesideReworkV51/V51-Elemental-Comparison.mp4) | [V51-Elemental-Comparison.gif](../Previews/LakesideReworkV51/V51-Elemental-Comparison.gif) |

动态使用固定 100Hz 模拟时钟、50fps 原帧采样，以模拟时间 1 倍速播放。合辑选取同一回合的三个约 0.82 秒片段，按蓝球 → 红球 → 十连击衔接，总长约 **2.46 秒**；事件之间的等待被裁去。它证明生产特效的运动与差异，不证明机器实时达到 50/100fps，也不是人工试玩或 VIVE 佩戴录像。没有添加音轨或合成特效，GIF 仅为便于显示而缩放及降低采样率。

## 分层可见性与 V5 对照

在同一个实际模拟帧、同一相机下，先输出完整画面，再临时隐藏某一生产层进行诊断并立即恢复。RGB 任一通道绝对差值至少 2 的像素计为该层影响像素。交付的原图及动态源帧始终保留完整特效。分层结果见 [layer-visibility.json](../Previews/LakesideReworkV51/layer-visibility.json)。

| 状态 | 金光点影响像素 | 元素点影响像素 | 电弧 / 圣光影响像素 |
| --- | ---: | ---: | ---: |
| 蓝球普通 60ms | 28,428 | 21,541 | 106,102 |
| 蓝球普通 150ms | 22,495 | 14,137 | 101,310 |
| 红球普通 60ms | 43,483 | 63,907 | 不适用 |
| 红球普通 150ms | 42,082 | 79,930 | 不适用 |
| 十连击 150ms | 63,159 | 32,521 | 圣光 29,443；电弧 197,220 |

十连击 150ms 的圣光分项影响像素为：**光柱 23,049、羽毛 5,976、地环 1,377**。各层有重叠，应分别查看，不能直接相加。

V5 普通命中 60ms 的旧“混色光点层”记录为 **106 个影响像素**。V5.1 将金光与元素光点拆成独立层，数量、颜色和大小构成也已变化；该数字用来说明旧层偏弱的背景，不应当作完全同类样本直接宣称严格倍数。电弧和元素点各自的影响像素可能重叠，不能将两层计数相加当作去重后的总像素面积。

## 验证、预算与性能

| 检查 | 本版结果及证据 |
| --- | --- |
| 规则与桌面回归 | **333 条规则断言、15 项扫掠检查通过**；包含首球拳套动画、暂停 / 恢复、重试、三星彩局与目标池复用。[运行报告](../Previews/LakesideReworkV51/play-verification.json)。 |
| 视觉与资源检查 | 新 Shader 编译通过，微碎片网格有厚度且法线有限；粒子系统与渲染器复用，无新增灯光或实时阴影。最终源版本复核通过：六槽、390 个固定渲染器、18 个批量粒子系统保持复用。 |
| V5 保护范围 | **904 个既有项目文件受保护**；HUD、规则、判定、计分、时长、出球表、场景、拳套、XR 输入及既有触觉保持不变。仅允许命中特效、球体 Shader 与必要的编辑器构建 / 验证入口变化。[范围检查](../Previews/LakesideReworkV51/scope-check.json)。 |
| Windows 构建 | **Succeeded，0 错误 / 0 警告，409,518,208 字节（约 390.5 MiB）**。[构建报告](../Previews/LakesideReworkV51/build-report.txt)。 |
| 成品启动冒烟 | **启动 25 秒仍运行**，场景加载后标记存在，托管异常 / Shader 错误匹配为空。[启动记录](../Previews/LakesideReworkV51/player-smoke.txt)。 |
| main 提交 | 最终短哈希与推送结果见最终交付答复及仓库记录。 |

单次保守元素上限为 **1200**，三次同时播放上限为 **3600**。计数包含微碎片、元素点、金点、主电弧与分支的双描边、光痕、核心、金晕、弱环和圣光；它比只计算 ParticleSystem 粒子更严格。电弧虽然合并为两组网格绘制，仍按主弧 / 分支描边计入预算。设计数量不能替代实际运行峰值，以下以最终成品报告为准。

性能单独使用正常可见 Windows Player、1920×1080、4×MSAA，关闭固定捕获时钟、垂直同步和帧率上限。先预热，再分别测无特效基线与三个最高档特效并发；用真实墙钟记录 Update 帧间隔，并通过相机 `OnPostRender` 计数确认发生正常绘制。后台批处理的启动检查不作为帧率证据。红色、蓝色与混色三种压力场景分别测量：

| 三连爆场景 | 正常绘制帧数 / 时长 | 平均 fps | P95 / 最差帧间隔 | 单次 / 并发峰值 | 相对 V5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 三红最高档 | 599 / 3.006s | 199.29 | 5.69 / 22.60ms | 1116 / 3348 | 98.76% |
| 三蓝最高档 | 598 / 3.004s | 199.04 | 5.79 / 23.14ms | 792 / 2376 | 98.64% |
| 混色最高档 | 594 / 3.004s | 197.74 | 5.69 / 24.64ms | 1116 / 3024 | 97.99% |

V5 已有正常窗口三连爆参考值为 **201.7888fps**，本轮九成门槛约 **181.61fps**。本版三种场景均超过门槛，未为过线降低约定粒子数。设备为 **NVIDIA GeForce RTX 5060 Laptop GPU / Direct3D11**；三种测试均 `batchMode=false`、`renderedCadenceVerified=true`、`captureFramerate=0`、错误列表为空，主相机绘制帧数与采样帧数一致。池化渲染器 390→390，场景灯光 1→1，未产生额外对象增长。原始报告：[三红](../Previews/LakesideReworkV51/performance-Red.json)、[三蓝](../Previews/LakesideReworkV51/performance-Blue.json)、[混色](../Previews/LakesideReworkV51/performance-Mixed.json)。每种约 3 秒、4 组最高档三连爆的样本只验证本机桌面表现。短测存在设备频率和系统状态波动，墙钟帧间隔不是 GPU 时间戳、头显帧率或光子延迟。

## Windows 打开与运行

Unity Hub 添加含 `Assets`、`Packages`、`ProjectSettings` 的 `bitting` 根目录，使用 **Unity 2022.3.62f3c1**，打开 `Assets/Scenes/LakesideInitial.unity` 后点击 Play。

重新构建：菜单 **Fuji Boxing → Build Visual Rework V5.1 Windows**，或执行 `FujiBoxing.EditorTools.LakesideBuild.BuildVisualReworkV51()`。输出 `Builds/LakesideVisualReworkV51/LakesideInitial.exe`。本机已生成该可运行目录，并通过启动检查；运行时必须保留整个 Data、Mono、UnityPlayer 等配套目录。构建和缓存不上传 Git，源项目、策划与精选证据随仓库提交。

桌面模式：鼠标瞄准，左 / 右键模拟左右拳，空格开始，P / Esc 暂停，R 重试。VIVE Pro 2：先确认 VIVE Console、SteamVR / 当前 OpenXR 运行时和双手追踪正常，再运行同一程序或 Unity Play；控制器驱动原有拳套，扳机或近触操作菜单。校准与既有双手独立触觉说明见[运行说明](LakesideInitial-HowToPlay.md)。

## 未采用或未验证的部分

- 没有实际佩戴 VIVE Pro 2；双眼立体粒子、近脸舒适度、手柄贴合、真实触觉及目标设备帧率均待真机检查，不由桌面测试推导。
- 未使用缺失的概念 GIF / PNG，因此只按文字要求实施，不作逐帧复刻承诺。
- 金点遵循稿中“约球径 1/6 和 1/20”的绝对尺寸分层；未将 V5 所有既有大柔点统一再放大 2–3 倍，以免与绝对尺寸及分明粒子的目标冲突。金光可见性由实际分层数字与原图评审。
- 场景、拳套与自然景物精度沿用 V4 / V5，仍有程序化形态与重复感。元素特效采用解析运动、批量粒子与程序着色，不是物理破碎、体积火焰或真实环境光照；不会把局部加色光晕写成真实 Bloom 照亮景物。
- 新增网格、柔点 / 火星纹理与 Shader 为项目内程序生成，未购买或下载第三方新资产；既有场景来源继续见 [ASSET_SOURCES.md](../Assets/FujiRealism/ASSET_SOURCES.md)。
