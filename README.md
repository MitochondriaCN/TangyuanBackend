# TangyuanBackend

糖原社区重构后端 API，基于 ASP.NET Core (.NET 11) + EF Core，采用 `Controller → Service → DbContext` 清晰分层，原生适配本地开发、传统容器与 Serverless 平台部署。

## 核心特性

- **清晰分层与结果模式**：控制器零数据库直连，业务逻辑由 Service 封装并通过强类型 Result/Status 返回标准 RFC 7807 `ProblemDetails`。
- **安全与权限隔离**：邮箱 + 密码认证（可选手机号/地区代码），`PasswordHasher` 加盐哈希，无状态 JWT Bearer，所有写操作从 JWT 派生身份（`ICurrentUser`），区分 `User` / `Moderator` / `Admin` 角色。
- **原子帖子与分页全覆盖**：合并原 `PostMetadata`/`PostBody` 为单一 `Post` 实体；所有列表与检索接口统一使用 `PageRequest` + `PagedResponse<T>` 分页。
- **PhiloTaxis 循秩推荐**：按周时间窗口随机抽样并排除已读，支持可选的领域均衡采样（`categoryBalanced`）。
- **全文/模糊搜索**：PostgreSQL 生产环境使用 `pg_trgm` GIN 索引 + `ILike` 相似度排序，SQLite 开发环境无缝回退。
- **图片魔数校验与双存储**：按文件魔数校验 JPEG/PNG/GIF/WebP，SHA-256 去重与每日上传配额；Development 默认本地磁盘，Production / Serverless 零改动切换至 Cloudflare R2 / S3。
- **Serverless 就绪**：支持 `PORT` 环境变量自动绑定、`ForwardedHeaders`、可关闭启动自动迁移并提供 `--migrate` 独立迁移模式。

## 快速开始（本地开发）

需要安装 `.NET 11` SDK（版本见 `global.json`）。

```bash
dotnet restore
dotnet build --nologo
dotnet run --project TangyuanBackend --launch-profile http
```

默认监听 `http://localhost:5254`，开发环境自动使用 SQLite（`tangyuan.db`）和本地图片存储（`TangyuanBackend/storage/images`）。

- OpenAPI 文档：`/openapi/v1.json`、`/openapi/v1-3.1.json`
- Scalar 交互式 API 文档：`/scalar/v1`

## API 接口一览

受保护接口在请求头携带：`Authorization: Bearer <token>`。

| 模块 | 方法 | 路径 | 鉴权 | 说明 |
|---|---|---|---|---|
| **Health** | GET | `/health/check` | 匿名 | 健康检查（返回服务器 UTC 时间） |
| **Auth** | POST | `/auth/register` | 匿名 | 邮箱密码注册（可选昵称、头像、手机号、地区），返回 JWT 与资料 |
| | POST | `/auth/login` | 匿名 | 邮箱密码登录，返回 JWT 与资料 |
| | GET | `/auth/capabilities` | JWT | 查询当前用户的管理策略能力 |
| **User** | GET | `/user/{id}` | 匿名 | 获取用户公开信息（不含邮箱/手机号） |
| | GET | `/user/me` | JWT | 获取当前登录用户完整资料 |
| | PUT | `/user/me` | JWT | 更新当前用户资料 |
| | PUT | `/user/me/password` | JWT | 修改当前用户密码 |
| | DELETE | `/user/me` | JWT | 注销当前账号 |
| | DELETE | `/user/any/{id}` | Admin | 管理员删除指定用户 |
| **Category** | GET | `/category/{id}` | 匿名 | 获取单个领域信息 |
| | GET | `/category/list` | 匿名 | 分页获取全部领域 |
| | GET | `/category/{id}/stats` | 匿名 | 获取领域总帖数、24 小时帖数与 7 天帖数 |
| | POST | `/category/create` | Admin | 创建领域 |
| | PUT | `/category/{id}` | Admin | 更新领域 |
| | DELETE | `/category/{id}` | Admin | 删除空领域 |
| **Post** | GET | `/post/{id}` | 匿名 | 获取帖子完整内容 |
| | GET | `/post/notice/latest` | 匿名 | 获取最新公告（`sectionId = 0`） |
| | GET | `/post/random?count=10` | 匿名 | 随机获取帖子（优先近 7 天） |
| | GET | `/post/category/{categoryId}` | 匿名 | 分页获取某领域帖子 |
| | GET | `/post/user/{userId}` | 匿名 | 分页获取某用户帖子 |
| | POST | `/post/create` | JWT | 原子发帖（公告板块限 Moderator/Admin） |
| | DELETE | `/post/{id}` | JWT | 删除自己发布的帖子 |
| | DELETE | `/post/any/{id}` | Moderator | 版主/管理员删除任意帖子 |
| **PhiloTaxis** | POST | `/philotaxis/recommend` | 匿名 | 循秩推荐算法（按周滑窗、支持排除列表与领域均衡） |
| | GET | `/philotaxis/week/{weeksAgo}` | 匿名 | 随机获取指定周偏移内的帖子 |
| **Comment** | GET | `/comment/{id}` | 匿名 | 获取单条评论 |
| | GET | `/comment/post/{postId}` | 匿名 | 分页获取帖子评论（支持 `topLevelOnly`） |
| | GET | `/comment/{parentCommentId}/replies` | 匿名 | 分页获取某评论的子回复 |
| | POST | `/comment/create` | JWT | 发表评论或回复（自动生成去重通知） |
| | DELETE | `/comment/{id}` | JWT | 删除自己的评论及其子回复 |
| | DELETE | `/comment/any/{id}` | Moderator | 版主/管理员删除任意评论 |
| **Social** | GET | `/social/following/{userId}` | 匿名 | 分页获取用户的关注列表 |
| | GET | `/social/followers/{userId}` | 匿名 | 分页获取用户的粉丝列表 |
| | GET | `/social/stats/{userId}` | 匿名 | 获取关注数、粉丝数及当前用户是否已关注 |
| | POST | `/social/follow/{targetUserId}` | JWT | 关注用户（并发送关注通知） |
| | DELETE | `/social/follow/{targetUserId}` | JWT | 取消关注 |
| **Notification** | GET | `/notification/list` | JWT | 分页获取当前用户通知（支持 `unreadOnly=true`） |
| | GET | `/notification/unread-count` | JWT | 获取当前用户未读通知数 |
| | POST | `/notification/{id}/read` | JWT | 标记单条通知为已读（校验归属） |
| | POST | `/notification/read-all` | JWT | 一键全部标记为已读 |
| **Search** | GET | `/search/posts?keyword=...` | 匿名 | 分页搜索帖子正文 |
| | GET | `/search/users?keyword=...` | 匿名 | 分页搜索用户昵称（返回公开资料） |
| | GET | `/search/comments?keyword=...` | 匿名 | 分页搜索评论内容 |
| **Image** | POST | `/image/upload` | JWT | 上传图片（`multipart/form-data`，魔数校验 + SHA-256 去重） |
| | GET | `/image/{guid}` | 匿名 | 获取图片内容（本地流式返回 / R2 重定向） |
| | GET | `/image/{guid}/metadata` | 匿名 | 获取图片元数据 |
| | GET | `/image/{guid}/url` | 匿名 | 获取图片访问 URL（R2 返回预签名或公共 CDN 地址） |
| | DELETE | `/image/{guid}` | JWT | 删除自己上传的图片 |
| | DELETE | `/image/any/{guid}` | Moderator | 版主/管理员删除任意图片 |
| **Settings** | GET | `/settings/{key}` | Admin | 读取动态系统配置（如 `ImageUpload`） |
| | PUT | `/settings/{key}` | Admin | 更新动态系统配置 |

## 生产与 Serverless 环境变量

在 Serverless（Cloud Run、Fly.io、Railway、Azure Container Apps 等）或容器环境中推荐配置如下环境变量：

```env
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=Host=...;Port=5432;Database=tangyuan;Username=...;Password=...;SSL Mode=Require
Jwt__Issuer=TangyuanBackend
Jwt__Audience=Tangyuan.Client
Jwt__Secret=<至少 32 字节的随机密钥>
Jwt__AccessTokenMinutes=1440

# 生产/Serverless 强烈推荐接入 Cloudflare R2 或任意 S3 兼容对象存储
ImageStorage__Provider=R2
ImageStorage__ServiceUrl=https://<account-id>.r2.cloudflarestorage.com
ImageStorage__BucketName=tangyuan-images
ImageStorage__AccessKeyId=<access-key-id>
ImageStorage__SecretAccessKey=<secret-access-key>
# 可选：若绑定了自定义 CDN 公共域名，则直接返回公共 URL 而非临时预签名 URL
ImageStorage__PublicBaseUrl=https://img.example.com

# Serverless 多实例部署建议关闭冷启动自动迁移，改由发布 Job 执行 `dotnet TangyuanBackend.dll --migrate`
Database__AutoMigrateOnStartup=false
HttpsRedirection__Enabled=false
Cors__AllowedOrigins=https://your-frontend.example.com
```
