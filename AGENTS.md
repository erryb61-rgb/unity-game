# 项目协作约定

- 当前目录是 Unity 项目根目录，使用 Unity 2022.3.62f3c1。
- 保留 Assets 及其 .meta、Packages、ProjectSettings；策划、运行说明与评审资料保存在 docs。
- 不提交 Library、Temp、Logs、obj、Build、Builds、UserSettings、环境变量文件或密钥。
- 首次上传必须先向用户展示待提交文件清单和总大小，获得确认后才可 git add、commit、push；首次提交信息为 `init: Unity game project`。
- 首次上传完成后，每完成并验证一个功能即 commit 并 push 到 origin/main，提交信息准确描述功能，例如 `feat: 主菜单UI完成`。
- GitHub 目标仓库为 https://github.com/erryb61-rgb/unity-game.git。不得强制推送或覆盖未知远程改动。
- 如果登录窗口出现，停止操作并让用户本人登录；不索取密码或 token。
