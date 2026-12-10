using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DepiProject.Migrations
{
    /// <inheritdoc />
    public partial class AtomicBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookingRecords",
                columns: table => new
                {
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<int>(type: "int", nullable: false),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TermsVersion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TypeName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Fee = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    PolicyJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingRecords", x => x.AppointmentId);
                    table.CheckConstraint("CK_BookingRecords_Terms", "[Fee]>=0 AND [DurationMinutes]>0 AND [Version]>0 AND ISJSON([PolicyJson])=1");
                    table.ForeignKey(
                        name: "FK_BookingRecords_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookingRecords_DoctorOfferings_DoctorId_TypeId",
                        columns: x => new { x.DoctorId, x.TypeId },
                        principalTable: "DoctorOfferings",
                        principalColumns: new[] { "DoctorId", "TypeId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BookingEvents",
                columns: table => new
                {
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    DoctorId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingEvents", x => new { x.AppointmentId, x.Version });
                    table.ForeignKey(
                        name: "FK_BookingEvents_BookingRecords_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "BookingRecords",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PatientId_StartUtc_EndUtc",
                table: "Appointments",
                columns: new[] { "PatientId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingRecords_ActorId_IdempotencyKey",
                table: "BookingRecords",
                columns: new[] { "ActorId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingRecords_DoctorId_TypeId",
                table: "BookingRecords",
                columns: new[] { "DoctorId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingRecords_Reference",
                table: "BookingRecords",
                column: "Reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingEvents");

            migrationBuilder.DropTable(
                name: "BookingRecords");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_PatientId_StartUtc_EndUtc",
                table: "Appointments");
        }
    }
}
