# SmartFactory Client

<p align="center">
  <strong>SmartFactory 桌面客户端：WPF 视觉检测工作站与设备边缘采集服务</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET%2010-512BD4" alt="C# .NET 10">
  <img src="https://img.shields.io/badge/WPF-Desktop%20Client-0078D4" alt="WPF">
  <img src="https://img.shields.io/badge/OpenCV-Vision-5C3EE8" alt="OpenCV">
  <img src="https://img.shields.io/badge/Status-Developing-orange" alt="Developing">
</p>

<p align="center">
  <a href="#项目简介">项目简介</a> ·
  <a href="#为什么要单独做一个客户端">为什么独立客户端</a> ·
  <a href="#功能模块">功能模块</a> ·
  <a href="#与-web-项目的关系">与 Web 的关系</a> ·
  <a href="#快速开始">快速开始</a> ·
  <a href="#参与项目">参与项目</a>
</p>

> **如果你做过 C#、WPF、上位机、工业相机、OpenCV、PLC 或设备通信，欢迎关注这个项目。**
> 觉得有参考价值，欢迎 Star、Fork、提出 Issue，也欢迎一起完善工业软件客户端的工程实践。

---

## 项目简介

**SmartFactory Client** 是 SmartFactory 的现场桌面客户端仓库，面向需要与本地设备、工业相机和图像处理组件交互的制造现场。

它与 Web 管理端分开维护：Web 端负责中心业务、用户权限、工单、配方、质量记录和追溯；本仓库负责运行在现场工作站或边缘计算机上的桌面程序与设备采集进程。

本仓库规划包含两个主要程序：

1. **VisionStation：** 基于 C# / WPF 的视觉检测工作站，负责本地图片/相机接入、检测配方执行、OpenCV 图像处理、检测结果展示和证据文件留存。
2. **EdgeAgent：** 基于 .NET Worker Service 的设备边缘采集服务，负责设备连接、Modbus TCP 只读数据采集、心跳、状态和事件上报。

项目希望展示一条清晰的工业软件链路：

**本地设备/相机 → 客户端采集与处理 → API 上报 → Web 管理端展示 → 质量复核与产品追溯。**

## 为什么要单独做一个客户端？

工业现场与普通 Web 页面不同。相机 SDK、设备驱动、本地文件、图像缓存、网络波动以及边缘设备连接，通常需要在现场计算机上运行专门的进程。

把现场能力与 Web 业务服务分开，有几个好处：

- **硬件访问更直接：** WPF 客户端可以在本地调用相机厂商 SDK 和图像处理库。
- **故障边界更清楚：** 相机掉线或边缘采集进程异常，不应让中心 Web 服务整体崩溃。
- **适配更灵活：** 可根据现场设备增加不同 CameraProvider 和设备协议 Adapter。
- **便于独立发布：** 桌面端可以按 Windows 工作站环境单独打包、升级和排障。
- **更贴近上位机岗位：** 涵盖 WPF、图像显示、设备通信、异步任务、资源释放、异常处理和系统集成等实践。

## 功能模块

> 以下是项目设计目标与迭代范围。请以实际代码、Issue、Milestone 和 Release 为准；未实现的功能不代表已具备生产使用能力。

### 1. VisionStation：WPF 视觉检测工作站

| 功能 | 设计内容 | 首版范围 |
|---|---|---|
| 图像来源 | 本地图片加载、图片回放、模拟相机 | P0 |
| 图像显示 | 原图/标注图切换、缩放、适配窗口、图像信息 | P0 |
| ROI 配置 | 矩形区域选择、坐标保存、配方绑定 | P0 |
| OpenCV 基础处理 | 灰度、滤波、阈值、形态学、轮廓与面积统计 | P0 |
| 检测配方 | 产品/工位绑定、参数、阈值、版本管理 | P0 |
| 检测结果 | OK / NG / REVIEW、缺陷代码、测量值、处理耗时 | P0 |
| 检测证据 | 原图、标注图、算法参数与配方版本留存 | P0 |
| 人工复核 | 查看结果并提交复核信息到中心 API | P0/P1，按 API 实现进度 |
| 工业相机 | 通过 CameraProvider 适配指定品牌 SDK | P1，需真实硬件验证 |
| HALCON | 通过 VisionEngine Adapter 预留 | P1，需合法商业授权 |
| 深度学习/3D 视觉 | 独立算法与硬件专项扩展 | P2，不属于首版承诺 |

### 2. EdgeAgent：设备边缘采集服务

| 功能 | 设计内容 | 首版范围 |
|---|---|---|
| 设备模拟 | 模拟运行、待机、故障、离线及计数变化 | P0 |
| Modbus TCP | 读取线圈/寄存器和配置点位 | P0，首版只读 |
| 设备心跳 | 上报最后通信时间和在线状态 | P0 |
| 遥测数据 | 采集值、质量位、时间戳与设备标识 | P0 |
| 事件与告警 | 状态变化、通信中断、故障事件 | P0 |
| 断线恢复 | 重连、日志缓冲、恢复后补传 | P0/P1，按实现及测试情况发布 |
| OPC UA 等协议 | 通过协议 Adapter 扩展 | P1 |
| 设备控制写入 | 不开放未经验证的生产控制写命令 | 不属于 V1.0 |

### 视觉工作站概念图

![SmartFactory VisionStation](docs/images/vision-station.png)

> 图片为视觉检测工作站界面概念设计/原型参考，不代表当前代码版本的真实运行截图。

## 与 Web 项目的关系

SmartFactory 由两个独立 GitHub 仓库组成：

| 仓库 | 职责 |
|---|---|
| [SmartFactory-Web](https://github.com/VectorHornet/SmartFactory-Web) | Vue 管理端、ASP.NET Core API、业务数据、用户权限、工单、视觉配方、质量记录、追溯和数据看板 |
| **SmartFactory-Client（https://github.com/VectorHornet/SmartFactory-Client）** | WPF 视觉工作站、相机与图像处理适配、EdgeAgent 设备采集和现场数据上报 |

### 两个项目如何协作？

```text
┌────────────────────────────────────────────┐
│             SmartFactory-Web               │
│ Vue 管理端 + ASP.NET Core API + SQL Server │
│ 工单 / 工艺 / 配方 / QMS / 追溯 / BI        │
└────────────────────┬───────────────────────┘
                     │ HTTPS / REST API
                     │ SignalR（服务端推送）
       ┌─────────────┴──────────────────┐
       │                                │
┌──────▼─────────────┐       ┌──────────▼───────────┐
│ VisionStation      │       │ EdgeAgent            │
│ WPF / OpenCV       │       │ .NET Worker Service  │
│ 图片/相机/检测结果  │       │ Modbus TCP / 遥测事件 │
└────────┬───────────┘       └──────────┬───────────┘
         │                              │
┌────────▼───────────┐       ┌──────────▼───────────┐
│ 工业相机/图片文件    │       │ PLC/设备/模拟器       │
└────────────────────┘       └──────────────────────┘
```

![SmartFactory 系统架构](docs/images/system-architecture.png)

### 典型业务流程

1. 生产人员在 Web 端创建工单并发布到指定工位。
2. VisionStation 通过 API 获取工位、产品、工单和已发布检测配方信息。
3. 本地相机或图片回放提供图像，视觉引擎执行检测。
4. 客户端保存原图/标注图，并将检测结果及文件元数据提交到 API。
5. EdgeAgent 采集设备状态和点位数据，并将遥测事件上报到 API。
6. Web 端查看设备状态、视觉检测、质量复核及产品 SN/批次追溯。

### 接口与版本兼容

- 中心服务的 API 是业务数据的唯一权威来源；客户端不直接连接或修改业务数据库。
- 客户端通过 HTTPS 调用版本化 `/api/v1` 接口；实时消息按服务端发布的 SignalR 契约订阅。
- API DTO/事件字段应以 Web 仓库 `docs/api/` 中发布的 OpenAPI/契约为准。
- 两个仓库独立发布，但必须记录兼容的 Web/API 版本。若 API 契约发生破坏性变化，应升级 API 主版本或提供兼容迁移策略。
- 没有连接 Web/API 时，可以使用本地图片和设备模拟器做有限演示；未同步的数据不能视为已写入中心生产履历。

## 技术栈

| 层级 | 技术 | 说明 |
|---|---|---|
| 桌面 UI | C#、WPF、.NET 10 Windows | 视觉工作站界面与交互 |
| 图像处理 | OpenCV、OpenCvSharp | 首版传统视觉基础算法 |
| 相机接入 | `ICameraProvider` 抽象 | 文件回放、模拟相机；真实相机按品牌/型号适配 |
| 视觉算法接口 | `IVisionEngine` 抽象 | 隔离算法引擎，避免业务层绑定具体库 |
| 设备采集 | .NET Worker Service | 长期运行的设备边缘进程 |
| 工业通信 | Modbus TCP（首版只读） | 设备点位读取、状态和事件 |
| API 通信 | HttpClient、REST、SignalR | 与中心 Web/API 通信 |
| 日志 | Serilog / Microsoft.Extensions.Logging | 结构化日志与现场排障 |
| 测试 | xUnit | 单元测试、集成测试和视觉样例回归 |

### 视觉集成边界

- **OpenCV：** 首版优先使用，用于基础图像处理与规则检测。请锁定 OpenCV/OpenCvSharp 版本，并检查 NuGet 包、原生运行时和传递依赖的许可证。
- **HALCON：** 仅预留适配接口。HALCON 是商业软件，必须由使用者自行取得合法开发和运行授权；本项目不随包分发 HALCON DLL、Runtime 或 License 文件。
- **工业相机 SDK：** 需按相机品牌、型号、驱动、接口类型和 SDK 版本单独适配、测试。接口预留不等于承诺兼容所有相机。
- **图像与内存：** Mat、Bitmap、相机句柄、SDK Buffer 等资源应确定性释放；检测失败、图像异常或处理超时不得伪装为 OK。

## 快速开始

### 环境准备

- Windows 10/11 x64 开发或运行环境
- Visual Studio 2022（安装 .NET 桌面开发工作负载）或支持 .NET 10 的 .NET SDK
- .NET 10 SDK
- Git
- 可选：工业相机及对应厂商 SDK；没有相机时可先使用图片回放/模拟模式
- 可选：Modbus TCP 模拟器或测试设备

### 获取代码

```bash
git clone https://github.com/VectorHornet/SmartFactory-Client.git
cd SmartFactory-Client
```

### 构建

```bash
dotnet restore
dotnet build
```

### 运行说明

- 使用 Visual Studio 打开仓库中的解决方案文件（`.sln`），设置 `SmartFactory.VisionStation` 为启动项目运行 WPF 工作站。
- 将 `SmartFactory.EdgeAgent` 配置为本地模拟模式，或在授权与网络条件具备时连接测试设备。
- 在客户端配置中填写 Web/API 的 Base URL、工位编码和必要的认证配置。
- 首次体验建议先使用样例图与模拟设备，不要直接连接生产设备。

> 具体解决方案名称、启动参数、配置文件和运行命令以仓库实际发布版本为准。请勿将生产环境 Token、设备密码、相机授权文件或真实客户图片提交到 Git。

## 配置示例

建议提供不含密钥的 `appsettings.example.json` 或本地开发配置模板，至少说明：

```json
{
  "Api": {
    "BaseUrl": "https://localhost:7001/",
    "ApiVersion": "v1"
  },
  "Client": {
    "StationCode": "VIS-01",
    "Mode": "Simulation"
  },
  "ImageStorage": {
    "RootPath": "./data/vision-images"
  },
  "DeviceAgent": {
    "Mode": "Simulation",
    "PollingIntervalMs": 1000
  }
}
```

以上为配置结构示例，不包含账号、密码或访问令牌。正式字段以实际代码实现为准。

## 项目结构（建议）

```text
SmartFactory-Client/
├─ src/
│  ├─ SmartFactory.VisionStation/    # WPF 视觉工作站
│  ├─ SmartFactory.Client.Core/      # CameraProvider、VisionEngine、客户端服务
│  ├─ SmartFactory.EdgeAgent/        # .NET Worker Service、Modbus 采集
│  └─ SmartFactory.Client.Contracts/ # 与 Web API 同步的 DTO/契约或生成客户端
├─ tests/
│  ├─ SmartFactory.Client.Tests/
│  └─ SmartFactory.VisionTests/
├─ samples/
│  └─ vision-images/                 # 许可清晰的样例图/合成图
├─ docs/
│  ├─ images/
│  ├─ api-compatibility.md
│  ├─ camera-adapter-guide.md
│  └─ deployment-guide.md
└─ LICENSE
```

## 开发路线图

- [ ] WPF 主框架、日志、配置和异常处理
- [ ] 图片文件回放与模拟相机 Provider
- [ ] OpenCV 基础处理与 ROI 配置
- [ ] 视觉配方版本、检测结果和图像证据留存
- [ ] Web API 登录与检测结果上报
- [ ] 设备模拟器与 Modbus TCP 只读采集
- [ ] EdgeAgent 心跳、状态、事件与断线恢复
- [ ] 指定工业相机 SDK 适配（需要真实型号与硬件）
- [ ] HALCON Adapter（需要合法商业授权）
- [ ] 自动化测试、安装包、日志诊断和部署文档

> 请根据实际 Release 更新进度；没有真实相机和真实工况测试的数据，不应宣称为量产检测能力或实际检出率。

## 参与项目

欢迎开发者、自动化工程师、机器视觉工程师和制造业 IT 从业者参与：

- **Star：** 如果项目对你有帮助，请点亮 Star。
- **Fork：** 欢迎复制项目进行学习、实验和功能扩展。
- **Issue：** 欢迎提交设备兼容性问题、Bug、功能建议和文档改进。
- **Pull Request：** 欢迎提交可复现、有测试说明的改动。

提交贡献时请注意：

1. 不要上传客户现场照片、产品图纸、工厂网络拓扑、设备凭据或个人信息。
2. 不要提交未经授权的相机 SDK、HALCON Runtime、License、厂商 DLL 或商业样例工程。
3. 涉及硬件的改动请注明品牌、型号、驱动/SDK 版本和测试环境。
4. 图像算法改动尽可能提供来源合法的样例图和回归测试说明。
5. 改动 API 请求/响应时，请同步检查 [SmartFactory-Web](https://github.com/VectorHornet/SmartFactory-Web) 的 API 契约兼容性。

## 相关项目

- **SmartFactory-Web：** [Web 管理端与中心 API 仓库](https://github.com/VectorHornet/SmartFactory-Web)

## 许可证

本仓库采用 **MIT License**。请阅读仓库根目录的 [`LICENSE`](LICENSE) 文件。

MIT 允许在保留版权及许可声明等条件下使用、复制、修改、合并、发布、分发、再许可和销售软件。第三方依赖、相机 SDK、驱动、HALCON、字体、图片和其他资源可能使用不同许可证，使用者必须分别检查其授权范围。

## 重要提醒与免责声明

1. 本项目的开发目的主要是**学习、研究、技术交流、原型验证和参考**，不是面向特定生产线的交付产品，也不构成机器视觉检测精度、设备兼容性、节拍、安全性或质量结果保证。
2. 本项目按 **“AS IS”（按现状）** 提供，不提供任何明示或默示担保，包括但不限于适销性、特定用途适用性和不侵权担保。
3. 作者不负责现场勘查、光学选型、镜头/光源配置、相机标定、PLC 安全逻辑、产线节拍验证、生产环境部署、持续运维或第三方设备故障处理。
4. 如将本项目用于企业、商业或生产环境，使用者必须自行完成技术评估、代码审查、网络安全评估、设备兼容性验证、视觉样本验证、误检/漏检测试、数据备份、故障恢复和现场验收，并自行承担由此产生的风险和责任。
5. **视觉检测结果不得未经验证直接作为产品放行、设备联锁或人员安全判断依据。** 本项目 V1.0 的 NG/REVIEW 设计用于生成质量事件和人工复核流程，不得替代 PLC 安全回路、急停、安全门、光栅或其他功能安全系统。
6. 在适用法律允许的最大范围内，作者及贡献者不对因使用、修改、分发本项目或无法使用本项目而产生的任何索赔、损害或其他责任承担责任；具体效力以适用法律为准。
7. 使用者应自行检查 OpenCV/OpenCvSharp、相机 SDK、驱动、HALCON 及其他第三方软件和数据的许可。HALCON 等商业软件的合法许可由使用者自行取得，本仓库不授予相关商业软件使用权。
8. 下载或使用本项目之前，请阅读并理解仓库根目录的 MIT `LICENSE` 及本说明。下载、复制、修改、分发或运行本项目，即表示你已知悉并同意遵守适用的许可条件；如不同意，请勿继续使用本项目。

**特别说明：** “学习与参考”是项目用途说明和风险提示，并非对 MIT 授权增加“仅限非商业”限制。MIT 允许商业及企业用途；如果项目作者希望禁止商业用途，就不应把项目标注为标准 MIT 开源项目。关于本项目代码的授权，以仓库 `LICENSE` 正文为准；第三方依赖以各自许可证为准。

---

<p align="center">
  喜欢这个项目？欢迎点个 ⭐ Star、Fork 一份，或把它分享给正在做 C# 上位机和工业软件的朋友。
</p>
