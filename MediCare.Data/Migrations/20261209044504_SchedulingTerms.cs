using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DepiProject.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EndUtc",
                table: "Appointments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartUtc",
                table: "Appointments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppointmentType",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentType", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClinicSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    GridMinutes = table.Column<int>(type: "int", nullable: false),
                    NoticeHours = table.Column<int>(type: "int", nullable: false),
                    HorizonDays = table.Column<int>(type: "int", nullable: false),
                    CancellationHours = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicSettings", x => x.Id);
                    table.CheckConstraint("CK_ClinicSettings_Policy", "[Id]=1 AND [GridMinutes] BETWEEN 1 AND 60 AND [NoticeHours] BETWEEN 0 AND 720 AND [HorizonDays] BETWEEN 1 AND 365 AND [CancellationHours]>=0 AND LEN([Currency])=3");
                });

            migrationBuilder.CreateTable(
                name: "DoctorBreaks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DoctorId = table.Column<int>(type: "int", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorBreaks", x => x.Id);
                    table.CheckConstraint("CK_DoctorBreaks_Interval", "[DayOfWeek] BETWEEN 0 AND 6 AND [StartTime]<[EndTime]");
                    table.ForeignKey(
                        name: "FK_DoctorBreaks_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "DoctorId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DoctorOfferings",
                columns: table => new
                {
                    DoctorId = table.Column<int>(type: "int", nullable: false),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Fee = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorOfferings", x => new { x.DoctorId, x.TypeId });
                    table.CheckConstraint("CK_DoctorOfferings_Terms", "[DurationMinutes] BETWEEN 5 AND 240 AND [Fee]>=0 AND LEN([Currency])=3");
                    table.ForeignKey(
                        name: "FK_DoctorOfferings_AppointmentType_TypeId",
                        column: x => x.TypeId,
                        principalTable: "AppointmentType",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DoctorOfferings_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "DoctorId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AppointmentType",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Consultation" },
                    { 2, "Follow-up" }
                });

            migrationBuilder.InsertData(
                table: "ClinicSettings",
                columns: new[] { "Id", "CancellationHours", "Currency", "GridMinutes", "HorizonDays", "NoticeHours", "TimeZoneId" },
                values: new object[] { 1, 24, "EGP", 5, 30, 2, "Africa/Cairo" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId_StartUtc_EndUtc",
                table: "Appointments",
                columns: new[] { "DoctorId", "StartUtc", "EndUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Appointments_UtcInterval",
                table: "Appointments",
                sql: "([StartUtc] IS NULL AND [EndUtc] IS NULL) OR ([StartUtc] IS NOT NULL AND [EndUtc] IS NOT NULL AND [StartUtc]<[EndUtc] AND DATEPART(TZOFFSET,[StartUtc])=0 AND DATEPART(TZOFFSET,[EndUtc])=0)");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentType_Name",
                table: "AppointmentType",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorBreaks_DoctorId_DayOfWeek_StartTime",
                table: "DoctorBreaks",
                columns: new[] { "DoctorId", "DayOfWeek", "StartTime" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorOfferings_TypeId",
                table: "DoctorOfferings",
                column: "TypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicSettings");

            migrationBuilder.DropTable(
                name: "DoctorBreaks");

            migrationBuilder.DropTable(
                name: "DoctorOfferings");

            migrationBuilder.DropTable(
                name: "AppointmentType");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_DoctorId_StartUtc_EndUtc",
                table: "Appointments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Appointments_UtcInterval",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "EndUtc",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "StartUtc",
                table: "Appointments");
        }
    }
}
