# 龙胤立志传 修改器安装教程（BepInEx）

## 0.4.31.44 战斗优化试用版

已安装修改器的玩家请退出游戏，把旧的 `BepInEx/plugins/LongYinTrainer.dll` 备份到插件目录之外，再用试用版 ZIP 中的同名文件替换。保留原有配置、自创功法和图标。下文的旧版 EXE 不含这次修复。要回退，退出游戏后换回备份的 DLL 即可。

启动后直接用原存档测试，无需打开面板。兼容开关和计时日志见[使用说明](USAGE.md)的“战斗停顿排查”。

## 推荐：一键安装 EXE

下载 `LongYinTrainer-Setup-0.4.31.28.exe`，退出游戏，将它放到 `LongYinLiZhiZhuan.exe` 同级后双击。安装器内置 Mod 与经过校验的 BepInEx 785，安装阶段无需联网下载加载器；已有加载器通过完整文件校验时保留，缺失或损坏时补装。游戏首次生成接口仍可能需要联网。不创建备份目录，按需直接覆盖安装。完成后启动游戏，进入存档按 H。详细说明见仓库 `docs/ONE-CLICK.md`。以下手动安装步骤适用于 ZIP 包。

安装后进入存档，按 **H** 打开 / 收起“江湖札记”。H 只控制面板显示，各项功能需单独开启，详见 [使用说明](USAGE.md)。发布包同时附带本安装教程和 USAGE.md。

## 发布包是否完整？

`LongYinTrainer-0.4.31.28.zip` 是完整的 **Mod 插件包**，包含 `BepInEx/plugins/LongYinTrainer.dll` 和本教程；它不是包含加载器的整合包。首次安装需要额外下载下面的 BepInEx。已经正确安装 BepInEx 的玩家只需更新 Mod DLL。无需旧图片、开发工具、游戏解包数据，也不需要安装 .NET SDK。

## 第一步：安装 BepInEx（首次安装必做）

1. 先退出游戏。在 Steam 库右键游戏 → 管理 → 浏览本地文件。确认这里有 `LongYinLiZhiZhuan.exe`。
2. 打开 [BepInEx 官方构建下载页](https://builds.bepinex.dev/projects/bepinex_be)。本 Mod 本机验证使用 **build #785**，下载文件名：
   `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.785+6abdba4.zip`。
   页面找不到时按 Ctrl+F 搜索 `#785`。选择 **Unity.IL2CPP / win / x64**；不要下载 Mono、x86 或 BepInEx 5。更新构建可能可用，但此 Mod 未逐一验证。
3. 将下载 ZIP 的**全部内容**解压到游戏根目录，与游戏 EXE 同级。不要多套一层压缩包名字的文件夹。包含 `BepInEx`、`dotnet`、`winhttp.dll`、`doorstop_config.ini` 等加载器文件；不要只复制 BepInEx 文件夹。
4. 启动游戏一次，等待主菜单出现后正常退出。IL2CPP 首次启动需要生成接口文件，可能比平时慢，并可能需要网络下载依赖；不要一看到黑屏就强制结束。
5. 检查 `BepInEx/config`、`BepInEx/interop` 和日志是否生成；本机日志是 `BepInEx/LogOutput.log`，部分构建或文档使用 `LogOutput.txt`。确认加载器正常后继续安装 Mod。

官方步骤参考：[BepInEx 的 Unity IL2CPP 安装说明](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html)。

## 第二步：安装 Mod

解压发布 ZIP，将里面的 BepInEx 文件夹合并到游戏根目录。完成后目录应类似：

```text
游戏根目录/
  LongYinLiZhiZhuan.exe
  winhttp.dll
  doorstop_config.ini
  dotnet/
  BepInEx/
    core/
    interop/
    config/
    plugins/
      LongYinTrainer.dll
```

重新启动游戏，按 **H**。日志应出现 `Loading [LongYin Trainer 0.4.31]` 和 `LongYin Trainer loaded`（加载器可能省略第四段版本号）。游戏退出后再更换 DLL。已有旧版时将旧 DLL 备份到 plugins 目录之外，防止重复加载。

## 常见问题

- **没有 BepInEx 日志**：检查是否解压到 EXE 同级，是否漏了根目录加载文件，是否误用 Mono/x86 包。若系统报告权限不足，请停止并处理权限问题。
- **首次启动慢**：查看日志是否仍在生成 interop 或下载依赖；记录具体报错，不要反复覆盖不同版本加载器。
- **有 BepInEx 日志，但 H 无效**：检查插件路径是否多套一层目录、日志里是否识别 LongYin Trainer，窗口是否获得焦点，以及是否改过快捷键配置。
- **更新后异常**：先确认游戏能只带 BepInEx 启动，再安装 Mod；提交问题时附游戏版本、BepInEx 构建号和相关日志片段。
- **游戏更新后编译或加载失败**：先让 BepInEx 为当前游戏生成匹配的 interop；重大游戏接口变化可能需要更新 Mod。

## 功能与卸载

旧的 LongYinTrainerAssets 图片目录不再必需。请只保留一个 LongYinTrainer.dll，备份 DLL 放到 plugins 之外。

“势力/开局”针对所选角色的所属势力，未选角色时默认主角。先应用数值，再点“锁定当前资源”；锁定固定金钱及全部资源，收入也不会改变固定值，再次点击解锁。关闭面板仍生效；重启或换存档后需要重新锁定。

“更多功能 → 主角全地图视野”使用原生发现机制；发现状态可能写入存档。关闭恢复原始视野范围，不撤销已发现事件，不扩大交互距离。

卸载或回退：退出游戏后移走 Mod DLL，或恢复备份 DLL。Mod 已经写入存档的数值不会自动恢复，需要原存档备份。



## 手动安装的启动兼容设置
在 BepInEx/config/BepInEx.cfg 的 [Logging] 节设置 UnityLogListening = false，否则本游戏可能在加载器初始化时崩溃。[Logging.Console] 节可设置 Enabled = false 关闭控制台。0.4.31.28 安装器会自动完成这两项设置，磁盘日志保留。
安装器只支持放在游戏根目录运行，没有目录选择窗口。


## 安装后仍没反应

不要继续安装 0.4.30.4，它早于 1.1.3f0 接口适配。退出游戏后使用当前安装包，进入存档按 H。安装完成只代表文件已校验，不代表游戏启动已验证。反馈时提供游戏版本与 `BepInEx/LogOutput.log`；若没有该日志，提供游戏目录的 `LongYinTrainer-install.log`，或安装窗口显示的临时日志路径。无需安装开发用 .NET SDK。

## 旧存档与自创功法数据

更新时不要删除 `BepInEx/config`。旧 MOD 自创功法的定义保存在 `LongYinTrainer.custom-kungfu.json`，自定义图标在 `LongYinTrainer.CustomKungfuIcons` 文件夹，游戏存档只引用对应编号。缺少定义时可能出现 `GetSkillDataBase` 的 `KeyNotFoundException`、属性上限异常或内容缺失。应退出游戏、恢复备份中的定义及图标后重新读档，不要在异常状态下覆盖存档。

安装器默认关闭黑色控制台窗口，窗口没出现不代表 MOD 没有加载。进入存档按 H，检查 `BepInEx/LogOutput.log`。
