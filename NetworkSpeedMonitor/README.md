# 实时网速 · NotchPeninsula (NPS) 插件

仓库目录：[sunshinekj88/NotchPeninsulaPlugin/NetworkSpeedMonitor](https://github.com/sunshinekj88/NotchPeninsulaPlugin/tree/main/NetworkSpeedMonitor) · [仓库首页](../README.md)

在灵动岛上实时显示整机总下行 / 总上行网速；左键点击展开后，按网卡逐项查看名称、型号、收 / 发速率和近 30 秒趋势。

![收起态与展开面板效果预览](artifacts/overview-dark.png)

> 上图为使用同一套 `Draw` 代码离屏渲染的效果预览（示例数据），不是宿主截屏。浅色主题效果见 [overview-light.png](artifacts/overview-light.png)。

真实 NotchPeninsula v2.3.6 中的展开效果（2026-12-30 实机截图）：

![真实宿主展开效果](artifacts/host-expanded.png)

| 项目 | 值 |
|---|---|
| 插件 Id | `com.nps.networkspeed` |
| 组件 Id | `com.nps.networkspeed.widget` |
| 显示名 | 实时网速 |
| 版本 | 1.0.0 |
| 宿主 | NotchPeninsula v2.3.6（插件 API 2.3.6） |
| 目标框架 | `net10.0-windows10.0.19041.0` |
| 发布文件 | `NetworkSpeedMonitor.dll`、`plugin.json` |

## 功能

- **收起态**：灵动岛上显示 `▼ 下行速率  ▲ 上行速率`，宽度随文字自动伸缩，末尾的 `⌄` 提示可点击展开。
- **每秒自动刷新**：通过 `IPluginHost.ScheduleRefresh(1s)` 每秒采样一次；初始化时先记一次计数器基线，因此第一次定时回调就能得到真实速率，不会白等一秒。
- **点击展开**：左键点击收起态胶囊，通过 `IPluginHost.ToggleDetailPage` 展开列表；右键由宿主按默认规则展开同一个详情页。
- **适配器列表**：每项显示友好名称、硬件描述、`收` / `发` 实时速率，以及最近 30 次采样的双色迷你趋势图（绿 = 下行，蓝 = 上行）。
- **实时更新的展开面板**：展开后列表与胶囊使用同一份每秒快照，不冻结、不需要重新展开。
- **滚动与关闭**：最多同时显示 5 个网卡卡片，更多时右侧出现滚动条，滚轮每次滚动一项；右上角 `×`、右键、或鼠标离开面板 10 秒后自动收起。
- **主题兼容**：文字通过宿主 `PluginTone` 逐元素适配明暗，图形颜色随主题深浅切换；所有颜色与透明度都乘以 `frame.Alpha`，支持实体、亚克力、液态玻璃和淡入 / 展开动画。
- **稳定排序**：物理网卡在前、虚拟网卡在后，组内按名称排序，不随实时流量抖动换位。当前机器上的顺序为 `WLAN 2`、`以太网 2`、`vEthernet (Default Switch)`，与参考图一致。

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

3. 也可以在 NotchPeninsula 的「我的插件」中导入 [NetworkSpeedMonitor-1.0.0.zip](dist/NetworkSpeedMonitor-1.0.0.zip)（或把 `.dll` / `.zip` 拖入插件窗口）。
4. 确认「设置 → 显示设置 → 显示内容」里勾选了 **实时网速**。若刚手动拷入插件，重启一次宿主即可看到胶囊。

> 发布包里只有插件自己的 DLL 与清单，不包含 `NotchPeninsula.dll` 和 `SkiaSharp.dll`——这两份程序集由宿主在运行时提供。

## 交互说明

| 操作 | 行为 |
|---|---|
| 左键点击收起态胶囊 | 展开 / 收起详情页 |
| 右键点击收起态胶囊（或展开后的面板） | 宿主默认：展开 / 收起详情页 |
| 在展开面板上移动鼠标 | 高亮所在网卡（左侧蓝色指示条） |
| 在展开面板上滚动滚轮 | 超过 5 个网卡时上下滚动，每次一项 |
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

保留下来的包括真实硬件网卡（Wi-Fi、有线、USB、Xbox 无线适配器等）以及用户可见的虚拟网卡（`vEthernet (...)`、Hyper-V 虚拟以太网、蓝牙 PAN、TAP / VPN 等，只要它们处于 Up）。在本机真实枚举到 106 行原始记录，筛选后为 3 个适配器：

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
  NetworkSpeedWidget.cs           收起态组件（IAutoWidthWidget）
  NetworkSpeedDetailPage.cs       展开面板（IDetailPage）
  PanelLayout.cs                  面板尺寸 / 行 / 滚动几何（绘制与命中共用）
  ThemePalette.cs                 深浅主题配色
  GraphicsHelpers.cs              箭头、文本省略
  NetworkSpeedSampler.cs          字节计数器 → 速率的采样器
  NetworkAdapterFilter.cs         可用网卡筛选与稳定排序
  WindowsNetworkInterfaceSource.cs  GetIfTable2 P/Invoke 与固定偏移解析
  NetworkModels.cs                原始行 / 适配器快照 / 汇总快照
  SpeedFormatter.cs               速率格式化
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

最近一次本机运行：**11 项测试全部通过**。

```text
[PASS] SpeedFormatter units and boundaries
[PASS] NetworkAdapterFilter visibility
[PASS] NetworkAdapterFilter stable ordering
[PASS] Monitor rates, history and totals
[PASS] Monitor elapsed time and counter reset
[PASS] Monitor adapter add/remove and reader failure
[PASS] Panel layout, hit testing and wheel
[PASS] Widget layout and drawing smoke
[PASS] Plugin entry point, 1s timer tick, click-to-expand and close
[PASS] Real Windows interface table and live 1s sample
[PASS] Render PNG previews
Tests: 11 passed, 0 failed
```

其中真实采样探针在本机读到 106 行原始网卡记录、筛选出 3 个适配器，并得到例如 `down 1.3 KB/s, up 2.8 KB/s` 的实时值（随网络活动变化）。测试还覆盖：

- 速率格式化边界、单位进位与最多一位小数；
- 过滤规则、重复过滤层去重、物理网卡优先排序；
- 1 秒 / 非整秒采样、计数器回绕、网卡增删、读取失败时保留上一份快照；
- 面板高度 156 / 312 / 470 / 480、5 行可视区、滚轮上限、动画矩形中的反向坐标命中；
- 入口类发现、`ScheduleRefresh(1s)` 间隔、点击展开、`×` 关闭、实例缓存与 `Dispose` 停止刷新；
- 深 / 浅两套主题下组件与面板的离屏绘制。

## 真实宿主验证（NotchPeninsula v2.3.6）

插件已安装到本机 `D:\下载\plugins\NetworkSpeedMonitor`，并在获授权后重启宿主完成实际验证：

- **加载成功**：宿主日志出现 `已加载 com.nps.networkspeed v1.0.0 (实时网速)`，随后是 `NetworkSpeedMonitor/NetworkSpeedMonitor.dll 加载耗时 125ms（2/4）`；显示顺序中追加了 `NetworkSpeedMonitor/NetworkSpeedMonitor.dll`。
- **收起态进入布局**：日志有 `[插件行] com.nps.networkspeed.widget 放行 w=152 used=218.62 budget=1244.23`，实机截图 [host-collapsed.png](artifacts/host-collapsed.png) 中可见 `▼ 速率 ▲ 速率 ⌄`。
- **每秒驱动 UI**：日志持续记录组件测宽 / 收窄（如 `提交 152 → 163`、`提交 163 → 171`、`提交 138 → 155`），说明 1 秒刷新在更新快照并触发布局重测。
- **左键展开**：真实点击胶囊后，宿主日志记录 `[PluginHost] 已展开插件详情页: com.nps.networkspeed.widget`，窗口高度从 220 变为 357；实机截图 [host-expanded.png](artifacts/host-expanded.png) 显示 3 个适配器及各自的收 / 发速率、趋势图和总速率。
- **列表实时刷新**：展开状态下连续三张截图的表头速率分别为 `▼ 2.1 KB/s / ▲ 750 B/s`、`▼ 1004 B/s / ▲ 256 B/s`、`▼ 68.1 KB/s / ▲ 8.2 KB/s`，无需重新展开。
- **关闭按钮**：点击面板右上角 `×` 后，宿主日志记录 `[PluginHost] 已收起插件详情页`，窗口高度从 357 恢复到 220，重新显示收起态胶囊。

相关证据保存在 [host-runtime.log](artifacts/host-runtime.log)（宿主 `app.log` 摘录）、[host-expanded-full.png](artifacts/host-expanded-full.png) 与 [host-collapsed-full.png](artifacts/host-collapsed-full.png)（窗口原始截图）。真实宿主当前保持运行，面板已收起，胶囊持续显示实时速率。

说明：宿主里的运行环境是参考图中的三块网卡（`WLAN 2`、`以太网 2`、`vEthernet (Default Switch)`）；超过 5 个网卡的滚动布局与鼠标悬停高亮由单元测试和离屏预览覆盖，本机当前没有足够的可用网卡在宿主中现场滚动验证。

## 已知限制

- 仅支持 Windows（依赖 `iphlpapi.dll` 的 `GetIfTable2`）；仅针对 NotchPeninsula v2.3.6 的插件 API 编译。
- 每秒采样一次，因此短于 1 秒的突发流量会被平均；这是按“每秒自动刷新”的约定设计的。
- 统计的是网卡层字节数，不按进程 / 连接拆分；VPN 等隧道上层的加密流量在物理网卡上仍会被计入。
- 本插件不写注册表、不创建计划任务、不联网；全部数据来自本机网卡计数器的进程内只读采样。

## 许可

插件自身代码采用 MIT 许可（见 [LICENSE](LICENSE)）。`eng/` 下的 NotchPeninsula 编译期 API 引用归上游作者所有（Apache-2.0），SkiaSharp 归其作者所有；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
