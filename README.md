# NotchPeninsulaPlugin

[NotchPeninsula](https://github.com/GEORGEWWWU/NotchPeninsula)（NPS）插件合集。每个插件使用仓库根目录下的独立子目录，便于分别开发、构建、发布和安装；以后新增的插件也按同样方式并列放在这里。

## 插件目录

| 插件目录 | 功能 | 文档 | 发布包 |
|---|---|---|---|
| [NetworkSpeedMonitor](NetworkSpeedMonitor/) | 实时网速：灵动岛显示总上下行速率，点击展开后查看各网络适配器的名称、收发速率与 30 秒趋势 | [README](NetworkSpeedMonitor/README.md) | [zip](NetworkSpeedMonitor/dist/NetworkSpeedMonitor-1.3.0.zip) |

![NetworkSpeedMonitor 效果预览](NetworkSpeedMonitor/artifacts/overview-dark.png)

## 目录约定

- 每个插件一个独立子目录（如 `NetworkSpeedMonitor/`），目录名与插件工程名/插件中心显示名称保持对应。
- 每个插件的源码、测试、编译期引用、预览图、文档和发布包都放在该插件目录内，插件 README 相对描述自己的结构。
- 仓库根目录只放跨插件共享的文件：`.gitignore`、`.gitattributes`、`NuGet.config` 和本索引 README；后续如有公共脚本或文档，也可统一放在根目录。

## 当前插件：NetworkSpeedMonitor

- 收起态显示总下行 / 总上行速率，**每秒自动刷新**；固定显示宽度、无末尾箭头，速度文字变化不会改变灵动岛宽度；左键点击展开网卡列表。
- 作者：`sunshinekj88`（插件列表、程序集与工程元数据统一）。
- 收起态总宽度默认 **160px**，在 `%LOCALAPPDATA%\NotchPeninsula\NetworkSpeedMonitor\config.json` 的 `widgetWidth` 中保存（范围 96–400），**仅使用该 JSON 文件持久化，不读写注册表**；超出列宽的数字或单位直接裁剪隐藏。
- 已向「插件设置中心」（NpsSettingsHub）注入**自绘滑块设置页**，在设置中心的「实时网速设置」中拖动滑块即可调宽，修改立即生效并写入 `config.json`。
- 展开网速面板后，头部新增配置按钮（滑块图标）；点击后进入内置配置子页，可在同一滑块界面中调整宽度并通过返回按钮回到网卡列表。
- 每项显示适配器友好名称、硬件描述、`收` / `发` 实时速率，以及最近 30 秒趋势图。
- 使用 `GetIfTable2` 的 64 位计数器和实际耗时差分计算速率；物理网卡优先、虚拟网卡在后，超过 5 项支持滚轮滚动。
- 兼容 NotchPeninsula v2.3.6，支持深 / 浅主题，透明度和文字颜色跟随宿主。
- 已在真实 NotchPeninsula v2.3.6 与插件设置中心中验证加载、自绘滑块调宽（设置中心 160 → 237 → 160，面板内 160 → 190 → 159 → 160）、配置同步、无注册表写入、展开面板配置子页、固定宽度、配置热重载、每秒刷新、点击展开和关闭；自动化测试 14/14 通过。

安装：把 `NetworkSpeedMonitor/dist/NetworkSpeedMonitor/` 整个文件夹复制到 NotchPeninsula.exe 同级的 `plugins\` 目录后重启宿主，或在「我的插件」中导入 [发布包](NetworkSpeedMonitor/dist/NetworkSpeedMonitor-1.3.0.zip)。详细说明见 [NetworkSpeedMonitor/README.md](NetworkSpeedMonitor/README.md)。
