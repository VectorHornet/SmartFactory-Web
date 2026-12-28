# SmartFactory Web

<p align="center">
  <strong>面向中小制造企业的轻量数字化管理与设备集成平台</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10%20LTS-512BD4" alt=".NET 10 LTS">
  <img src="https://img.shields.io/badge/Vue-3-42B883" alt="Vue 3">
  <img src="https://img.shields.io/badge/Status-Developing-orange" alt="Developing">
</p>

<p align="center">
  <a href="#项目简介">项目简介</a> ·
  <a href="#为什么值得关注">为什么值得关注</a> ·
  <a href="#功能模块">功能模块</a> ·
  <a href="#系统架构">系统架构</a> ·
  <a href="#快速开始">快速开始</a> ·
  <a href="#与桌面客户端的关系">桌面客户端</a> ·
  <a href="#参与项目">参与项目</a>
</p>

> **喜欢这个项目？欢迎 Star、Fork、Watch，也欢迎提出建议和参与改进。**
> 如果你正在学习 C#/.NET、Vue、MES、工业软件或设备集成，希望这个项目能给你一些启发。

---

## 项目简介

**SmartFactory Web** 是 SmartFactory 项目的 Web 管理端与中心服务端，面向中小型离散制造企业，尝试用一套轻量、模块化的系统，把生产执行、设备数据、视觉质检结果和质量追溯连接起来。

很多中小工厂并不一定需要一开始就建设一套庞大、昂贵、复杂的 ERP/MES 平台。它们可能更需要先解决一些具体问题：

- 今天有哪些工单？生产进度到哪里了？
- 哪些设备正在运行、待机、故障或离线？
- 产品经过了哪些工序？由哪台设备、哪个工位处理？
- 视觉检测发现了什么问题？原图和检测结果还能不能查到？
- 不良品应该复核、返工还是报废？
- 生产达成率、良率和设备状态能否自动汇总？

SmartFactory 希望围绕这些实际问题，提供一个便于理解、学习、扩展和二次开发的参考实现。

**它不是完整 ERP，也不试图替代所有成熟工业软件。** V1.0 聚焦轻量 MES、设备状态采集、视觉质量结果接入、质量追溯和基础数据分析。

## 为什么值得关注

- **从业务到现场：** 不只管理工单，还考虑设备状态、视觉检测和质量履历。
- **Web 与桌面协作：** Web 负责业务管理和数据汇总，WPF 客户端负责本地视觉工作站及现场设备侧任务。
- **C# 全栈实践：** 使用 ASP.NET Core 构建 API 服务，并与 Vue 管理端协作。
- **接口优先、便于扩展：** 设备协议、客户端和视觉引擎通过接口适配，尽量避免业务代码绑定某个品牌设备或算法库。
- **适合学习和作品集展示：** 覆盖身份权限、业务建模、数据库、API、实时推送、设备集成和质量追溯等常见工程问题。

## 功能模块

> 下列内容是项目规划与设计范围。请以仓库实际代码、Issue、Milestone 和 Release 为准；尚未实现的功能不会因为出现在 README 中就代表已经交付。

| 模块 | 主要能力 | 说明 |
|---|---|---|
| 基础平台 | 登录、用户、角色、权限、审计日志 | 统一的用户与权限基础 |
| 主数据 | 工厂、车间、产线、工位、产品、工艺路线、缺陷代码 | 为生产业务提供基础资料 |
| MES Lite | 工单、派工、工位开工、生产报工、在制品 WIP | 记录生产任务和执行过程 |
| 设备管理 | 设备台账、设备状态、心跳、点位、告警事件 | 汇总设备侧数据，不替代 PLC 安全控制 |
| 视觉结果管理 | 视觉工位、检测配方、检测任务、检测结果和图像证据元数据 | 由桌面视觉工作站执行图像采集/算法处理，再回传结果 |
| 质量追溯 | 缺陷记录、人工复核、返工/报废处置、SN/批次追溯 | 把质量结果关联到工单和生产履历 |
| 数据看板 | 生产达成、良率、设备状态、视觉 NG 趋势 | 基础统计与可视化，指标以明细数据为准 |
| 系统集成 | REST API、SignalR、外部系统适配点 | 为后续 ERP/WMS/其他系统连接预留接口 |

### 页面概念图

**生产总览** — 快速了解生产计划、完成情况、设备状态和工单进度。
<img width="1600" height="900" alt="dashboard" src="https://github.com/user-attachments/assets/57f90f31-b00a-4a32-8352-c5bd22e1f358" />



**设备与集成监控** — 查看系统连接关系、设备在线情况、接口状态和事件记录。
<img width="1600" height="900" alt="equipment-integration" src="https://github.com/user-attachments/assets/0f7e3f2b-ad46-40d7-a7a8-7ffc18507482" />


> 图片为界面概念设计/原型参考，不代表当前代码版本的真实运行截图。

## 系统架构

SmartFactory 采用“Web 中心服务 + 现场客户端”的协作方式：

```text
                 ┌────────────────────────────┐
                 │       SmartFactory Web      │
                 │    Vue 3 管理端 / Dashboard │
                 └─────────────┬──────────────┘
                               │ HTTPS / REST API
                               │ SignalR 实时消息
                 ┌─────────────▼──────────────┐
                 │       ASP.NET Core API     │
                 │ MES / 设备 / QMS / 追溯 / BI│
                 └─────────────┬──────────────┘
                               │
                 ┌─────────────▼──────────────┐
                 │          SQL Server        │
                 │ 业务数据 / 检测元数据 / 日志 │
                 └─────────────▲──────────────┘
                               │ HTTPS / REST API
             ┌─────────────────┴─────────────────┐
             │                                   │
  ┌──────────┴───────────┐          ┌────────────┴───────────┐
  │ SmartFactory Client  │          │ SmartFactory Client    │
  │ WPF 视觉检测工作站    │          │ EdgeAgent 设备采集服务  │
  │ 相机 / OpenCV / 图像  │          │ Modbus TCP / 设备状态   │
  └──────────────────────┘          └────────────────────────┘
```

<img width="1600" height="980" alt="system-architecture" src="https://github.com/user-attachments/assets/869a18e1-2d2d-4aa0-a138-1f837622c965" />


### 技术栈

| 层级 | 技术 | 主要用途 |
|---|---|---|
| Web 前端 | Vue 3、TypeScript、Element Plus、ECharts | 管理页面、表格、看板和图表 |
| 后端服务 | C#、ASP.NET Core 10 LTS | 业务 API、身份权限、业务规则 |
| 数据访问 | EF Core 10；复杂查询按需使用 Dapper | ORM、数据访问和查询 |
| 数据库 | SQL Server | 工单、设备、质量和追溯数据 |
| 实时消息 | SignalR | 设备状态、告警和检测结果通知 |
| 日志与诊断 | Serilog、Health Checks | 运行日志、健康状态和故障定位 |
| 集成方式 | REST API、版本化 API 契约 | 与桌面客户端及外部系统通信 |

> 项目以 .NET 10 LTS 作为当前长期支持基线。依赖包请在实际开发时锁定兼容版本，并持续更新安全补丁。

## 与桌面客户端的关系

SmartFactory 拆分为两个独立 GitHub 仓库，分别维护、构建和发布：

| 仓库 | 职责 | 主要技术 |
|---|---|---|
| **SmartFactory-Web（本仓库）** | Vue Web 管理端 + ASP.NET Core 中心 API + 数据库与业务规则 | Vue 3、ASP.NET Core、EF Core、SQL Server、SignalR |
| [SmartFactory-Client](https://github.com/VectorHornet/SmartFactory-Client) | WPF 视觉工作站 + EdgeAgent 设备采集服务 | WPF、.NET Worker Service、OpenCV、Modbus TCP |

两个项目通过版本化 REST API 和 SignalR 连接：

1. Web/API 管理工单、产品、工艺路线、视觉配方、质量记录及追溯数据。
2. EdgeAgent 从现场设备采集允许读取的数据，并把遥测和事件上报到 API。
3. WPF VisionStation 在本地连接相机或读取测试图片，调用视觉引擎处理图像。
4. 视觉客户端将检测结果和图像文件元数据提交给 API。
5. Web 管理端展示检测记录、质量复核、生产履历和统计信息。

**接口约定：** Web/API 是业务数据的中心来源；客户端不直接操作业务数据库。客户端应使用 `/api/v1` 版本化接口，并遵循仓库 `docs/api/` 中的接口契约。两仓库发布时应同步维护 API 兼容版本。

## 适用范围与明确边界

SmartFactory V1.0 面向学习、技术交流、原型验证和作品集展示，重点是轻量生产执行与系统集成。

当前设计不包含完整 ERP、完整 WMS/WCS、AGV 集群调度、半导体 CIM/EAP、工业安全控制系统，也不承诺覆盖所有设备品牌和生产工艺。真实工厂部署需要根据现场网络、设备协议、节拍、工艺、数据安全和运维条件进行评估、改造、测试与验收。

## 快速开始

### 环境准备

- .NET 10 SDK
- Node.js LTS 与 npm
- SQL Server（本地实例或开发数据库）
- Git
- 可选：Docker，用于本地开发辅助服务

### 获取代码

```bash
git clone https://github.com/VectorHornet/SmartFactory-Web.git
cd SmartFactory-Web
```

### 启动后端 API

```bash
dotnet restore
dotnet build
```

配置数据库连接字符串和 JWT 等开发配置后，再按项目实际目录执行数据库迁移与启动。例如：

```bash
dotnet ef database update --project src/SmartFactory.Infrastructure --startup-project src/SmartFactory.Api
dotnet run --project src/SmartFactory.Api
```

### 启动 Web 前端

```bash
cd web/SmartFactory.Web
npm ci
npm run dev
```

> 上述命令以 PRD 建议目录为基础。若当前 Release 的实际目录或脚本有所不同，请以仓库实际提供的开发说明、`package.json` 和 Release 发布说明为准。不要将真实生产数据库密码、JWT 密钥或设备凭据提交到 Git。

## 配置说明

建议通过 `appsettings.Development.json`、环境变量或本地 Secret 管理工具设置：

- SQL Server 连接字符串
- JWT 签名密钥与过期时间
- 图像文件存储根目录
- 客户端 API 访问策略
- 日志级别与保留策略
- SignalR/实时消息配置

请提交 `appsettings.example.json` 等不含敏感信息的示例配置；真实密钥和生产环境配置不得入库。

## 开发路线图

- [ ] 基础平台：认证、用户、角色、审计日志
- [ ] 主数据：组织、产品、工艺路线、缺陷代码
- [ ] MES Lite：工单、派工、开工、报工、WIP
- [ ] 设备管理：设备台账、模拟数据、Modbus 遥测、告警
- [ ] 视觉结果管理：配方、检测记录、图像元数据
- [ ] QMS：质量复核、缺陷处置、SN/批次追溯
- [ ] BI：生产达成、良率、设备和视觉统计
- [ ] API 文档、自动化测试、部署脚本与演示数据

> 发布时请按实际完成情况更新此清单，不要把规划功能标记为已完成。

## 项目结构（建议）

```text
SmartFactory-Web/
├─ src/
│  ├─ SmartFactory.Api/             # ASP.NET Core API
│  ├─ SmartFactory.Domain/          # 领域实体与业务规则
│  ├─ SmartFactory.Application/     # 用例、DTO、接口与验证
│  ├─ SmartFactory.Infrastructure/ # EF Core、数据库、文件存储、适配器
│  └─ SmartFactory.Contracts/       # API/事件契约
├─ web/
│  └─ SmartFactory.Web/             # Vue 3 前端
├─ tests/
│  ├─ SmartFactory.UnitTests/
│  └─ SmartFactory.IntegrationTests/
├─ docs/
│  ├─ api/
│  ├─ images/
│  └─ 开发指南.md
├─ deploy/
└─ LICENSE
```

## 参与项目

欢迎通过以下方式参与：

- **Star：** 如果项目对你有帮助，请点亮 Star，让更多开发者发现它。
- **Fork：** 欢迎 Fork 后学习、实验、扩展或提交改进。
- **Issue：** 欢迎提交 Bug、功能建议、部署问题和文档改进。
- **Pull Request：** 欢迎提交清晰、可复现、经过基本测试的改动。

提交代码前建议：

1. 先搜索是否已有相关 Issue，避免重复讨论。
2. 新功能先说明使用场景、解决的问题和兼容性影响。
3. 不提交密码、Token、真实工厂数据、客户信息或未经授权的图片。
4. 尽可能补充测试、截图或复现步骤。
5. 涉及 API 的改动，请同步更新接口文档，并确认桌面客户端兼容性。

## 相关项目

- **SmartFactory-Client：** [桌面客户端仓库](https://github.com/VectorHornet/SmartFactory-Client)
- **SmartFactory PRD 与 UI 设计：** 见本仓库 `docs/`（如已提交）

## 许可证

本仓库采用 **MIT License**。请阅读仓库根目录的 [`LICENSE`](LICENSE) 文件。

MIT 是宽松型开源许可证，允许在满足许可证条件的前提下使用、复制、修改、合并、发布、分发、再许可和销售本软件。使用或分发时，必须保留原版权声明和许可声明。第三方依赖、SDK、字体、图片及其他资源可能适用各自的许可证，不能仅因本仓库采用 MIT 就认为它们也采用 MIT。

## 重要提醒与免责声明

1. 本项目的开发目的主要是**学习、研究、技术交流、原型验证和参考**，不构成面向任何特定企业、生产线或设备的交付承诺，也不构成安全、质量、性能、合规或适用性保证。
2. 本项目按 **“AS IS”（按现状）** 提供，不提供任何明示或默示担保，包括但不限于适销性、特定用途适用性和不侵权担保。
3. 作者不提供生产环境 SLA、现场实施、持续维护、数据恢复、设备兼容性保证或安全认证。使用者应自行完成代码审查、漏洞扫描、权限配置、备份恢复、压力测试、兼容性测试和上线验收。
4. 如将本项目用于企业、商业或生产环境，使用者必须自行评估并承担由此产生的风险和责任，包括但不限于生产中断、数据丢失、设备异常、质量事故、经济损失、网络安全、数据保护、知识产权、行业监管及工业安全责任。**不得将本项目作为 PLC 安全控制、急停、安全门、人员保护或其他安全联锁系统的替代品。**
5. 在适用法律允许的最大范围内，作者及贡献者不对因使用、修改、分发本项目或无法使用本项目而产生的任何索赔、损害或其他责任承担责任；具体效力以适用法律为准。
6. 使用者应自行检查所使用的第三方库、工业相机 SDK、驱动、视觉软件及样例数据的许可和授权。HALCON 等商业软件需要使用者自行取得合法许可，本仓库不因接口预留而授予相关商业软件使用权。
7. 下载或使用本项目之前，请阅读并理解仓库根目录的 MIT `LICENSE` 及本说明。下载、复制、修改、分发或运行本项目，即表示你已知悉并同意遵守适用的许可条件；如不同意，请勿继续使用本项目。

**特别说明：** 上述“学习与参考”是项目用途说明和风险提示，不是对 MIT 许可范围增加的“仅限非商业”限制。MIT 允许商业及企业用途；如果项目作者希望禁止商业使用，就不应继续将该项目标注为标准 MIT 开源项目。关于 MIT 的具体权利和条件，以仓库 `LICENSE` 正文为准；第三方组件以其各自许可为准。

---

<p align="center">
  如果 SmartFactory 对你有帮助，欢迎点个 ⭐ Star，Fork 一份，或分享给正在做工业软件的朋友。
</p>
