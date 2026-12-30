# 实时网速 · NotchPeninsula (NPS) 插件

仓库目录：[sunshinekj88/NotchPeninsulaPlugin/NetworkSpeedMonitor](https://github.com/sunshinekj88/NotchPeninsulaPlugin/tree/main/NetworkSpeedMonitor) · [仓库首页](../README.md)

在灵动岛上实时显示整机总下行 / 总上行网速；左键点击展开后，按网卡逐项查看名称、型号、收 / 发速率和近 30 秒趋势。

![收起态与展开面板效果预览](artifacts/overview-dark.png)

> 上图为使用同一套 `Draw` 代码离屏渲染的效果预览（示例数据），不是宿主截屏。浅色主题效果见 [overview-light.png](artifacts/overview-light.png)。

真实 NotchPeninsula v2.3.6 中的展开效果（2026-12-30 实机截图）：

![真实宿主展开效果](artifacts/host-expanded.png)

插件设置中心（NpsSettingsHub）中的实时网速设置页（2026-12-30 实机截图）：

![设置中心中的实时网速设置页](artifacts/settings-hub.png)

展开面板中的内置配置子页（2026-12-30 实机截图）：

![展开面板中的配置子页](artifacts/host-config-page.png)

| 项目 | 值 |
|---|---|
| 插件 Id | `com.nps.networkspeed` |
| 组件 Id | `com.nps.networkspeed.widget` |
| 显示名 | 实时网速 |
| 版本 | 1.3.0 |
| 作者 | sunshinekj88 |
| 宿主 | NotchPeninsula v2.3.6（插件 API 2.3.6） |
| 目标框架 | `net10.0-windows10.0.19041.0` |
| 发布文件 | `NetworkSpeedMonitor.dll`、`plugin.json` |

## 功能

- **收起态**：灵动岛上显示 `▼ 下行速率  ▲ 上行速率`，末尾不显示 `⌄` 等箭头；总宽度固定（默认 160px），下行和上行各占一个固定文本列，数字或单位过长时直接裁剪隐藏；速度刷新不会改变灵动岛宽度。
- **设置中心自绘滑块页**：通过 `host.RegisterSettingsPage(new NetworkSpeedSettingsPage())` 注入 `ISettingsPage + ICustomSettingsPage`；在「插件设置中心」（NpsSettingsHub）左侧选择「实时网速设置」，拖动滑块即可调整收起态总宽度。设置中心不读取、不写入本插件的任何宿主设置或注册表项。
- **展开面板内的配置页**：展开网速面板后，表头右侧新增一个滑块配置按钮（位于总速率与 `×` 之间）；点击后进入内置「实时网速设置」子页，可拖动 / 点击同款滑块调整宽度，点左上角返回按钮回到网卡列表。
- **每秒自动刷新**：通过 `IPluginHost.ScheduleRefresh(1s)` 每秒采样一次；初始化时先记一次计数器基线，因此第一次定时回调就能得到真实速率，不会白等一秒。
- **点击展开**：左键点击收起态胶囊，通过 `IPluginHost.ToggleDetailPage` 展开列表；右键由宿主按默认规则展开同一个详情页。
- **适配器列表**：每项显示友好名称、硬件描述、`收` / `发` 实时速率，以及最近 30 次采样的双色迷你趋势图（绿 = 下行，蓝 = 上行）。
- **实时更新的展开面板**：展开后列表与胶囊使用同一份每秒快照，不冻结、不需要重新展开。
- **滚动与关闭**：最多同时显示 5 个网卡卡片，更多时右侧出现滚动条，滚轮每次滚动一项；右上角 `×`、右键、或鼠标离开面板 10 秒后自动收起。
- **主题兼容**：文字通过宿主 `PluginTone` 逐元素适配明暗，图形颜色随主题深浅切换；所有颜色与透明度都乘以 `frame.Alpha`，支持实体、亚克力、液态玻璃和淡入 / 展开动画。
- **稳定排序**：物理网卡在前、虚拟网卡在后，组内按名称排序，不随实时流量抖动换位。在无附加虚拟网卡的验证环境中，顺序为 `WLAN 2`、`以太网 2`、`vEthernet (Default Switch)`，与参考图一致；实际列表随系统当前启用 / 连接的适配器动态变化。

## 固定宽度与配置

- 收起态总宽度（slot width）包含两侧箭头、间距和两个速率文本列。默认 **160px**，可在配置中改为 **96–400px** 的整数。
- 布局：左右箭头各 7px，箭头与文字间距 3px，两列间距 8px；文字区均分为两个等宽列（默认 160px 时每列 **65px**）。`数字 + 单位` 超出列宽时直接裁剪，不换行、不加省略号、不挤压另一列，也不会改变灵动岛宽度。
- 宽度只在配置值变化时通过 `InvalidateWidgetLayout()` 重新测量；每秒网速刷新只更新内存快照并重绘，**不再**因数字 / 单位变长变短而请求重排。
- 配置文件：`%LOCALAPPDATA%\NotchPeninsula\NetworkSpeedMonitor\config.json`（首次加载插件时自动创建）：

  ```json
  {
    "widgetWidth": 160
  }
  ```

- **唯一持久化：`config.json`，不读写注册表**：旧版曾通过宿主 `GetSetting/SetSetting` 把宽度镜像到 `HKCU\SOFTWARE\NotchPeninsula\Plugin.com.nps.networkspeed.widgetWidth`。v1.3.0 已改为自绘设置页，不再调用宿主设置 API（`GetSetting` / `SetSetting` / `SettingsChanged`），并已删除旧版留下的该宽度注册表值；现在插件只读写 `%LOCALAPPDATA%\NotchPeninsula\NetworkSpeedMonitor\config.json`。
- **插件设置中心（NpsSettingsHub）**：左侧显示「实时网速设置」（`自绘` 徽标），页面内是同款 `收起态总宽度` 滑块：最小值 96px、最大值 400px、步进 1px、默认 160px。拖动滑块会实时更新界面数值、把新宽度写入 `config.json` 并通知宿主重新测量灵动岛宽度；不经过任何宿主设置 / 注册表。
- **展开面板内的配置页**：表头滑块图标 → 打开 `实时网速设置` 子页（面板高度动画至 216px），包含相同的宽度滑块和 `96 px` / `400 px` 范围提示；左上角返回按钮回到网卡列表。配置子页与设置中心共用同一个 `WidthSliderView` 绘制和映射逻辑，两者都直接读写同一个 `config.json`。
- **外部编辑热重载**：运行中直接修改 `config.json` 后最多约 1 秒生效并自动重绘灵动岛；解析容忍 JSON 注释和尾随逗号；数值越界会夹取到 96–400；非法 JSON / 非法值会保留上一次有效宽度；删除文件后下次刷新自动恢复默认 160。示例见 [config.example.json](config.example.json)。
- NotchPeninsula v2.3.6 自带设置页没有可用入口；设置页由「插件设置中心」插件读取宿主 `SettingsPages` 后调用本插件的 `ICustomSettingsPage` 自绘区域渲染，本插件无需引用设置中心 DLL。

## 安装

1. 退出并重新启动 NotchPeninsula（插件目录只在启动 / 插件中心操作时扫描，运行中直接拷贝不会自动发现）。
2. 把整个 [dist/NetworkSpeedMonitor](dist/NetworkSpeedMonitor) 文件夹复制到 NotchPeninsula 可执行文件同级的 `plugins\` 目录：

   ```text
   <NotchPeninsula.exe 所在目录>\
   └─ plugins\
      └─ NetworkSpeedMonitor\
         ├─ NetworkSpeedMonitor.dll
         └─ plugin.json
   ```

3. 也可以在 NotchPeninsula 的「我的插件」中导入 [NetworkSpeedMonitor-1.3.0.zip](dist/NetworkSpeedMonitor-1.3.0.zip)（或把 `.dll` / `.zip` 拖入插件窗口）。
4. 确认「设置 → 显示设置 → 显示内容」里勾选了 **实时网速**。若刚手动拷入插件，重启一次宿主即可看到胶囊。

> 发布包里只有插件自己的 DLL 与清单，不包含 `NotchPeninsula.dll` 和 `SkiaSharp.dll`——这两份程序集由宿主在运行时提供。

## 交互说明

| 操作 | 行为 |
|---|---|
| 左键点击收起态胶囊 | 展开 / 收起详情页 |
| 右键点击收起态胶囊（或展开后的面板） | 宿主默认：展开 / 收起详情页 |
| 在展开面板上移动鼠标 | 高亮所在网卡（左侧蓝色指示条） |
| 在展开面板上滚动滚轮 | 超过 5 个网卡时上下滚动，每次一项 |
| 点击展开面板表头的滑块配置按钮 | 打开内置配置子页（收起态总宽度滑块） |
| 在配置子页拖动 / 点击滑块 | 立即调整收起态宽度并保存到 `config.json` |
| 点击配置子页左上角返回按钮 | 返回网卡列表 |
| 点击面板右上角 `×` | 立即收起 |
| 鼠标离开面板 | 10 秒后自动收起；期间移回面板会取消 |

## 网速数据口径

- **数据源**：Win32 `iphlpapi!GetIfTable2` 的 `MIB_IF_ROW2` 表，读取 64 位 `InOctets` / `OutOctets` 累计字节数。明细字段偏移按 Windows SDK `netioapi.h` 的结构布局固定处理，不依赖 32 位性能计数器，因此不会在 4 GB 处回绕。
- **速率计算**：`(本次累计字节 − 上次累计字节) ÷ 实际经过秒数`；实际时间用 `Stopwatch` 高精度计时得到，定时器偶尔延后时不会把速率算高，反而得到该时间段的真实平均速率。
- **首次采样 / 计数回绕**：首次采样只建立基线并显示 0；累计数变小视为网卡重置或回绕，本采样记 0，不产生虚假大峰值。
- **异常兜底**：`GetIfTable2` 偶发失败时保留上一份快照与基线，下次成功时按跨过的总时间重新计算平均速率；`Draw` / 布局路径不做 IO。
- **总速率**：表头与收起态的总下行 / 总上行 = 当前列表中所有适配器速率之和。**注意**：虚拟网卡（如 Hyper-V `vEthernet`、虚拟交换机）也计入合计；如果桥接 / 虚拟机流量同时出现在物理网卡和虚拟网卡上，合计会包含两份。列表各行的数值始终精确对应各自网卡。
- **刷新频率**：每秒一次。趋势图保存最近 30 次采样（正常运行时约为近 30 秒）；新出现的网卡从空历史开始累计。
- **单位**：`B/s`、`KB/s`、`MB/s`、`GB/s`、`TB/s`，按 1024 进制；显示最多 1 位小数，例如 `1.3 KB/s`、`23.4 MB/s`、`512 MB/s`。

### “当前可用”的筛选规则

只列出**已启用且处于 Up 状态**（`AdminStatus = Up`、`OperStatus = Up`）的适配器；断开 / 停用的不显示。`GetIfTable2` 会为同一块物理网卡附带多条过滤层记录，因此额外排除：

- 回环接口（`IF_TYPE_LOOPBACK`）与隧道接口（`TunnelType != 0`）；
- `WAN Miniport (...)`；
- 带 `FilterInterface` 标志的行，以及描述中含 `WFP Native MAC Layer`、`WFP 802.3 MAC Layer`、`QoS Packet Scheduler`、`Native WiFi Filter`、`Virtual WiFi Filter`、`LightWeight Filter` 的重复过滤层；
- `Hyper-V Virtual Switch Extension Adapter`（`vSwitch (Default Switch)` 本身是虚拟交换机扩展，不是面向用户的上网适配器）；
- `Kernel Debug`、`Microsoft ISATAP`、`Teredo Tunneling`、`IP-HTTPS Platform`、`6to4 Adapter`、`Loopback Adapter` 等伪接口。

保留下来的包括真实硬件网卡（Wi-Fi、有线、USB、Xbox 无线适配器等）以及用户可见的虚拟网卡（`vEthernet (...)`、Hyper-V 虚拟以太网、蓝牙 PAN、TAP / VPN 等，只要它们处于 Up）。在一次验证中，本机真实枚举到 106 行原始记录，筛选后为 3 个适配器（当系统打开 VPN / TAP、虚拟网卡等时，列表会按实时 Up 状态相应增减）：

```text
WLAN 2                      Intel(R) Wi-Fi 6E AX210 160MHz
以太网 2                    Xbox Wireless Adapter for Windows
vEthernet (Default Switch)  Hyper-V Virtual Ethernet Adapter
```

## 本目录结构（`NetworkSpeedMonitor/`）

```text
NetworkSpeedMonitor.csproj        插件工程（库）
plugin.json                       宿主入口清单
src/
  NetworkSpeedPlugin.cs           入口类：初始化、1 秒刷新调度、布局失效通知
  NetworkSpeedWidget.cs           收起态组件：固定宽度、双列裁剪（IAutoWidthWidget）
  WidgetConfig.cs                 宽度配置读取、校验、默认文件生成与热重载
  NetworkSpeedSettingsPage.cs     注入插件设置中心的自绘滑块设置页（ISettingsPage + ICustomSettingsPage）
  WidthSliderView.cs              设置中心与面板配置子页共用的滑块绘制 / 坐标映射
  NetworkSpeedDetailPage.cs       展开面板（IDetailPage）：网卡列表 + 内置配置子页
  PanelLayout.cs                  面板尺寸 / 行 / 滚动几何（绘制与命中共用）
  ThemePalette.cs                 深浅主题配色
  GraphicsHelpers.cs              箭头、文本省略
  NetworkSpeedSampler.cs          字节计数器 → 速率的采样器
  NetworkAdapterFilter.cs         可用网卡筛选与稳定排序
  WindowsNetworkInterfaceSource.cs  GetIfTable2 P/Invoke 与固定偏移解析
  NetworkModels.cs                原始行 / 适配器快照 / 汇总快照
  SpeedFormatter.cs               速率格式化
config.example.json               宽度配置示例（{"widgetWidth": 160}）
tests/NetworkSpeed.Tests/         可执行测试（无测试框架依赖）+ 预览渲染
eng/
  NotchPeninsula.Ref/             从 NotchPeninsula v2.3.6 提取的编译期 API 引用源码（Apache-2.0）
  host/NotchPeninsula.dll         用上述源码构建的编译期引用；不会进入发布包
artifacts/                        预览图
dist/                             安装目录与 zip 发布包
NuGet.config / THIRD_PARTY_NOTICES.md
```

## 构建

环境要求：**.NET 10 SDK**、Windows 10 19041+ / Windows 11，以及访问 `nuget.org` 的网络（还原 `SkiaSharp 2.88.8` 与 Windows 目标框架引用包）。

在仓库根目录执行：

```powershell
cd .\NetworkSpeedMonitor
dotnet build .\NetworkSpeedMonitor.csproj -c Release
```

构建产物会自动复制到本目录下的 `dist\NetworkSpeedMonitor\`（只有 `NetworkSpeedMonitor.dll` 与 `plugin.json`）。测试与预览（当前目录仍为 `NetworkSpeedMonitor`）：

```powershell
dotnet run --project .\tests\NetworkSpeed.Tests\NetworkSpeed.Tests.csproj -c Release -- --real --render
```

- `--real`（可选）：执行真实 Windows 网卡的读取与 1 秒实时采样探针并打印速率；离线或没有可用网卡时可去掉。
- `--render`（可选）：用 SkiaSharp 离屏渲染 `artifacts\*.png` 基础预览图。

说明：

- `NetworkSpeedMonitor.csproj` 通过 `eng\host\NotchPeninsula.dll` 编译，并将其设为 `Private=false`；`SkiaSharp` 包也设置 `ExcludeAssets=runtime`。两者都不会被复制进插件发布目录，运行时由 NotchPeninsula 提供真实程序集。
- `eng\NotchPeninsula.Ref\` 保存编译期宿主引用源码（来自 NotchPeninsula v2.3.6，Apache-2.0），详情见该目录 README 与 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
- 如果目标宿主升级，按 `eng\NotchPeninsula.Ref\README.md` 用对应版本源码重建 `eng\host\NotchPeninsula.dll`，再重新编译和测试插件。

## 测试结果

最近一次本机运行：**14 项测试全部通过**。

```text
[PASS] SpeedFormatter units and boundaries
[PASS] NetworkAdapterFilter visibility
[PASS] NetworkAdapterFilter stable ordering
[PASS] Monitor rates, history and totals
[PASS] Monitor elapsed time and counter reset
[PASS] Monitor adapter add/remove and reader failure
[PASS] Panel layout, hit testing and wheel
[PASS] Width slider mapping and shared geometry
[PASS] Widget config defaults, parsing and hot reload
[PASS] Widget fixed width and clipping invariants
[PASS] Widget layout and drawing smoke
[PASS] Plugin entry, timer, settings slider, config page, expand and close
[PASS] Real Windows interface table and live 1s sample
[PASS] Render PNG previews
Tests: 14 passed, 0 failed
```

真实采样探针跟随系统当前网络状态：本机不同时间分别观测到 106 行原始记录 / 3 个适配器与 92 行原始记录 / 4 个适配器，实时速率例如 `down 383 B/s, up 419 B/s`（随网络活动变化）。测试还覆盖：

- 速率格式化边界、单位进位与最多一位小数；
- 过滤规则、重复过滤层去重、物理网卡优先排序；
- 1 秒 / 非整秒采样、计数器回绕、网卡增删、读取失败时保留上一份快照；
- 面板高度 156 / 312 / 470 / 480、5 行可视区、滚轮上限、动画矩形中的反向坐标命中；
- 滑块映射：96..400 与轨道坐标的双向映射、越界夹取、默认 160px 的轨道位置与命中区；
- 宽度配置默认值 160、范围夹取、非法 JSON 保留旧值、删除后恢复默认、配置文件热重载，以及刷新不触发重测；
- 自绘设置页：`ISettingsPage` 注册、`Controls` 为空、实现 `ICustomSettingsPage`；模拟拖动设置中心自绘滑块把 160px 调到 210px，`config.json` 与灵动岛宽度同步更新，且宿主 `GetSetting/SetSetting/SettingsChanged` 全程零调用（不读写注册表）；
- 展开面板配置子页：点击表头 `config` 按钮进入（高度变为 216px）、点击滑块把 230px 调到 200px 并写入 `config.json`、点击返回按钮恢复网卡列表高度、`×` 关闭；`config.json` 外部编辑仍会触发热重载；
- 固定宽度不随速度内容变化、每列 65px（默认）、极端速率绘制不越过胶囊槽位（像素级检查）；
- 入口类发现、`ScheduleRefresh(1s)` 间隔、点击展开、`×` 关闭、实例缓存与 `Dispose` 停止刷新；
- 深 / 浅两套主题下组件与面板的离屏绘制。

## 真实宿主验证（NotchPeninsula v2.3.6）

插件当前安装到 `E:\Program Files\NotchPeninsula\plugins\NetworkSpeedMonitor`（宿主目录迁移前曾位于 `D:\下载\plugins\NetworkSpeedMonitor`）。v1.3.0 在 2026-12-30 17:56 重启宿主并完成以下真实验证：

- **作者元数据**：`INotchPlugin.Author`、`AssemblyCompany` 与工程 `Company` 均设为 `sunshinekj88`；在真实宿主「我的插件」页面重载后显示 `实时网速 / 运行中 · v1.3.0 · sunshinekj88`，截图见 [plugin-list.png](artifacts/plugin-list.png)。
- **加载与不再写注册表**：部署前删除旧版留下的 `HKCU\SOFTWARE\NotchPeninsula\Plugin.com.nps.networkspeed.widgetWidth`；宿主重启后日志记录 `已加载 com.nps.networkspeed v1.3.0 (实时网速)`、`加载耗时 156ms`，并显示 `[插件测宽] ... 提交 0 → 160`、`[插件行] ... 放行 w=160`。之后多次交互和外部配置修改，该注册表值始终为 **不存在**；宽度只写入 `config.json`。
- **设置中心自绘滑块页**：打开「插件设置中心」后，顶部显示 `已加载 4 个插件 · 4 个已注入设置`，左侧出现带 `自绘` 徽标的 `实时网速设置`。选中后页面显示 `v1.3.0 · 自绘界面 + 声明式`，内含标题 `收起态总宽度`、当前值 `160 px`、`96 px`–`400 px` 范围和可拖动滑块；截图见 [settings-hub.png](artifacts/settings-hub.png)。
- **设置中心滑块拖动**：从 160px 的旋钮位置拖到右侧约 `237 px`，界面实时更新为 `237 px`，`config.json` 同步变为 `{"widgetWidth": 237}`，注册表值仍不存在，宿主日志连续记录宽度重测（最终 `提交 ... → 237`）。拖回并直接编辑 `config.json` 恢复 `160` 后，日志记录 `提交 161 → 160` 且界面显示 `160 px`，全程未重启宿主。
- **展开面板内的配置按钮**：点击灵动岛胶囊展开面板（窗口高度 220 → 436），表头总速率与 `×` 之间出现滑块形状的配置按钮；截图 [host-expanded.png](artifacts/host-expanded.png) 中可见。点击该按钮后进入 `实时网速设置` 子页（窗口高度 436 → 261），显示与设置中心同款的宽度滑块、当前值和范围标签；截图 [host-config-page.png](artifacts/host-config-page.png)。
- **面板内滑块与返回**：在配置子页点击滑块轨道：宽度从 `160 → 190`（日志 `提交 160 → 190`），`config.json` 同步为 190；再次点击轨道变回 `159`（日志 `提交 190 → 159`），注册表仍不存在；随后通过 `config.json` 恢复 `160` 并记录 `提交 159 → 160`。点击左上角返回按钮回到网卡列表（窗口高度恢复 436），最后点击 `×` 收起（窗口高度恢复 220），日志记录 `已收起插件详情页`。
- **固定宽度、去箭头与热重载**：收起态保持 `160` 宽且末尾没有 `⌄`；每秒速率刷新期间不出现速度驱动的测宽记录；直接修改 `config.json` 后约 1 秒自动生效。截图见 [host-collapsed.png](artifacts/host-collapsed.png)。

相关证据保存在 [host-runtime.log](artifacts/host-runtime.log)（v1.3.0 宿主 `app.log` 摘录）、[settings-hub.png](artifacts/settings-hub.png)、[host-config-page.png](artifacts/host-config-page.png)、[host-expanded.png](artifacts/host-expanded.png)、[host-collapsed.png](artifacts/host-collapsed.png) 与 [plugin-list.png](artifacts/plugin-list.png)。真实宿主当前保持运行，插件列表已重载并显示作者 `sunshinekj88`，设置窗口与扩展面板均已关闭，收起态宽 160px，注册表宽度值不存在。

说明：本机网络环境会随 WLAN / TAP / 虚拟网卡启停变化（当前验证环境为 4 个可用适配器：`以太网 2`、`awdl0`、`nekodrop`、`vEthernet (Default Switch)`）；超过 5 个网卡的滚动布局与鼠标悬停高亮仍由单元测试和离屏预览覆盖，本机当前没有足够的可用网卡在宿主中现场滚动验证。

## 已知限制

- 仅支持 Windows（依赖 `iphlpapi.dll` 的 `GetIfTable2`）；仅针对 NotchPeninsula v2.3.6 的插件 API 编译。
- 每秒采样一次，因此短于 1 秒的突发流量会被平均；这是按“每秒自动刷新”的约定设计的。
- 统计的是网卡层字节数，不按进程 / 连接拆分；VPN 等隧道上层的加密流量在物理网卡上仍会被计入。
- 本插件不写注册表、不创建计划任务、不联网；全部数据来自本机网卡计数器的进程内只读采样。

## 许可

插件自身代码采用 MIT 许可（见 [LICENSE](LICENSE)）。`eng/` 下的 NotchPeninsula 编译期 API 引用归上游作者所有（Apache-2.0），SkiaSharp 归其作者所有；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
