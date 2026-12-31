# AGENTS.md

## 项目概览

TangyuanBackend 是糖原社区重构后的后端 API：ASP.NET Core Web API + EF Core，沿用 `CsuPlusPlus` 的工程审美——Controller → Service → DbContext 分层、DTO 出参、结果模式、邮箱密码登录与 JWT Bearer 认证，并面向 Serverless（无状态、支持 `PORT` 与 `ForwardedHeaders`、R2/S3 对象存储、可配置启动迁移）设计。

## 技术栈

- SDK：.NET 11（`global.json` 固定 `11.0.100-preview.7.*`，允许预览版），目标框架 `net11.0`。
- Web：ASP.NET Core Controller、OpenAPI（`Microsoft.AspNetCore.OpenApi`，支持 `v1` 与 `v1-3.1`），开发环境使用 Scalar UI。
- 数据：EF Core 11 RC。Development 用 SQLite，非 Development（含 Production）用 Npgsql/PostgreSQL（含 `pg_trgm` GIN 搜索索引）。
- 认证：JWT Bearer（`Microsoft.AspNetCore.Authentication.JwtBearer`）+ ASP.NET Core `PasswordHasher<User>`。
- 图片存储：抽象 `IImageStorage`，支持 `Local`（Development 默认本地磁盘）与 `R2`/`S3`（Serverless / 生产推荐）。
- 版本以 `TangyuanBackend/TangyuanBackend.csproj` 为准，升级时保持所有 EF Core 包版本一致。

## 目录结构

```text
TangyuanBackend/
├── Controllers/            # <Area>Controller.cs，仅做参数接收、结果映射、HTTP 状态码
├── Services/<Area>/        # I<Area>Service.cs + <Area>Service.cs + 结果 record/enum
├── Dtos/<Area>/            # 请求/响应 record，DataAnnotations 中文校验
├── Models/                 # EF 实体（[Table]、[Index]）与 ValueObjects/ 值对象
├── Authorization/          # Policies 常量、ICurrentUser、ClaimsPrincipalExtensions
├── Options/                # JwtOptions、CorsOptions、ImageStorageOptions
├── Settings/               # 运行时可调配置键与默认配置 record
├── Infra/                  # AppDbContext、AppDbContextFactory、Migrations/Postgres
└── Program.cs              # DI 注册、Serverless 适配、JWT、数据库初始化、中间件
```

## 架构与代码规范

### 分层

- Controller 不直接访问 `AppDbContext`，只依赖 `I<Area>Service`（和必要的 `ICurrentUser`）。
- Service 通过主构造函数注入 `AppDbContext`；只读查询统一加 `AsNoTracking()`。
- 写操作和鉴权一律通过 `ICurrentUser` 读取 JWT 身份，绝不信任请求体传入的 `userId`/`sourceUserId`。
- 所有写操作调用 `SaveChangesAsync(cancellationToken)`，并在当前 HTTP 请求生命周期内完成（避免 Serverless 冻结后台火忘任务）；异步方法以 `Async` 结尾并透传 `CancellationToken`。
- 接口与实现位于同一 `Services/<Area>` 目录；在 `Program.cs` 中以 `AddScoped<I<Area>Service, <Area>Service>()` 注册。

### 结果模式

- Service 返回 `record XxxResult(XxxStatus Status, ...)` 与对应 `enum`，不使用异常表达业务失败。
- Controller 用 `switch` 映射结果：成功返回 `Created(uri: null as Uri, value: ...)` 或 `Ok(...)`，业务失败返回 `Problem(statusCode:, title: "中文提示。")`，未知状态 `throw new InvalidOperationException("未知结果。")`。
- 典型状态码：重名/重复 409、不存在 404、无权限 403、参数无效 400、未认证 401、限流/配额超限 429、格式不支持 415、文件过大 413。

### 分页与查询

- 所有列表与搜索接口统一使用 `Dtos/Common/PageRequest` 与 `Dtos/Common/PagedResponse<T>`。
- 搜索在 PostgreSQL 下使用 `EF.Functions.ILike` + `pg_trgm`（`TrigramsAreSimilar` / `TrigramsSimilarity`），在 SQLite 下回退为大小写不敏感 `Contains`。

### 模型与校验

- 实体使用 `required` 属性、`[Table("snake_case_plural")]`，唯一约束与复合索引写在 `[Index(...)]`。
- 值对象（`MailAddress`、`Nickname`、`NonEmptyName`）在构造函数中校验，作为 EF `[ComplexType]` 使用。
- 请求 DTO 用 `record` + `init` + DataAnnotations 中文提示；响应 DTO 放在 `Dtos/<Area>/`，绝不直接返回实体或泄露密码/邮箱等私密字段。

### 代码风格

- 文件作用域命名空间、一个公共类型一个文件（配对 Result/Status 或 Entity/Enum 除外）、4 空格缩进、nullable 与 implicit usings 已启用。
- 新代码不加解释性注释；仅在必要处保留结构性分段注释。

## 常用命令

均在仓库根目录执行：

```bash
dotnet restore
dotnet build --nologo
dotnet run --project TangyuanBackend --launch-profile http   # http://localhost:5254
```

- OpenAPI：`/openapi/v1.json`、`/openapi/v1-3.1.json`；Development 下访问 `/scalar/v1`。
- 独立迁移命令（适合 Serverless 部署前执行）：
  ```bash
  dotnet TangyuanBackend.dll --migrate
  ```

## 数据库与迁移

| 环境           | 数据库                                | 启动行为                                                          |
|----------------|---------------------------------------|-------------------------------------------------------------------|
| Development    | SQLite（`Data Source=tangyuan.db`）   | `EnsureCreatedAsync()`，不应用迁移                                |
| 非 Development | PostgreSQL                            | `Database:AutoMigrateOnStartup=true` 时 `MigrateAsync()`，否则跳过 |

生成 PostgreSQL 迁移（工具版本须与 `TangyuanBackend.csproj` 的 EF Core 版本一致）：

```bash
dotnet tool install --global dotnet-ef --version 11.0.0-rc.2.26504.105
dotnet ef migrations add <ChangeName> --project TangyuanBackend \
  --output-dir Infra/Migrations/Postgres -- --environment Production
dotnet ef migrations has-pending-model-changes --project TangyuanBackend -- --environment Production
```

- 必须带 `-- --environment Production`，确保 `Infra/AppDbContextFactory` 使用 Npgsql。
- 一起提交迁移 `.cs`、`.Designer.cs` 与更新后的 `AppDbContextModelSnapshot.cs`。
- 已应用到生产的历史迁移不要删除或改写，用新迁移表达变更。

## Serverless 兼容性规范

- **端口绑定**：自动识别平台注入的 `PORT` 环境变量（当未显式指定 `ASPNETCORE_URLS` / `ASPNETCORE_HTTP_PORTS` 时监听 `0.0.0.0:$PORT`）。
- **反向代理与 TLS**：启用 `UseForwardedHeaders()`（信任 `X-Forwarded-For` / `X-Forwarded-Proto`）；生产默认 `HttpsRedirection:Enabled=false`，由边缘代理终止 TLS。
- **冷启动迁移**：在多实例 Serverless 环境中建议设 `Database__AutoMigrateOnStartup=false`，在发布流水线或独立 Job 中运行 `dotnet TangyuanBackend.dll --migrate`。
- **无本地状态**：生产环境设置 `ImageStorage__Provider=R2` 接入 Cloudflare R2 / S3；JWT 完全无状态。
