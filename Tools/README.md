# 动画预览工具

`make_animation_preview.py` 将 Unity 导出的 300 张动画帧合成为无声 MP4、GIF 和联系表，仅用于生成预览，不影响 Unity 游戏运行。

运行前使用 Python 3 安装 `Pillow` 和 `imageio-ffmpeg`，并在 Unity 中运行 `FujiBoxing.EditorTools.LakeAnimationPreview.Begin` 生成 `Previews/AnimationFrames` 与采集报告。随后执行 `python Tools/make_animation_preview.py`。

`Tools/PreviewVideo` 是此前使用的本地依赖目录，不上传；如果本机存在，脚本优先从该目录导入。逐帧图片与工具依赖可以重新生成，也不上传。
