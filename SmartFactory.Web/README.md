# SmartFactory.Web

Vue 3 / TypeScript / Element Plus / ECharts 管理端。产品范围以根目录 PRD 为准，API实现契约见 `docs/implementation-contract.md`、`docs/business-contracts.md`。

## 本地开发

```powershell
cd D:\project\factory\smartfactory_package\web\SmartFactory.Web
npm ci
npm run dev
```

打开 <http://127.0.0.1:5173>。要求 Node.js `^20.11.0 || >=22.0.0`；验证环境为 Node20.11.1 / npm10.2.4。Vite严格使用5173端口，`/api`、`/health`、`/hubs` 代理到 `http://localhost:5180`。先按根目录说明初始化SQL Server2022并启动API。账号与随机密码由初始化脚本生成，不写入前端源码。

## 验证与生产构建

```powershell
npm run typecheck
npm run format:check
npm run build
npm audit --audit-level=low
```

生产由 API 托管 `dist/`，保持同源API、健康检查和SignalR路径。`npm run preview` 仅检查静态构建，不提供开发代理；不应将 preview 作为完整业务部署。

## 页面与边界

- 登录、会话恢复、退出；JWT保存在当前标签页的sessionStorage。权限菜单遵循用户permissions，服务端再次授权。
- 基础主数据、组织树、产品/工序/缺陷、工艺版本发布；系统用户、角色、审计。
- 工单创建/CSV整批导入、发布/暂停/恢复/完成/取消、工位派工、SN/批次开工、报工与WIP。
- 设备只读点位、端序、缩放、状态映射、连接测试、心跳/告警、采集趋势。
- 视觉工位、来源、配方参数与矩形ROI、不可变发布版本、检测历史与受授权图像证据；实际采集与OpenCV检测在WPF工作站执行。
- 人工检验、缺陷、质量复核/授权放行、处置历史、SN/批次履历。
- 数据库明细计算的BI趋势与质量分组，时间范围、更新时间、模拟来源提示；OEE缺数据明确显示“数据不足”。

普通列表使用服务端分页、搜索、筛选与允许列排序。SignalR只通知重拉，当前页保留；连接失败重试并可手动刷新。每个写请求带稳定幂等键，网络重试不换键；服务端使用version并发保护。错误保留message/TraceId和字段details。

遵循1440×900、1280×800桌面布局；表格内部横向滚动，业务状态用文字和颜色共同表达。详情弹窗/抽屉不改变业务历史。原图/标注图通过带Bearer的同源接口读取Blob，切换/退出时释放Object URL；文件缺失明确提示。

代码按页面懒加载；Element Plus组件与样式显式按需导入，ECharts只引入折线/柱状/饼图、图例、提示、网格与Canvas renderer。全部直接依赖固定版本，传递依赖在package-lock锁定。
