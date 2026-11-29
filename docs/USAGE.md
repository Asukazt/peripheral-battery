# 使用与开发说明

Windows 多品牌外设电量组件，v0.3.2 电量与循环统计构建。
自动发现已连接设备，集中显示电量、连接方式、可读的充电状态与部分雷蛇鼠标 DPI；
支持低电量阈值提醒、耳机/麦克风音量与默认设备切换、黑鲨 V3 Pro 降噪控制，
以及按设备保存的放电时长、耗电速度和续航估算。
这是扩大协议覆盖范围的测试版，不承诺所有型号、固件或接收器均可读取。

## 下载与运行

完整解压 `Peripheral-Battery-v0.3.2-win-x64.zip` 到新的可写目录，
例如 `D:\PeripheralBatteryPreview`，双击 `PeriDock.exe`，按 Windows 提示确认管理员权限。
自带 .NET，无需安装 SDK。不要在压缩包内启动，也不要覆盖当前安装。

初次启动在通知区域常驻，悬浮条默认隐藏。右键图标可切换“显示悬浮窗”，
此选择会保存。托盘悬停按类别显示“键盘：80% · 鼠标：10% · 耳机：48%”，
不显示具体型号；单击打开基本信息，双击打开详情。
多设备时可滚动查看。测试版使用按安装目录区分的进程锁和程序目录中的设置、日志，
可以与原版或其他目录的预览版共存。右键托盘可启用“开机启动”：使用按用户和安装路径区分的 Windows 登录计划任务，以最高权限运行，不保存密码。
任务只在当前用户登录后启动，约延迟 5 秒；允许电池供电且不设置运行时长上限。关闭自启只删除当前用户、当前目录的任务，不影响其他安装。
旧版同目录的 `Peripheral Battery` 注册表 Run 项会先注册并验证任务，再移除旧项；其他路径或其他程序的自启项保留。
移动程序目录前请先关闭自启，再从新目录启用；迁移失败会记录日志，可右键重新启用。

新版本位于 [v0.3.2 发布页](https://github.com/Asukazt/peripheral-battery/releases/tag/v0.3.2)，保留此前的多设备控制、官网图片与配色、自定义图片功能。

## 电量使用统计

右键托盘选择 **“电池使用统计”**，或在详情页点击 **“电池统计”**。
统计页将同型号的 USB、2.4G 和同名蓝牙读数汇总，离线时仍可查看曲线和上次记录的电量。
如果有两台完全同型号的设备，目前会共用一份统计。支持 24 小时、7 天和 30 天视图，
显示今日放电、本次放电、平均耗电、预计剩余时间、等效循环、充电次数和最近几次放电记录。
循环按区间内累计放电量计算，充电不清零；累计耗电 100% 计为 1 次，并据此折算每 100% 电量的用时。
采样中断时，如果前后读数可判断为放电，会补记电量下降和间隔时间；充电中或电量上升的间隔排除。
统计只保存在本机 `data/battery-history.jsonl`，保留 30 天，不随诊断包或发布包上传。
设备休眠、断开和充电期间不计入“今日放电/预计剩余”的连续放电时长；少于 1 小时或下降不足 3% 时不会给出续航估算。

## 官网图片与颜色选择

识别到内置映射中的具体型号后，在后台获取 Razer / ROG 及 Logitech、HyperX、MCHOSE、ATK、AULA、VGN/VXE 的官网图片，
电量读取不等待网络。首次需要联网；成功后缓存在 `data/device-images/`，可离线使用。
匹配不到型号、官网下架、页面结构改变或网络失败时显示通用类别图标，
不会把另一款鼠标的图片套用到未知型号。失败后约 24 小时重试。

点击设备图片，或右键托盘选择 **“设备图片与颜色 → 设备”**，可打开颜色/外观窗口。
官网提供可解析配色时可选择黑色、白色等；选择即时生效并按型号保存，重启后恢复。
同型号的 USB / 2.4G / 蓝牙通道共用选择；两台同型号设备暂不能分别选色。
也可以选择“自动”或“通用图标”。此功能只改变软件显示，不修改设备颜色、灯光或固件。
官网没有分色素材时，可能只有“官方外观”，或自动图片包含多个颜色。

窗口中的 **“导入自定义图片…”** 可从本机选择 PNG、JPG、BMP 或 ICO（最大 10 MB）。
图片经过解码验证、缩放并转为 PNG，复制到 `data/device-images/custom/`；导入后立即选中并保存，
重启后继续使用，不依赖原文件位置，也不等待官网联网。可再次导入替换，或切回官网配色、
“自动”“本地图片”“通用图标”。同型号共用自定义图片，未知型号也可导入。
取消文件选择或导入失败时保留原图；不会覆盖原有 overrides 中的个人图片，也不会上传所选文件。

已有个人图片可放在 `data/device-images/overrides/<型号键>.png`，自动模式会优先使用；
型号键为 `SHA256(归一化型号)` 前 24 位十六进制，具体算法见 `OfficialProductImages.FileKey`。
个人图片按型号隔离，不会发给其他用户。公开包仅含通用图标，不包含个人图片或官网图片缓存。

程序只请求内置映射中的官网 HTTPS 地址和受限的官方图片域名，不将未知设备名称、
设备路径、序列号、日志或诊断数据发送给图片服务；官网仍会收到普通网络请求信息。
原 ROG / Razer 映射包含 70 个型号入口；新品牌另增 39 个精确名称别名。映射数量不代表全部取图或电量协议均已实机验证。
preview.3 联网验证了 Basilisk V3 Pro、DeathStalker V2 Pro、Harpe Ace Aim Lab Edition、
Azoth X、Pelta 五款取图，以及 Basilisk 黑/白、Harpe 月光白选色和断网缓存恢复。

## 默认管理员启动与 USB 访问权限

从 preview.4 起，程序清单改为 `requireAdministrator`，双击运行即由 Windows 请求管理员权限，
无需先等读取失败再手动重启。若已从管理员进程启动，通常不会重复出现 UAC；
设备发现与电量查询子进程继承管理员权限，不会在每次刷新时重复请求。
首次启动取消 UAC 时程序不会启动；普通用户需要管理员凭据。手动启动仍遵循 UAC；启用自启时由已提权程序注册用户登录任务，后续登录由 Windows 任务计划程序按已授权的最高权限启动。
Windows 拒绝访问 HID 接口时，设备名称、VID/PID 和已知连接方式继续保留，
状态显示“访问被拒绝（Windows 错误 5）”，与“未连接”“协议未适配”分别显示。
USB 已枚举不等于读到了电量；2.4G 接收器存在也不代表其无线设备一定在线。
权限失败后清空显示的电量、充电状态和 DPI，不把上次读数当作实时读数。

`startup.1` 已移除重复的管理员重启菜单及提示；EXE 清单继续要求管理员权限。
当前账号需具备管理员权限；标准账号使用其他管理员账号凭据启动时，任务属于该管理员账号，不能保证原账号登录自启。
即使已是管理员，设备仍可能因驱动策略或其他原因拒绝访问；此时继续明确显示错误，
不会提示反复提权，也不会把旧电量当成实时数据。
请仅对你信任的运行包确认 UAC；管理员权限不保证解决所有驱动、固件或协议问题。

本机 Viper V3 Pro 的 USB 主接口为 `VID_1532&PID_00C0 / MI_00`。
普通权限返回错误 5；此前诊断材料确认管理员权限能够读到电量、充电和 1600 DPI。
退出雷蛇界面后仍会拒绝访问，因此本项目不把错误 5 直接解释为“雷蛇软件占用”。

## 本版新增六品牌协议

新增 Logitech、HyperX、MCHOSE、ATK、AULA、VGN/VXE 协议入口和品牌蓝牙识别，
覆盖 85 个新增 VID/PID 条目（81 个启用协议，4 个明确待适配）。
罗技接收器按配对槽位区分，共享 OEM ID 同时校验产品名称，不向无依据的变体盲发命令。
详细系列、例外、协议依据与验证边界见 [六品牌兼容说明](MULTIBRAND-COMPATIBILITY.md)。
**六个新品牌未在本机实机验证，不宣称全型号通杀。**
新品牌图片补充了 25 组官方来源、39 个精确名称别名及 38 张图片/配色；完整清单、系列图含义与缺项见 [官网图片覆盖](OFFICIAL-IMAGES.md)。共享接收器及未映射型号保留通用/自定义图片。

## 兼容范围

精确 VID/PID 清单见 [docs/device-catalog.json](device-catalog.json)。
其中 `protocolAvailable` 仅表示已接入对应协议；`hardwareVerified` 默认 false，
不作为全型号已验证的声明。不同 USB / 接收器 PID 可能属于同一型号。

| 类别 | 已接入的主要系列 | 限制 |
| --- | --- | --- |
| Razer 鼠标 | Viper、DeathAdder、Basilisk、Naga、Mamba、Lancehead、Pro Click、Cobra 等无线型号 | 按清单精确 PID；DPI 仅部分协议可读 |
| Razer 键盘 | BlackWidow V3 Pro、V3/V4 Mini HyperSpeed、V4 Tenkeyless HyperSpeed、DeathStalker V2 Pro/TKL | 接口与事务号按型号区分，新增型号待实机验证 |
| Razer 耳机 | BlackShark V3 Pro、V2 Pro 2020/2023 部分 PID、Barracuda Pro | 不能推广到所有黑鲨、梭鱼、北海巨妖或主机版本；0557 未适配 |
| ROG 键盘 | Azoth/X/Extreme/SE、Falchion/RX、Claymore II、部分 Strix Scope | OMNI 仅保留已验证过的 Azoth X 路由 |
| ROG / ASUS 鼠标 | Gladius III、Chakram/X、Keris Wireless、Harpe Ace Aim Lab、Spatha X、Pugio II、部分 Strix/TUF/TX | 部分旧型号仅提供 25% 档位估计；新 OMNI 型号未全面接入 |
| ROG 耳机 | Delta II/KJP、Pelta、Cetra SpeedNova | Cetra 显示左右耳较低电量，充电盒信息放在状态提示中 |
| 蓝牙 | ROG / Razer / Logitech / HyperX / MCHOSE / ATK / AULA / VGN/VXE 品牌的已连接设备 | 优先标准 Battery Service；不提供服务的设备不能保证有电量 |

此前本机已读到：Viper V3 Pro 2.4G 电量和 1600 DPI、Azoth X 蓝牙电量。
既有版本曾验证上述鼠标、BlackShark V3 Pro 同时有线读取，以及 Azoth X USB 电量。
preview.2 新构建普通权限实测：Viper V3 Pro USB 保留识别并报告错误 5；
BlackShark V3 Pro 2.4G 读到 51%，Azoth X 蓝牙 GATT 读到 81%。
该轮未实际操作 UAC 或以新版提权读取；旧版管理员诊断不能替代新版提权实测。
新增适配型号没有逐台实测，USB / 2.4G / 蓝牙协议与状态回归使用受控测试补充验证。

## 已知限制

- 未知型号仅识别名称与 VID/PID，标注未适配，不发送猜测的私有命令。
- 纯有线、没有电池的外设不会有电量；部分有电池设备也不开放可读协议。
- 蓝牙充电状态只有设备公开相应特征时才显示，否则为未知。
- 系统缓存明确标注；灰色百分比表示过期或缓存；权限失败直接显示 `--`，其他失败保留的旧读数会标记为过期。
- USB 与接收器同时枚举时，可能显示两个通道；不按名称强行合并，以免吞掉第二台同型号设备。
- 经典蓝牙目前只显示连接状态。BLE 缓存按设备名查找，同名设备的缓存可能无法可靠区分。
- 厂商软件占用、设备休眠、固件差异或共享接收器可能造成超时；约 30 秒刷新，失败时退避。
- DPI 区自动识别目录中的 Razer Feature 鼠标，显示实际型号并允许读写，写入后回读确认；未适配鼠标显示“该鼠标暂未适配”，隐藏编辑控件。
- 降噪区仅在检测到旋风黑鲨 V3 Pro（USB `0x0576` / 2.4G `0x0577`）时显示，支持关闭、主动降噪、环境感知及 1–4 级强度，设置后回读确认；没有该耳机时不显示本节。
- 低电量提醒按设备保存独立阈值，适用于每次刷新时发现的所有已适配设备（含 Logitech、HyperX、MCHOSE、ATK、AULA、VGN/VXE 目录型号）；未单独设置的设备沿用旧版全局阈值，升级不会丢失原有选择。
- 音频使用 Windows Core Audio 接口，可切换默认输出/输入、调节音量；设备驱动拒绝静音写入时会恢复开关并提示，不伪装成功。
- 不修改灯光或固件。部分 PA 耳机协议会临时切换查询模式，结束或超时后尝试恢复。

## 日志与诊断

`data/` 保存设置和当前读数，`logs/` 保存轮换日志与崩溃文件，
`diagnostics/` 保存主动导出的诊断 ZIP。应用不自动上传日志。
诊断中保留设备名称、匿名关联 ID、VID/PID、原生 Windows 错误码与失败原因；原始 HID 路径不写入发现结果。
导出会过滤常见用户名路径、设备路径和蓝牙地址。分享前仍需检查内容。
日志写入失败时回退到当前用户 LocalAppData/PeriDock/logs。

## 系统与构建

Windows 10 build 19041 或更高版本，x64。本轮仅在当前 Windows 11 电脑验证。
运行包仍使用 .NET 8.0.33，未签名；未完成干净系统、全部固件、休眠重连与长期稳定性测试。
此前发布记录的 .NET 8 支持结束日为 2026-11-10；本次未迁移运行时，
长期维护需要迁移到仍受支持的版本后重新验证。

在 Windows 安装 .NET 8 SDK 后，可运行：

```powershell
dotnet run --project src/tests/PeriDock.Tests.csproj -c Release -- --catalog docs/device-catalog.json
dotnet build src/PeriDock.csproj -c Release
dotnet run --project src/ui-checks/PeriDock.UiChecks.csproj -c Release
dotnet publish src/PeriDock.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -o dist/Peripheral-Battery-Preview
```

可选联网检查：`dotnet run --project src/tests/PeriDock.Tests.csproj -c Release -- --official-images <可写缓存目录>`。
普通回归检查无需联网；UI 检查包含颜色选择、保存提示及图片在现有界面中的更新。

UI 检查使用模拟数据。公开包不含个人设置、实时状态、日志、设计参考图或 SDK。
发行包包含 LICENSE、THIRD-PARTY.md 与 docs/licenses/，自包含运行时许可随包提供。
原创代码采用 MIT，第三方来源见 [THIRD-PARTY.md](../THIRD-PARTY.md)。
公开包内置通用设备图标，运行时可从官网获取产品图片；图片、各厂商品牌与产品名称归各自权利人所有，
厂商图片不因本项目 MIT 许可而改变授权。
本项目是非官方工具，与厂商无隶属关系。
