using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TangyuanBackend.Infra.Migrations.Postgres;

/// <inheritdoc />
public partial class _20261231023946_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

        migrationBuilder.CreateTable(
            name: "categories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Name_Value = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "settings",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "text", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_settings", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                Role = table.Column<int>(type: "integer", nullable: false),
                AvatarGuid = table.Column<Guid>(type: "uuid", nullable: true),
                PhoneNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                IsoRegionName = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                Bio = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                MailAddress_Value = table.Column<string>(type: "text", nullable: false),
                Nickname_Value = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "follows",
            columns: table => new
            {
                FollowerId = table.Column<long>(type: "bigint", nullable: false),
                FolloweeId = table.Column<long>(type: "bigint", nullable: false),
                FollowedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_follows", x => new { x.FollowerId, x.FolloweeId });
                table.ForeignKey(
                    name: "FK_follows_users_FolloweeId",
                    column: x => x.FolloweeId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_follows_users_FollowerId",
                    column: x => x.FollowerId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "images",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Guid = table.Column<Guid>(type: "uuid", nullable: false),
                Extension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                ContentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                Sha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                UploaderId = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_images", x => x.Id);
                table.ForeignKey(
                    name: "FK_images_users_UploaderId",
                    column: x => x.UploaderId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "notifications",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<int>(type: "integer", nullable: false),
                TargetUserId = table.Column<long>(type: "bigint", nullable: false),
                ActorUserId = table.Column<long>(type: "bigint", nullable: true),
                SourceType = table.Column<int>(type: "integer", nullable: false),
                SourceId = table.Column<long>(type: "bigint", nullable: false),
                IsRead = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_notifications_users_ActorUserId",
                    column: x => x.ActorUserId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_notifications_users_TargetUserId",
                    column: x => x.TargetUserId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "posts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuthorId = table.Column<long>(type: "bigint", nullable: false),
                CategoryId = table.Column<long>(type: "bigint", nullable: false),
                SectionId = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Image1Guid = table.Column<Guid>(type: "uuid", nullable: true),
                Image2Guid = table.Column<Guid>(type: "uuid", nullable: true),
                Image3Guid = table.Column<Guid>(type: "uuid", nullable: true),
                IsVisible = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_posts", x => x.Id);
                table.ForeignKey(
                    name: "FK_posts_categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_posts_users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "comments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PostId = table.Column<long>(type: "bigint", nullable: false),
                AuthorId = table.Column<long>(type: "bigint", nullable: false),
                ParentCommentId = table.Column<long>(type: "bigint", nullable: true),
                Content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                ImageGuid = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_comments", x => x.Id);
                table.ForeignKey(
                    name: "FK_comments_comments_ParentCommentId",
                    column: x => x.ParentCommentId,
                    principalTable: "comments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_comments_posts_PostId",
                    column: x => x.PostId,
                    principalTable: "posts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_comments_users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_categories_Name_Value",
            table: "categories",
            column: "Name_Value",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_comments_AuthorId",
            table: "comments",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_comments_Content",
            table: "comments",
            column: "Content")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_comments_ParentCommentId_CreatedAt",
            table: "comments",
            columns: new[] { "ParentCommentId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_comments_PostId_CreatedAt",
            table: "comments",
            columns: new[] { "PostId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_follows_FolloweeId_FollowedAt",
            table: "follows",
            columns: new[] { "FolloweeId", "FollowedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_images_Guid",
            table: "images",
            column: "Guid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_images_Sha256",
            table: "images",
            column: "Sha256",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_images_UploaderId",
            table: "images",
            column: "UploaderId");

        migrationBuilder.CreateIndex(
            name: "IX_notifications_ActorUserId",
            table: "notifications",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_notifications_TargetUserId_IsRead_CreatedAt",
            table: "notifications",
            columns: new[] { "TargetUserId", "IsRead", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_posts_AuthorId_CreatedAt",
            table: "posts",
            columns: new[] { "AuthorId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_posts_CategoryId_IsVisible_CreatedAt",
            table: "posts",
            columns: new[] { "CategoryId", "IsVisible", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_posts_Content",
            table: "posts",
            column: "Content")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_posts_SectionId_IsVisible_CreatedAt",
            table: "posts",
            columns: new[] { "SectionId", "IsVisible", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_users_MailAddress_Value",
            table: "users",
            column: "MailAddress_Value",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_users_Nickname_Value",
            table: "users",
            column: "Nickname_Value")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "comments");

        migrationBuilder.DropTable(
            name: "follows");

        migrationBuilder.DropTable(
            name: "images");

        migrationBuilder.DropTable(
            name: "notifications");

        migrationBuilder.DropTable(
            name: "settings");

        migrationBuilder.DropTable(
            name: "posts");

        migrationBuilder.DropTable(
            name: "categories");

        migrationBuilder.DropTable(
            name: "users");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
    }
}
