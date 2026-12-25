# 湖畔初练实现与验证记录

本页保留首个可玩版本的验证基线。后续画面增强、最新Windows路径与动画记录见 [画面增强说明](Lakeside-Visual-Polish.md)；Previews中的自动验证报告与截图会随当前版本刷新。

入口：`Assets/Scenes/LakesideInitial.unity`。Windows构建：`Builds/LakesideInitial/LakesideInitial.exe`（运行时保留同目录全部配套文件）。

## 已完成的行为

60秒、20个随机红蓝目标与8个绿球；非交互预告；拳套外部进入与速度阈值；扫掠判定；绿球单次误触；连击、分数与三星；准备/倒计时/运行/暂停/结算；重试；独立声音/触觉开关；本地纪录；VIVE输入、追踪中断暂停、站位原点变化保护及桌面出拳试玩。

界面使用现有风景为背景、烟蓝半透明面板、象牙白文字与香槟金边框。拳套采用黑、白、金造型；红蓝绿目标配文字与禁止标记。原场景保留，游戏场景单独关闭待适配的单相机反射及后处理。

## 自动验证证据

`Previews/Lakeside-play-verification.json`：

- 7组规则检查、333条断言；15项扫掠、布局与暂停边界检查。
- 实际Play Mode推进40帧、0.6667秒模拟时间；使用captureFramerate=60，不是实时帧率测试。
- 第一球由真实桌面拳套动画与扫掠接触命中，产生一次命中及反馈。
- 暂停冻结、恢复、完整三星局、失败局、重试与返回准备均通过。
- 全中脚本局：20命中、8成功避让、0误触、2200分、三星。
- 两轮目标视觉池均为28个；运行Error/Exception/Assert记录为空。

第一球之外的完整局验证通过脚本提供合法接触与推进时钟，不能解释为人类试玩成绩。四张PNG由当前Unity相机渲染，文件名Ready/Playing/Paused/Results；不是AI概念或头显截图。

`Previews/Lakeside-player-build.txt`：Windows x64构建成功，0错误、0警告，构建报告总量352,285,873字节；主程序666,624字节，依赖同目录Data、UnityPlayer及Mono等文件。

## 视觉复核

palette discipline: 3/5 — 游戏层固定黑蓝、象牙白与香槟金，目标色稳定；现有花田饱和度仍较强。

style uniformity: 3/5 — 同一环境光照下的拳套与场景，交互层采用明确玻璃面板语言；拳套仍为首版程序造型。

lighting depth: 3/5 — 山、湖、树木和近景有日光、阴影与远近关系；游戏场景优先使用简单XR渲染基线。

silhouette: 3/5 — 第一人称拳套具有拇指、拳面与袖口，双手轮廓可辨。

UI intentionality: 4/5 — 中文标题、HUD、规则、三个动作按钮和反馈色有统一布局，透明排序问题已经修复。

feedback visibility: 3/5 — 目标环、局部碎光、命中提示、计分、暂停和星级可见；触觉效果仅完成代码接入。

首轮截图发现HUD被玻璃排序遮暗、拳套遮住按钮；修复显示队列并调整桌面站姿后重新截图与跑流程。末次检查未发现文字丢失、关键按钮遮挡或界面裁切。

## 设备验证边界

当前自动验收没有活动头显，因此尚未验证VIVE双眼显示、控制器实物朝向、舒适触达、物理振动或90/120Hz性能。已保存官方OpenXR/Vive控制器配置、MultiPass与Both输入后端；需要在用户真实运行时与设备上完成上述验证。

## 使用的实现参考

遵循Unity技能中的Playable Loop、Game Feel、Game Shell和Visual Scorecard检查思路，并使用2022.3版本的InputDevices及动态系统字体API。XR技能的Unity6专用脚本不用于该2022.3项目；本次通过Package Manager和2022编辑器公开API配置。包解析版本保存在Packages/packages-lock.json。
