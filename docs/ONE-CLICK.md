# 一键安装 0.4.31.45

退出游戏，将 `LongYinTrainer-Setup-0.4.31.45.exe` 放在 `LongYinLiZhiZhuan.exe` 同级运行。安装器内置插件和校验过的 BepInEx 785。安装加载器无需联网，游戏第一次生成接口仍可能下载依赖。

本版在 Windows x64 的 Steam 构建 26635983 上验证。包含主角与 NPC 天赋管理、传授／指点次数开关，以及上一版的战斗优化。更新前请备份存档和旧插件。

安装器校验加载器完整文件清单，缺失或损坏时重新安装已验证版本，保留存档、修改器配置和其他插件。文件安装成功不等于游戏启动成功：进入存档按 H；若无反应，反馈 `BepInEx/LogOutput.log`。没有游戏日志时，提供游戏目录 `LongYinTrainer-install.log` 或安装窗口给出的临时日志路径。

构建：先运行 Package.ps1，再运行 Build-Installer.ps1 -LoaderZip <官方785 ZIP路径>。加载器 ZIP 必须匹配源码中固定的 SHA256。
