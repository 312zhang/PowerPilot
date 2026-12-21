# PowerPilot 性能控制台

轻量、零外部依赖的 Windows 性能控制台：**笔记本 / 台式机通用**，单文件 exe（约 71 KB，C# 5 + .NET Framework 4.x WinForms，系统自带运行库，无需安装任何东西）。

![界面预览](docs/preview.svg)

## 功能特性

- **一键三档电源模式**（点击卡片立即生效，修改当前电源方案的处理器参数）

  | 模式 | 最小处理器状态 | 最大处理器状态 | 处理器加速模式 | 系统散热方式 | Windows 电源叠加层（管理员可用时） |
  |---|---|---|---|---|---|
  | 性能模式 | 100% | 100% | 激进 | 主动 | 最佳性能 |
  | 平衡模式 | 5% | 100% | 启用 | 被动 | 平衡（默认） |
  | 节能模式 | 5% | 55% | 关闭 | 被动 | 最佳能效 |

- **实时硬件仪表**（每秒刷新，圆环平滑动画）：CPU 使用率 / CPU 频率 / CPU 温度 / 内存占用 / GPU 使用率 / 磁盘活动
- **风扇与散热卡片**：旋转风扇动画 + 运行状态 + 转速 + 相对风量 + 占空比圆弧
  - 能读到真实转速时标注 **实测**（绿色）：依次尝试 `Win32_Fan`、LibreHardwareMonitor、OpenHardwareMonitor（后两者需软件开启 WMI 提供器）
  - 读不到真实转速时（多数笔记本 BIOS 封闭）自动回退为 **温度模型估算**（橙色“估算”徽标），并显示热区温度、散热策略与临界温度
- **实时曲线图**：最近 60 秒滚动，CPU / 温度 / 风扇 / GPU 四条曲线
- **硬件与系统信息**：机型、处理器、显卡（自动过滤虚拟显卡）、内存、电池（无电池的台式机显示“无电池（台式机）”）、屏幕分辨率与刷新率（多屏显示屏数）、网络上下行、运行时长
- **功能开关**（点击行切换，即时写注册表）：游戏模式、透明效果（立即广播生效）、窗口动画
- **电源参数只读状态**：最小/最大处理器状态、处理器加速模式、系统散热方式、Windows 电源模式
- **实时资源占用 Top 5 进程**（每 3 秒采样，按进程名合并）
- **高 DPI + 小屏自适应**：按系统缩放比例（`AppliedDPI`）放大界面，4K/200% 下不再偏小；屏幕工作区放不下时自动等比收窄（可用环境变量 `POWERPILOT_SCALE` 强制指定 0.5~2 的缩放比）
- **操作日志**与**自检模式**：`PowerPilot.exe --selftest` 会在同目录生成 `selftest.txt`
- **低资源占用优化**（v2.1）：
  - GDI+ 绘图资源全缓存（画刷 / 画笔 / 圆角路径 / 顶部渐变），60 秒曲线复用采样缓冲，标题与图例宽度只测量一次
  - 小屏缩放模式复用离屏位图与其 `Graphics` 对象；窗口最小化时暂停界面重绘与风扇动画
  - 进程采样跳过 `Idle/System/Registry` 等无权或系统进程，减少异常开销；WMI 风扇转速读取频率降为每 6 秒一次（并缓存 WMI 作用域）

  > 实测（Ryzen 7 8745HS / 1920×1200，界面每秒刷新 + 风扇动画）：待机单核 CPU 占用由约 **5.7%** 降至约 **2.4%**（约 16 线程中的 0.15%），工作集内存约 75 MB。

- **v2.2 修复与加固**（按代码审查 13 处不足逐条处理）：
  - **P0 渲染回归**：60 秒曲线改为按需精确长度数组，修复 `count<60` 时曲线末尾连斜线到左上角的残留点问题
  - **电源 AC/DC**：三档模式同时写 `setacvalueindex` + `setdcvalueindex`（笔记本电池供电下同样生效）；界面有电池且 AC/DC 不一致时显示 “AC x% · DC y%”
  - **切换不再卡 UI**：模式切换改为线程池异步（6 个 `powercfg` 进程串行执行不再阻塞界面）
  - **启动提速**：风扇转速源探测移到后台线程，不再阻塞窗体首显
  - **GPU 读数修正**：多 GPU 引擎取最大值，避免求和虚高
  - **温度单位稳健**：自动识别开尔文 / 0.1K / 0.1°C / 摄氏并校验合理区间
  - **模式判定一致**：`ClassifyMode` 结合 Windows 叠加层判断，切换后直接锁定目标模式
  - **单实例**：重复启动会激活已有窗口，而不是开第二个进程
  - **网络统计完整**：改用 `GetIPStatistics()` 覆盖 IPv6
  - **资源释放**：关闭窗口时统一释放全部 GDI+ 字体 / 画刷 / 画笔 / 路径 / 渐变
  - **诊断与提示**：叠加层写入失败时日志明确提示“需管理员”，不再静默报成功
  - **高 DPI**：按 `AppliedDPI` 缩放界面，修复 4K/200% 下窗口偏小

## 运行

1. 直接运行 `PowerPilot.exe`（如使用源码仓库，可先执行 `build.bat` 编译）
2. 无需管理员权限；仅“Windows 电源叠加层”一项在非管理员下会提示“需管理员”，其余功能正常

## 笔记本 / 台式机通用设计

| 场景 | 处理方式 |
|---|---|
| 台式机无电池 | 通过 `Win32_Battery` 检测，界面显示“无电池（台式机）” |
| 台式机独立显卡 + 核显 / 虚拟显卡 | `Win32_VideoController` 过滤 Idd/Virtual/Oray/Basic/Remote 等虚拟适配器，保留真实 GPU |
| 多显示器 | 屏幕信息按主显示器输出并标注屏数 |
| 台式机主板开放风扇转速 | `Win32_Fan.CurrentReading` 直接拿到实测 RPM |
| 装了 LibreHardwareMonitor / OpenHardwareMonitor | 读取其 WMI 命名空间中的 Fan 传感器作为实测 RPM |
| 笔记本 BIOS 封闭转速 | 使用温度估算模型，明确标注“估算” |
| 1366×768 等低分辨率屏幕 | 自动等比缩放整个界面（含鼠标热区映射） |
| 不同 CPU | 不写死型号，最大频率取 `Win32_Processor.MaxClockSpeed`，频率圆环按实际最大频率计算百分比 |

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
| CPU 使用率 / 频率 / 磁盘 | 原生 PDH：`Processor / Processor Information / PhysicalDisk` |
| 温度 | PDH `Thermal Zone Information(*)\Temperature`（单位启发式：开尔文 / 0.1K / 0.1°C / 摄氏自动识别，并校验 -20~150°C） |
| GPU 使用率 | PDH `GPU Engine(*)\Utilization Percentage`（多引擎取最大值，避免求和虚高） |
| 内存 | `GlobalMemoryStatusEx` |
| 电池 / 电源 | `GetSystemPowerStatus` + `Win32_Battery` + `BatteryFullChargedCapacity` |
| 网络 | `NetworkInterface.GetIPStatistics()`（IPv4 + IPv6 合并统计） |
| 进程占用 | 每 3 秒采样 `Process.TotalProcessorTime` / `WorkingSet64` |
| 风扇转速 | `Win32_Fan` → LibreHardwareMonitor → OpenHardwareMonitor → 温度估算模型 |
| 电源参数 | `powercfg` + 注册表 `HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes`（AC 与 DC 的 Min/Max/加速/散热均读写） |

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

- 温度读数来自 ACPI 热区（整机热区），并非 CPU 封装二极管温度；部分台式机主板没有热区计数器，此时温度显示 `--`，风扇自动改用 CPU 负载模型估算
- 多数笔记本 BIOS 不通过标准接口暴露风扇转速，此时只能给出标注“估算”的转速
- “性能模式”会把最小处理器状态设为 100%，低负载时也会保持高频、风扇会明显变响，日常建议使用“平衡模式”
- “Windows 电源叠加层”（最佳性能 / 最佳能效）需要管理员权限

## 许可

[MIT](LICENSE)
