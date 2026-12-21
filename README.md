# PowerPilot 性能控制台

轻量、零外部依赖的 Windows 性能控制台：**笔记本 / 台式机通用**，单文件 exe（约 100 KB，C# 5 + .NET Framework 4.x WinForms，系统自带运行库，无需安装任何东西）。

![界面预览](docs/preview.svg)

## v3.0 更新要点

- **模式切换毫秒级完成**：改用 Windows `powrprof.dll` 进程内 API（`PowerWriteAC/DCValueIndex` + `PowerSetActiveScheme`），不再串行启动 10 个 `powercfg.exe` 进程。实测切换耗时 **25~75 ms**（v2.x 约 0.7~1 s）。
- **界面物理分辨率直绘 + 静态层缓存**：高 DPI 下文字不再发糊，每秒只重绘圆环 / 曲线 / 数值区域，待机单核 CPU 约 **2.2%**。
- **修复高 DPI 热区偏移**：v2.x 在 125% 及以上缩放时点击热区整体向下偏移 25%，可能把"平衡"判成"节能"。已修复并实测验证。
- **进程采样零句柄开销**：改用 PDH `\Process(*)` 通配计数器一次采集，不再逐个打开进程句柄。
- 新增：托盘图标与菜单、快捷键、智能模式、自定义模式、电池健康、温度/满载告警、刷新率切换、亮度滑条、CSV 导出、结束进程、开机自启（可选）、中英文切换、窗口位置记忆。

## 功能特性

### 一键三档电源模式

点击卡片立即生效，同时写入 AC（接电）与 DC（电池）两组参数：

| 模式 | 最小处理器状态 | 最大处理器状态 | 处理器加速模式 | 系统散热方式 | Windows 电源叠加层（需管理员） |
|---|---|---|---|---|---|
| 性能模式 | 100% | 100% | 激进 | 主动 | 最佳性能 |
| 平衡模式 | 5% | 100% | 启用 | 被动 | 平衡（默认） |
| 节能模式 | 5% | 55% | 关闭 | 被动 | 最佳能效 |

- **自定义模式**：点右上角"自定义"可修改三档的上述参数并保存（`HKCU\Software\PowerPilot`），支持恢复默认。
- **智能模式**：点右上角"智能"开启。规则：接电源 → 性能；用电池 → 节能；CPU 热区温度 ≥ 85℃ 持续 10 秒 → 自动降一档，120 秒冷却防抖。手动切换后智能模式暂停 10 分钟。
- 切换过程卡片显示"应用中…"，完成日志中附带实际耗时（毫秒）。
- 若电源方案不含"系统散热方式"隐藏项（部分机器如此），切换日志会提示"无散热策略项"，其余参数照常生效。

### 实时硬件仪表

每秒刷新：CPU 使用率 / CPU 频率 / CPU 温度 / 内存占用 / GPU 使用率 / 磁盘活动（圆环平滑过渡）。

### 风扇与散热卡片

- 旋转风扇动画 + 运行状态 + 转速 + 相对风量 + 占空比圆弧。
- 能读到真实转速时标注 **实测**（绿色）：依次尝试 `Win32_Fan`、LibreHardwareMonitor、OpenHardwareMonitor WMI 命名空间。
- 读不到时回退为 **估算**（橙色"估算"徽标），并显示热区温度、散热策略与临界温度。
- **屏幕亮度滑条**（笔记本，通过 `WmiMonitorBrightness`；台式机不支持时自动隐藏）。

### 实时曲线

最近 60 秒滚动，CPU / 温度 / 风扇 / GPU 四条曲线；内存保留 5 分钟历史，点"导出CSV"可导出最近 5 分钟数据。

### 硬件与系统信息

机型、处理器（核/线程）、显卡（自动过滤虚拟显卡）、内存（总量 + 已用）、电池（电量 / 供电状态 / 充电状态 / 预计续航 / **电池健康度**）、屏幕分辨率与刷新率、网络上下行、运行时长。

### 功能开关与电源参数

- 游戏模式、透明效果（立即广播生效）、窗口动画：点击行切换。
- **屏幕刷新率**：点击在当前分辨率支持的刷新率间循环切换（仅本次会话，不改注册表）。
- 当前生效参数：最小/最大处理器状态（AC/DC 不一致时同时显示）、加速模式、散热方式、Windows 电源模式。

### 实时资源占用 Top 5

每 3 秒采样（PDH 一次采集），按进程名合并；**右键可结束该进程**。

### 托盘与快捷键

- 关闭按钮 / 最小化按钮：隐藏到托盘；双击托盘图标恢复；托盘右键菜单可切换模式、开关智能模式、切换语言、设置开机自启、退出。
- 托盘提示文字实时显示 CPU / 温度 / 当前模式。
- 快捷键：`Ctrl+1` 性能，`Ctrl+2` 平衡，`Ctrl+3` 节能，`Esc` 隐藏到托盘。
- 记住上次窗口位置。

### 告警

- CPU 热区温度 ≥ 85℃ 持续 10 秒 → 托盘气泡提醒（温度降到 78℃ 以下后重新启用）。
- CPU 使用率 ≥ 97% 持续 30 秒 → 托盘气泡提醒（附带 Top1 进程名）。

### 其他

- 单实例：重复启动会激活已有窗口。
- 自检：`PowerPilot.exe --selftest` 在同目录生成 `selftest.txt`。
- 开机自启：托盘菜单勾选后写入 `HKCU\...\Run`，自启参数为 `--minimized`（静默到托盘）。
- 高 DPI + 小屏自适应：按 `AppliedDPI` 缩放，屏幕放不下时自动等比收窄；环境变量 `POWERPILOT_SCALE` 可强制 0.5~2 缩放比。
- 中英文切换（托盘菜单）。

## 运行

1. 直接运行 `PowerPilot.exe`（使用源码仓库可先执行 `build.bat` 编译）。
2. 无需管理员权限。仅"Windows 电源叠加层"在非管理员下会提示"叠加层需管理员"，其余功能正常。

## 笔记本 / 台式机通用设计

| 场景 | 处理方式 |
|---|---|
| 台式机无电池 | 通过 `Win32_Battery` 检测，显示"无电池（台式机）" |
| 独立显卡 + 核显 / 虚拟显卡 | `Win32_VideoController` 过滤 Idd/Virtual/Oray/Basic/Remote 等虚拟适配器 |
| 多显示器 | 按主显示器输出并标注屏数 |
| 台式机主板开放风扇转速 | `Win32_Fan` 直接拿到实测 RPM |
| 装了 LibreHardwareMonitor / OpenHardwareMonitor | 读取其 WMI 命名空间中的 Fan 传感器 |
| 笔记本 BIOS 封闭转速 | 温度估算模型，明确标注"估算" |
| 台式机无亮度接口 | 亮度滑条自动隐藏 |
| 当前分辨率只有一种刷新率 | 刷新率项显示当前值，不显示切换箭头 |
| 1366×768 等低分辨率屏幕 | 自动等比缩放整个界面（含鼠标热区映射） |

## 风扇估算模型

```
目标占空比 = (热区温度 - 42) / (88 - 42) × 100%     （无温度数据时退化为 CPU 负载 × 0.6）
散热策略 = 主动  → +8%
性能模式 +12% / 节能模式 -8%，限幅 0~100
每秒按 12% 的惯性向目标靠拢（模拟风扇加减速滞后）
估算转速 = 1500 + 占空比/100 × 3300 RPM
实测 RPM → 负载百分比 = (RPM - 1000) / 3500 × 100（用于动画、状态和曲线，限幅 0~100）
```

## 数据来源

| 指标 | 来源 |
|---|---|
| CPU 使用率 / 频率 / 磁盘 | PDH：`Processor / Processor Information / PhysicalDisk` |
| 温度 | PDH `Thermal Zone Information(*)\Temperature`（单位启发式自动识别） |
| GPU 使用率 | PDH `GPU Engine(*)\Utilization Percentage`（多引擎取最大值） |
| 内存 | `GlobalMemoryStatusEx` |
| 电池 / 电源 | `GetSystemPowerStatus` + `Win32_Battery` + `BatteryFullChargedCapacity` / `BatteryStaticData`（健康度） |
| 网络 | `NetworkInterface.GetIPStatistics()`（IPv4 + IPv6） |
| 进程占用 | PDH `\Process(*)\% Processor Time` / `Working Set` / `ID Process`（一次采集） |
| 风扇转速 | `Win32_Fan` → LibreHardwareMonitor → OpenHardwareMonitor → 温度估算模型 |
| 电源参数读写 | `powrprof.dll`：`PowerGetActiveScheme` / `PowerReadAC|DCValueIndex` / `PowerWriteAC|DCValueIndex` / `PowerSetActiveScheme` |
| 叠加层 | 注册表 `HKLM\...\Power\User\PowerSchemes\ActiveOverlayScheme` |
| 屏幕亮度 | `root\wmi` `WmiMonitorBrightness` / `WmiSetBrightness` |
| 刷新率 | `EnumDisplaySettings` / `ChangeDisplaySettings` |

> 所有 PDH 计数器均使用 `PdhAddEnglishCounter`，在中文等非英文系统上也能正常工作。

## 编译

需要 Windows 自带的 .NET Framework 4.x 编译器（`csc.exe`，无需安装 SDK）：

```bat
build.bat
```

等价命令：

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu ^
  /win32icon:PowerPilot.ico /out:PowerPilot.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll PowerPilot.cs
```

> 源码只用 C# 5 语法，以便用 .NET Framework 4.x 自带的旧版 `csc` 直接编译。

## 已知限制

- 温度读数来自 ACPI 热区（整机热区），并非 CPU 封装二极管温度；部分台式机主板没有热区计数器，此时温度显示 `--`，风扇改用 CPU 负载模型估算。
- 多数笔记本 BIOS 不通过标准接口暴露风扇转速，此时只能给出标注"估算"的转速。
- "性能模式"会把最小处理器状态设为 100%，低负载时也会保持高频、风扇会明显变响，日常建议使用"平衡模式"。
- "Windows 电源叠加层"（最佳性能 / 最佳能效）需要管理员权限。
- 刷新率切换仅对当前会话生效，不改系统注册表。

## 许可

[MIT](LICENSE)
