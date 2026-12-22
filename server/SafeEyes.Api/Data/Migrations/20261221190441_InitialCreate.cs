using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SafeEyes.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ParentAccount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    PinHash = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    FailedLoginCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LockoutUntil = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentAccount", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ChildProfile",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ParentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    BirthYear = table.Column<short>(type: "smallint", nullable: false),
                    WeekdayLimitMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 60),
                    WeekendLimitMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 90),
                    BreakIntervalMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 20),
                    DistanceThresholdCm = table.Column<int>(type: "int", nullable: false, defaultValue: 30),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildProfile", x => x.Id);
                    table.CheckConstraint("CK_ChildProfile_BreakInterval", "`BreakIntervalMinutes` BETWEEN 10 AND 40");
                    table.CheckConstraint("CK_ChildProfile_DistanceThreshold", "`DistanceThresholdCm` BETWEEN 25 AND 45");
                    table.CheckConstraint("CK_ChildProfile_WeekdayLimit", "`WeekdayLimitMinutes` BETWEEN 15 AND 240");
                    table.CheckConstraint("CK_ChildProfile_WeekendLimit", "`WeekendLimitMinutes` BETWEEN 15 AND 240");
                    table.ForeignKey(
                        name: "FK_ChildProfile_ParentAccount_ParentId",
                        column: x => x.ParentId,
                        principalTable: "ParentAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ParentDevice",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ParentId = table.Column<int>(type: "int", nullable: false),
                    FcmToken = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentDevice", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParentDevice_ParentAccount_ParentId",
                        column: x => x.ParentId,
                        principalTable: "ParentAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "AllowedVideo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ChildId = table.Column<int>(type: "int", nullable: false),
                    YoutubeVideoId = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ChannelTitle = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ThumbnailUrl = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    UnplayableAt = table.Column<DateTime>(type: "datetime", nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AllowedVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AllowedVideo_ChildProfile_ChildId",
                        column: x => x.ChildId,
                        principalTable: "ChildProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Device",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ChildId = table.Column<int>(type: "int", nullable: false),
                    DeviceName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Device", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Device_ChildProfile_ChildId",
                        column: x => x.ChildId,
                        principalTable: "ChildProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PairingCode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ChildId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "char(6)", fixedLength: true, maxLength: 6, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PairingCode", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PairingCode_ChildProfile_ChildId",
                        column: x => x.ChildId,
                        principalTable: "ChildProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "TimeExtension",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ChildId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeExtension", x => x.Id);
                    table.CheckConstraint("CK_TimeExtension_Minutes", "`Minutes` IN (15, 30, 60)");
                    table.ForeignKey(
                        name: "FK_TimeExtension_ChildProfile_ChildId",
                        column: x => x.ChildId,
                        principalTable: "ChildProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "WatchSession",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ClientSessionId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ChildId = table.Column<int>(type: "int", nullable: false),
                    DeviceId = table.Column<int>(type: "int", nullable: true),
                    AllowedVideoId = table.Column<int>(type: "int", nullable: false),
                    StartAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    EndAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    WatchedSeconds = table.Column<int>(type: "int", nullable: false),
                    AvgDistanceCm = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WatchSession", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WatchSession_AllowedVideo_AllowedVideoId",
                        column: x => x.AllowedVideoId,
                        principalTable: "AllowedVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WatchSession_ChildProfile_ChildId",
                        column: x => x.ChildId,
                        principalTable: "ChildProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WatchSession_Device_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Device",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "AlertEvent",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    DistanceCm = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    DurationSeconds = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertEvent_WatchSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "WatchSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_AlertEvent_SessionId_OccurredAt",
                table: "AlertEvent",
                columns: new[] { "SessionId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AllowedVideo_ChildId_YoutubeVideoId",
                table: "AllowedVideo",
                columns: new[] { "ChildId", "YoutubeVideoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildProfile_ParentId",
                table: "ChildProfile",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Device_ChildId",
                table: "Device",
                column: "ChildId");

            migrationBuilder.CreateIndex(
                name: "IX_PairingCode_ChildId",
                table: "PairingCode",
                column: "ChildId");

            migrationBuilder.CreateIndex(
                name: "IX_PairingCode_Code",
                table: "PairingCode",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_ParentAccount_Email",
                table: "ParentAccount",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentDevice_FcmToken",
                table: "ParentDevice",
                column: "FcmToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentDevice_ParentId",
                table: "ParentDevice",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_TimeExtension_ChildId_Date",
                table: "TimeExtension",
                columns: new[] { "ChildId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_WatchSession_AllowedVideoId",
                table: "WatchSession",
                column: "AllowedVideoId");

            migrationBuilder.CreateIndex(
                name: "IX_WatchSession_ChildId_StartAt",
                table: "WatchSession",
                columns: new[] { "ChildId", "StartAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WatchSession_ClientSessionId",
                table: "WatchSession",
                column: "ClientSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WatchSession_DeviceId",
                table: "WatchSession",
                column: "DeviceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertEvent");

            migrationBuilder.DropTable(
                name: "PairingCode");

            migrationBuilder.DropTable(
                name: "ParentDevice");

            migrationBuilder.DropTable(
                name: "TimeExtension");

            migrationBuilder.DropTable(
                name: "WatchSession");

            migrationBuilder.DropTable(
                name: "AllowedVideo");

            migrationBuilder.DropTable(
                name: "Device");

            migrationBuilder.DropTable(
                name: "ChildProfile");

            migrationBuilder.DropTable(
                name: "ParentAccount");
        }
    }
}
