# NETWATCH // PUBLIC LIFE TERMINAL（WinUI 3 版）

把 [cyber-life-terminal](https://github.com/ggyyuig/cyber-life-terminal)（React + Vite + Electron）完整移植为原生 **WinUI 3 / C# / XAML** 桌面应用。界面、交互与那股“深夜赛博值班室”的味道保持不变，底层换成 Windows App SDK + Win2D。

![启动动画](docs/boot.png)

![主界面](docs/screen-main.png)

## 功能

- **状态总览**：十进制时钟 + 十六进制时钟、日期、距离 18:00 下班倒计时。
- **系统监控（模拟）**：CPU / MEM / NET 健康条随机游走，带百分比刻度和呼吸点。
- **全平台搜索**：微博、B 站、抖音、小红书；回车或点 `GO` 在默认浏览器中打开搜索页。
- **待办队列**：`add --task=` 新增，`EDIT` 或双击进入编辑，`ENTER` 保存，`DROP` 删除，`ACTIVE` 计数实时更新，数据持久化到本地 JSON。
- **天气 + 空气质量**：Open-Meteo 实时天气与 AQI，BigDataCloud 反查城市名；每 10 分钟刷新。定位不可用时回退到武汉。
- **热搜情报流**：微博 / B 站 / 抖音 / 小红书四个平台每 10 秒轮换；优先直连 `vvhan.com` 实时接口，失败时使用内置数据并在界面明确标注 **FALLBACK**，不会假装是实时数据。
- **赛博视觉**：Win2D 绘制矩阵雨、城市辉光、滚动网格、扫描线与数据波形；标题 glitch、启动动画、随机系统弹窗、底部打字机格言、跑马灯。
- **窗口适配**：自定义标题栏，窗口按当前显示器工作区 94% 居中显示，支持高 DPI 与多显示器。

## 环境要求

- Windows 10 1809（build 17763）及以上，推荐 Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- 可访问 NuGet（首次还原 `Microsoft.WindowsAppSDK` 与 `Microsoft.Graphics.Win2D`）

无需安装 Visual Studio：项目使用 Windows App SDK 1.8 的模块化包，XAML 编译与 MSIX 工具链由 NuGet 提供。应用以**非打包 + 自包含**方式构建，不要求机器预装 Windows App Runtime。

## 构建与运行

```powershell
.\build.ps1 -Run
```

脚本会自动寻找 `dotnet`（优先 `%USERPROFILE%\.dotnet\dotnet.exe`，其次 `PATH`），构建 x64 Release 并启动。

也可以直接用命令：

```powershell
dotnet build CyberLifeTerminal.csproj -c Release -p:Platform=x64
```

```powershell
.\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\NETWATCH.exe
```

Debug 构建把上面的 `Release` 换成 `Debug` 即可。

### 发布

```powershell
dotnet publish CyberLifeTerminal.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained true
```

产物位于 `bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\publish\`，拷贝整个目录即可分发（约 210 MB，体积主要来自自包含 .NET 与 Windows App SDK 运行时）。如需更小体积，可安装 Windows App Runtime 后改为框架依赖发布。

## 交互说明

| 操作 | 效果 |
| --- | --- |
| 搜索框输入后按 `Enter` / 点 `GO` | 用当前选中平台搜索 |
| 点击平台胶囊 | 切换搜索目标 |
| 待办输入框按 `Enter` / 点 `EXEC` | 添加任务 |
| 点击 `EDIT` 或双击任务文字 | 进入编辑，`Enter` 保存，失焦保存 |
| 点击 `DROP` | 删除任务 |
| 标题栏空白处拖动 | 移动窗口（使用系统原生拖拽区域） |

## 数据与持久化

| 内容 | 位置 |
| --- | --- |
| 待办列表 | `%LOCALAPPDATA%\NETWATCH\todos.json` |
| 上次定位结果 | `%LOCALAPPDATA%\NETWATCH\geo.json` |
| 启动 / 异常日志 | `%LOCALAPPDATA%\NETWATCH\app.log` |

热搜与天气为在线数据，不做本地缓存；网络失败时热搜回退内置条目并显示 `FALLBACK`，天气保留上次界面状态并显示 `LAST SYNC`。

## 与原 Electron 版的差异

| 方面 | Electron 原版 | 本移植版 |
| --- | --- | --- |
| 运行时 | Chromium + Node | 原生 WinUI 3 + .NET 8 |
| 渲染 | DOM / CSS 动画 | XAML + Win2D 即时绘制 |
| 热搜请求 | Vite 开发代理，打包后易失效 | 桌面端直接 HTTP，失败显式标记 FALLBACK |
| 持久化 | `localStorage` | `%LOCALAPPDATA%\NETWATCH\*.json` |
| 窗口 | 浏览器窗口 | AppWindow：自定义标题栏、工作区适配、PerMonitorV2 DPI |
| 分发 | Electron 安装包 | 自包含 x64 目录（未签名） |

## 项目结构

```
CyberLifeTerminal/
├─ App.xaml / App.xaml.cs          # 主题、画刷、控件样式、启动与全局异常日志
├─ MainWindow.xaml                 # 界面骨架：状态栏、搜索、待办、天气、热搜、弹窗、启动遮罩
├─ MainWindow.xaml.cs              # 时钟/健康模拟、待办 CRUD、搜索、天气、热搜轮播、Win2D 绘制
├─ Models/CyberModels.cs           # TodoItem / HotItem / WeatherInfo / 平台定义
├─ Services/AppStorage.cs          # LocalAppData JSON 读写
├─ Services/HotSearchService.cs    # vvhan 热搜接口 + 本地回退数据
├─ Services/WeatherService.cs      # Open-Meteo 天气 / AQI / 反向地理编码
├─ Assets/netwatch.ico             # 应用图标
├─ app.manifest                    # PerMonitorV2 DPI 与 Windows 兼容性声明
└─ build.ps1                       # 一键构建 / 启动脚本
```

## 已知限制

- 未做代码签名，首次运行可能触发 SmartScreen 提示。
- 系统监控条是氛围用的模拟数据，不读取真实性能计数器。
- 非打包应用申请定位权限可能被系统拒绝，此时回退武汉坐标。
- 热搜接口依赖第三方服务；不可达时会一直显示 `FALLBACK`，这是预期行为。
- 自包含输出较大；矩阵雨与波形定时重绘会占用少量 CPU，长时间挂机属正常现象。

## 诊断

若窗口未出现，可查看 `%LOCALAPPDATA%\NETWATCH\app.log`。设置环境变量 `NETWATCH_MINIMAL=1` 会启动一个最小空白窗口，用于排除 XAML 层问题：

```powershell
$env:NETWATCH_MINIMAL="1"; .\bin\x64\Debug\net8.0-windows10.0.19041.0\win-x64\NETWATCH.exe
```

---

原项目：[ggyyuig/cyber-life-terminal](https://github.com/ggyyuig/cyber-life-terminal)。本仓库为独立的 WinUI 3 移植实现。
