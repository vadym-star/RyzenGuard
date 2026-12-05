<p align="center">
  <img src="logo.png" width="96" alt="RyzenGuard 标志">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  让你的 AMD Ryzen 笔记本的功耗限制、性能模式和风扇始终保持<b>你</b>设定的样子。<br>
  适用于固件总是把一切重置、又不提供任何手动控制选项的笔记本。
</p>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.uk.md">Українська</a> ·
  <a href="README.pl.md">Polski</a> ·
  <a href="README.bg.md">Български</a> ·
  <b>简体中文</b> ·
  <a href="README.es.md">Español</a> ·
  <a href="README.pt-BR.md">Português</a> ·
  <a href="README.de.md">Deutsch</a>
</p>
<p align="center"><sub>The <a href="../README.md">English README</a> is the main version. Translations may lag behind it.</sub></p>

<p align="center">
  <img src="dashboard.png" width="820" alt="RyzenGuard 主界面">
</p>

## 为什么要做这个

很多游戏本的 CPU 温度远高于实际需要。RyzenAdj 之类的工具可以降低功耗限制，但每当你切换模式、插上充电器或唤醒笔记本时，固件都会悄悄把自己的数值写回去。结果你一整天都在手动重新设置限制。

RyzenGuard 常驻在系统托盘，每隔几秒从 CPU 读回当前限制，一旦固件把它们重置，就立刻恢复成你的设定。在此基础上，它还补上了某些笔记本根本没有提供的控制项：在 Fn+Q 失灵时切换性能模式、风扇控制、GPU 选项以及电池充电上限。

## 功能

| | 任意 AMD Ryzen 笔记本 | Lenovo Legion / IdeaPad（额外） |
|---|---|---|
| CPU 功耗限制（STAPM、Fast、Slow）和温度限制，每次被重置后自动恢复 | ✅ | ✅ |
| 三个配置（Quiet / Balanced / Performance），各有独立的限制 | ✅ Windows 电源模式 | ✅ 联想模式，与 Fn+Q 相同 |
| 按应用规则：游戏或应用运行时自动切换模式 | ✅ | ✅ + 风扇全速 |
| 实时 CPU 温度和功耗，2 分钟曲线图 | ✅ | ✅ |
| 为每个应用选择使用哪块 GPU | ✅ | ✅ |
| NVIDIA GPU 状态和核心频率限制 | ✅ 需要 NVIDIA GPU | ✅ |
| GPU 功耗限制（cTGP + Dynamic Boost）、MUX 切换（混合 / 仅独显） | | ✅ |
| 风扇转速、风扇全速、过热时提高风扇转速 | | ✅ |
| 自定义固定风扇转速和风扇曲线 | | 🧪 仅限 Legion 5 15ACH6H，实验性功能 |
| 电池：养护模式、快速充电、自定义充电上限（60–100%） | | ✅ |
| 电池健康度和充电循环次数 | ✅ | ✅ |

RyzenGuard 会检测你的笔记本支持哪些功能，并隐藏其余所有选项。

<p align="center">
  <img src="performance.png" width="410" alt="性能模式">
  <img src="gpu.png" width="410" alt="GPU 页面">
  <img src="fans.png" width="410" alt="风扇页面">
  <img src="battery.png" width="410" alt="电池页面">
</p>

## 支持的硬件

- **CPU：** [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj) 支持的 AMD Ryzen 移动处理器：
  Ryzen 2000/3000（Raven Ridge、Picasso）、4000（Renoir）、5000（Lucienne、Cezanne）、6000（Rembrandt）、7020
  （Mendocino）、7040（Phoenix）、8040（Hawk Point）、7045（Dragon Range）、Ryzen AI 300（Strix Point、Krackan Point）、
  Ryzen AI Max（Strix Halo）、9000HX（Fire Range）。
  不支持 Intel CPU。
- **系统：** Windows 10 或 11，64 位。.NET Framework 4.8 已经是 Windows 自带的组件。
- **GPU 功能：** 任意装有最新驱动的 NVIDIA GPU。AMD 和 Intel GPU 仍可使用按应用选择 GPU 的功能。
- **联想功能：** 具备 Legion / IdeaPad 固件接口（即 Lenovo Vantage 所使用的接口）的联想笔记本。

### 已测试机型

| 笔记本 | CPU | GPU | 状态 |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU)，BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | 全部可用，包括实验性风扇控制 |

在其他笔记本上跑起来了？欢迎提交 issue，写明你的型号和哪些功能可用，以便把它加入此列表。

## 安装

1. 从 [Releases](https://github.com/vadym-star/RyzenGuard/releases) 下载最新的 `RyzenGuard-x.y.z.zip`。
2. 解压到一个会长期保留的文件夹，例如 `C:\Tools\RyzenGuard`。请把所有文件放在一起：驱动必须和 `RyzenGuard.exe` 位于同一目录。
3. 运行 `RyzenGuard.exe` 并同意管理员权限提示。RyzenGuard 需要管理员权限才能与 CPU 通信。
4. 在 **Settings**（设置）中打开 **Launch with Windows**（开机启动）。之后它会以管理员权限隐藏启动到托盘，不再弹出提示。

### 首次运行

在你明确操作之前，笔记本上的任何设置都不会改变。首次启动时，RyzenGuard 会读取笔记本当前使用的限制，并将其作为每个配置的初始值。在 Dashboard（主界面）或 Performance（性能）页面修改这些值，然后点击 **Apply**（应用）。从那一刻起，它就会守住你的限制。

对于一台过热的 45 W 游戏本，一个合理的起点是：持续功耗 **25–30 W**，加速功耗相同，**温度限制 83–88 °C**。功耗越低，笔记本越凉快、越安静；超过约 35 W 后，大多数笔记本只会更热，而不会更快。

## 安全

- **限制不是永久的。** RyzenGuard 设置的一切在重启后或退出程序时都会失效。如果感觉有什么不对，退出 RyzenGuard 并重启笔记本即可。
- **温度限制。** AMD 给这些 CPU 标定的最高温度为 95–105 °C。把限制调低始终是安全的；调到高于笔记本出厂值则需要你自己承担后果。
- **WinRing0 驱动。** RyzenAdj 通过 WinRing0 驱动与 CPU 通信，该驱动存在一个已知漏洞（CVE-2020-14979）。部分杀毒软件（在某些系统上包括 Microsoft Defender）会将其标记为黑客工具。许多调校工具都使用同一个驱动。做决定之前请先阅读 [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)。
- **实验性风扇控制**会直接写入笔记本的嵌入式控制器（EC）。目前只知道 Legion 5 15ACH6H 的寄存器映射，因此该选项在其他型号上根本不会出现；在这款机型上，它默认关闭，需要你在 Settings 中手动开启。手动风扇模式带有过热保护：CPU 超过 92 °C 或 GPU 超过 90 °C 时，风扇会切到全速。在测试笔记本上，曾在满负载游戏时反复修改风扇和 GPU 设置，导致过一次硬重启。不要在你在意的游戏进行到一半时折腾风扇设置。

## 从源码构建

你需要在 Windows 上安装 [.NET SDK](https://dotnet.microsoft.com/download)（6.0 或更高版本）。

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` 会从 RyzenAdj 的官方发布页下载它，构建应用，并在 `dist\` 中生成可直接使用的文件夹和 zip 包。

如果只想调整界面、不需要管理员权限或实际硬件：运行 `dotnet build src -c Preview`，然后
`src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` 会用演示数据把每个页面渲染成 PNG
（加上 `--generic` 可模拟没有联想功能的笔记本）。

## 工作原理

- **CPU 限制**通过 `libryzenadj.dll`（P/Invoke）实现。一个定时器每隔几秒读回电源表（power table），如果与你的数值不同就重新应用；电源状态变化（充电器、睡眠）会立即触发一次检查。
- **联想模式、风扇、GPU 功耗、MUX** 通过 `root\WMI` 中的联想 WMI 类实现（`LENOVO_GAMEZONE_DATA`、`LENOVO_FAN_METHOD`、`LENOVO_GPU_METHOD`）。风扇全速和自定义 GPU 功耗只能在联想的 Custom mode（自定义模式）下使用，因此 RyzenGuard 会在需要时切换到该模式，同时保留你的 CPU 限制。
- **电池**通过联想的 `\\.\EnergyDrv` 驱动实现。自定义上限其实就是在你设定的百分比时开关养护模式。
- **其他笔记本：** 性能模式使用 Windows 电源模式滑块，温度数据来自 CPU 和 NVML。
- **界面**基于 .NET Framework 4.8 上的 WPF。当你把窗口关闭到托盘时，窗口会被销毁，因此 RyzenGuard 在后台只占用约 0.3% 的单个 CPU 核心和约 12 MB 内存。

## 参与贡献

欢迎提交 Pull Request 和 fork，尤其是：

- 支持更多笔记本（其他代的联想、ASUS、HP、MSI）；
- 更多机型的风扇控制器映射，并附带安全验证的方法；
- 应用本身的翻译。

如果你为某个型号添加了支持，请说明你是如何测试的。

## 许可证

[GPL-3.0](../LICENSE)。第三方组件与致谢：[THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)。

RyzenGuard 与 AMD、Lenovo 或 NVIDIA 没有任何关联。使用风险自负。
