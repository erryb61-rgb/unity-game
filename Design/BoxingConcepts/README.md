# 富士山 VR 拳击：游戏概念设计图

这些是未来游戏的设计效果图，并非当前 Unity 实机截图。设备按 HTC VIVE Pro 2 和配套手柄考虑。红蓝可击打，绿色始终禁止触碰；红蓝与左右手的对应关系尚未确定，图中采用中性配色拳套。

生成方式：内置 image_gen 工具。每张图独立生成，统一场景和界面风格。

## 查看设计图

- [01 湖畔主玩法](01-lakeside-boxing.png)：透明训练面板、红蓝目标、绿色禁止目标、击中形变及振动标记。
- [02 连续触碰关卡](02-continuous-touch.png)：方向自由的同色球链、路线完成进度及轻触脉冲。
- [03 塔前防守试炼](03-pagoda-defense.png)：双手防守区域、分阶段挑战、盾形视觉反馈。
- [04 关卡选择与通关奖励](04-levels-and-results.png)：六关选择、示例成绩、星级与外观奖励。

图中的手部造型是虚拟代理设计，正式接入时以手柄追踪与按键实现相应姿态，不代表控制器已经具备手指追踪。振动符号是设计说明，图片本身无法展示真实触觉。

## 1. 湖畔主玩法

目标文件：01-lakeside-boxing.png

生成提示词：

```text
Use case: ui-mockup / realistic 3D game environment concept. A premium photorealistic VR boxing training game set in a coherent explorable spring Mount Fuji landscape in Japan: snowy Fuji to the north, blue reflective lake, magenta shibazakura flower beds, pale pink cherry blossom trees, evergreen forest, a vermilion-and-white five-story pagoda on the east hill, stone paths, wooden railings. Natural textured materials and crisp soft spring daylight, restrained atmospheric haze, believable scale. This is a FUTURE GAME DESIGN visualization, not an actual screenshot from the user's current Unity project. Match one consistent art direction across the series. Single-eye first-person VR composition in wide 16:9, readable spatial UI, no fisheye, no VR binocular split, no headset or player face visible. Two anatomically plausible virtual boxing gloves, dark charcoal leather with ivory panels and subtle warm brass wrist trim; do NOT assign a red left hand or blue right hand because hand/color binding is not decided. Game rules: red and blue targets may be punched, green targets always carry a clear X / prohibition symbol and must not be touched. Do not show any hand striking a green target. Minimal elegant Chinese UI using clean readable sans-serif lettering, high contrast slim ivory text and amber accents on very translucent smoky glass. Keep the beautiful landscape visible through the world-space training panel. No development editor UI, no logos, no watermark. A small tasteful footer must read exactly “概念设计 · 非实机画面”.
Primary request: one polished hero gameplay concept at the central lakeside viewing platform. Fuji is the focal point centered behind the transparent panel; a pagoda is visible in the right background and cherry branches frame the upper corners, flower beds frame the lower edges. Player at a comfortable standing viewpoint. A broad thin transparent upright panel floats at arm's reach, with 6–7 modestly sized targets spaced clearly in front of it, NOT a wall blocking the scenery. Show one neutral glove making a precise forward punch into a RED ball on the left-center of the panel: ball visibly compresses, emits a short radial red/ivory impact ring and a small burst of particles. Other BLUE balls remain untouched and one GREEN ball with a white X sits far to the right, fully intact and separate from the punch. The second glove is held near chest level in the lower foreground. Small restrained illustrative haptic waveform beside the active glove's wrist, not motion blur or camera shake. Header text exactly “湖畔初练”, compact HUD examples “得分 1280”, “连击 12”, “剩余 00:42”. Small legend near panel bottom exactly “红蓝可击打   绿色勿碰”. Tiny clean callouts “短震反馈” near the striking wrist and “命中碎光” near the red impact. Realistic depth, appealing game feel, composition prioritized over excessive UI text.
```

## 2. 连续触碰关卡

目标文件：02-continuous-touch.png

生成提示词：

```text
Use case: ui-mockup / realistic 3D game environment concept. A premium photorealistic VR boxing training game set in a coherent explorable spring Mount Fuji landscape in Japan: snowy Fuji to the north, blue reflective lake, magenta shibazakura flower beds, pale pink cherry blossom trees, evergreen forest, a vermilion-and-white five-story pagoda on the east hill, stone paths, wooden railings. Natural textured materials and crisp soft spring daylight, restrained atmospheric haze, believable scale. This is a FUTURE GAME DESIGN visualization, not an actual screenshot from the user's current Unity project. Match one consistent art direction across the series. Single-eye first-person VR composition in wide 16:9, readable spatial UI, no fisheye, no VR binocular split, no headset or player face visible. Two anatomically plausible virtual boxing gloves, dark charcoal leather with ivory panels and subtle warm brass wrist trim; do NOT assign a red left hand or blue right hand because hand/color binding is not decided. Game rules: red and blue targets may be punched, green targets always carry a clear X / prohibition symbol and must not be touched. Do not show any hand striking a green target. Minimal elegant Chinese UI using clean readable sans-serif lettering, high contrast slim ivory text and amber accents on very translucent smoky glass. Keep the beautiful landscape visible through the world-space training panel. No development editor UI, no logos, no watermark. A small tasteful footer must read exactly “概念设计 · 非实机画面”.
Primary request: one beautiful close gameplay concept explaining continuous-touch targets. On the western lakeside walkway near a clear stream and timber footbridge, the landscape still opens to Fuji and the blue lake, with cherry blossoms and magenta flower beds, the east-side pagoda small in the distance. A very transparent panel at arm's reach shows a single horizontal gently curving chain of seven SMALL BLUE spheres connected by a delicate blue line. The first three have already dissolved into faint empty rings and the COMPLETED part of the line is softly lit; the remaining four are still solid blue, with the active neutral glove gently touching the next blue sphere. Indicate a soft short fingertip/glove contact halo and tiny wrist haptic glyph, no explosive punch or exaggerated swing. Do not put directional arrows on the chain; player is allowed to start at either end. A separate vertical chain of three RED targets is shown as an upcoming pattern on the far side of the panel, clearly separate from the blue chain, with no green ball in either chain. One isolated green X target may sit far outside the touch route, with generous separation. The other neutral glove rests at lower right. Header exactly “樱花连线”. Supporting line exactly “方向自由 · 轻触消除”. HUD examples “路线 3 / 6”, “连击 18”. Small callout beside active glove exactly “轻触脉冲”. Make the chain and hand contact immediately understandable; keep most of the natural background visible.
```

## 3. 塔前防守试炼

目标文件：03-pagoda-defense.png

生成提示词：

```text
Use case: ui-mockup / realistic 3D game environment concept. A premium photorealistic VR boxing training game set in a coherent explorable spring Mount Fuji landscape in Japan: snowy Fuji to the north, blue reflective lake, magenta shibazakura flower beds, pale pink cherry blossom trees, evergreen forest, a vermilion-and-white five-story pagoda on the east hill, stone paths, wooden railings. Natural textured materials and crisp soft spring daylight, restrained atmospheric haze, believable scale. This is a FUTURE GAME DESIGN visualization, not an actual screenshot from the user's current Unity project. Match one consistent art direction across the series. Single-eye first-person VR composition in wide 16:9, readable spatial UI, no fisheye, no VR binocular split, no headset or player face visible. Two anatomically plausible virtual boxing gloves, dark charcoal leather with ivory panels and subtle warm brass wrist trim; do NOT assign a red left hand or blue right hand because hand/color binding is not decided. Game rules: red and blue targets may be punched, green targets always carry a clear X / prohibition symbol and must not be touched. Do not show any hand striking a green target. Minimal elegant Chinese UI using clean readable sans-serif lettering, high contrast slim ivory text and amber accents on very translucent smoky glass. Keep the beautiful landscape visible through the world-space training panel. No development editor UI, no logos, no watermark. A small tasteful footer must read exactly “概念设计 · 非实机画面”.
Primary request: one premium first-person VR gameplay concept for a mid-level defensive pose challenge. Standing on a generous stone training terrace near the five-story pagoda, pagoda large at right, Fuji visible across the lake at left, pale pink cherry groves and stone lanterns around the courtyard. Warm late-afternoon spring sunlight, physically detailed stone and red timber, same world as the other concepts. Show both neutral boxing gloves raised near chest/shoulder height, one on each side of a transparent central shield outline. Two soft AMBER/IVORY glove-shaped stance pads indicate where the hands should be held. A thin incoming ivory/amber light wave meets the completed shield and splits into elegant small ripples. A subtle double wrist haptic glyph, small and illustrative. Defense elements are ivory/amber, NEVER GREEN. No green target is struck or blocked; green prohibition targets are not part of the current defense interaction. A slim translucent progress panel reads exactly “塔前试炼”, “阶段 2 / 3”, “保持防守姿势”. Three small phase icons suggest color targets, shield, target chain, with the shield phase highlighted amber. Maintain clear foreground depth without an opaque full-screen shield. Clean action readability and an inviting environment, no enemies, no weapons, no impact camera shake.
```

## 4. 关卡选择与通关奖励

目标文件：04-levels-and-results.png

生成提示词：

```text
Use case: ui-mockup. A polished wide 16:9 GAME UX CONCEPT SHEET with TWO equally sized clearly separated panels, illustrating TWO DIFFERENT screen states of the same future VR boxing game, not simultaneous gameplay. Shared art direction: photorealistic spring Mount Fuji, snowy summit across a reflective lake, cherry trees and magenta flower fields, vermilion-and-white five-story pagoda, stone lanterns and timber railings. Restrained smoky translucent glass UI, elegant readable simplified Chinese sans-serif text, ivory and amber accents, no neon clutter, no brand logos or developer editor UI.
LEFT PANEL is labeled exactly “关卡选择”. First-person viewpoint on a lakeside stone terrace in bright spring daylight. A spatial translucent level board with six tidy cards in two columns and three rows, each with a small evocative environment thumbnail and one readable title: “湖畔初练”, “樱花连线”, “林间判断”, “溪流追踪”, “塔前节拍”, “富士山试炼”. The first two cards have subtle gold completion seals; the third is selected with an amber border; later cards have small lock icons. A nearby stone lantern glows softly to associate the chosen level with the world. A neutral charcoal/ivory virtual glove gently touches the selected card; small illustrative wrist pulse glyph. Button exactly “开始训练”. Background remains visible through the board.
RIGHT PANEL is labeled exactly “通关结算”. Same environment at gentle golden spring sunset, a pagoda and several newly illuminated stone lanterns in the background, a few drifting cherry petals. A well-proportioned translucent results board reads exactly “关卡完成” with TWO GOLD STARS and ONE outlined star, and small sublabel “示例成绩”. Three clean metric rows exactly “命中率 94%”, “绿球误触 1 次”, “路线完成 6 / 6”. A modest new glove cosmetic badge marked “新外观解锁”. Two buttons exactly “再试一次” and “下一关”. Two neutral gloves are raised slightly in a relaxed celebratory pose, with subtle illustrative wrist pulse glyphs. This should feel rewarding and personal, not like an advertisement.
Each panel must have adequate breathing room and readable text. Small common footer exactly “概念设计 · 非实机画面”. This is a future design sheet, not evidence of an implemented or tested game. No watermark.
```

