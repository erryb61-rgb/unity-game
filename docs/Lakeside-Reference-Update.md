# 湖畔初练：参考图对齐与交互更新

> 历史更新记录：本文描述早期柱形占位手臂版本。当前视觉返工 V1 已移除长柱形手臂，仅保留拳套与短袖口，最新截图、构建入口和验证范围见 [V1 验收记录](Lakeside-Visual-Rework-V1.md)。下文保留当时实现过程，不作为当前版本的视觉验收结论。

## 手套与占位手臂

按本次要求，手臂使用纯色哑光圆柱占位；黑色皮革拳套、米白侧面拼接、金色细边、腕带与缝线保留。圆柱不承担碰撞判定，击球仍按拳套前部的扫掠触点判断。

接入 OpenXR / VIVE 控制器后，左右手套跟随对应控制器的握持位置与旋转；追踪失效时隐藏对应手套并暂停正在进行的训练。场景不额外生成可见的控制器外壳。

`LakesideGame` Inspector 的 `Tracked Glove Position Offset` 和 `Tracked Glove Rotation Offset` 可调整握持姿态与手套的贴合度，左右手对称应用。默认保留现有握持原点；VIVE 实机腕部朝向、触达与振动仍需接入设备后验收。

## 面板方向

沿用参考图的透明玻璃、香槟金细描边、嵌入顶边的六角标题、斜切数据牌和底部规则条。保留现有世界空间面板与球体判定位置；参考图中的说明箭头和“短震反馈”是概念讲解标注，不作为常驻 HUD。

面板与手套完成后，本轮继续完善了以下交互：

- VR 菜单中显示一条主手指向线和落点环，指向按钮后变为金色；另一只手离开按钮不会清除主手高亮。新扳机按下可切换主手。
- 按钮有约 150ms 的按压与颜色反馈，并保留选择提示音；VR 选中与确认使用短震反馈。
- 扳机点击、近距离触碰及双手同时操作共用单帧防重复入口，避免一次操作使设置跳过状态。
- 桌面出拳区域增加瞄准环；游戏中隐藏菜单按钮，通过 P / Esc 或手柄菜单键暂停。
- 左右手击球振动各自冷却；误触双脉冲只处理发生误触的手，不停止另一只手的反馈。
- 面板文字和牌面单独处理前景遮挡，近处樱花不再遮住得分与时间；球体和出拳特效仍保留正常场景深度。

当前环境仍是项目已有 Unity 实景，尚不能视为照片级复刻。初练保持单球节奏，未为了截图把后续关卡的密集连线球强行加入本关。

## 验证和运行

`Previews/Lakeside-play-verification.json` 记录 Unity 2022.3 编辑器内的帧推进、333 项规则断言、15 项扫掠几何检查，以及菜单射线、双手焦点、重复事件抑制、隐藏按钮和着色器检查。截图和动画是实际 Unity 渲染的自动化桌面演示。它们不代表 VIVE 双眼舒适度、真实手柄振动强度或设备帧率验收。

打开 `Assets/Scenes/LakesideInitial.unity` 运行。Windows 画面增强程序仍构建到 `Builds/LakesidePolished/LakesideInitial.exe`；构建文件按仓库约定留在本机。

实现参考了 Unity 2022.3 的 [TextMesh](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/TextMesh.html)、[Font.material](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Font-material.html) 和 [LineRenderer](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/LineRenderer.html) 文档。本次沿用既有世界空间网格 UI、Built-in 渲染和 OpenXR 输入，未更换 Unity 版本或 UI 框架。
