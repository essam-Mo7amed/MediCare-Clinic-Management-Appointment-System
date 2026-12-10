using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DepiProject.Migrations
{
    /// <inheritdoc />
    public partial class DoctorLeaveImpact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DoctorLeaves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(
                        type: "datetimeoffset",
                        nullable: false
                    ),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TimeZoneId = table.Column<string>(
                        type: "nvarchar(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Reason = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    State = table.Column<string>(
                        type: "nvarchar(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(
                        type: "datetimeoffset",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorLeaves", x => x.Id);
                    table.CheckConstraint(
                        "CK_DoctorLeaves_Interval",
                        "StartUtc < EndUtc AND Version > 0 AND State IN ('Pending','Approved','Rejected','Withdrawn')"
                    );
                    table.ForeignKey(
                        name: "FK_DoctorLeaves_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "DoctorId",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "LeaveContacts",
                columns: table => new
                {
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    LeaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    State = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    Version = table.Column<int>(type: "int", nullable: false),
                    ReplacementId = table.Column<int>(type: "int", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(
                        type: "datetimeoffset",
                        nullable: false
                    ),
                    ResolvedUtc = table.Column<DateTimeOffset>(
                        type: "datetimeoffset",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveContacts", x => x.AppointmentId);
                    table.ForeignKey(
                        name: "FK_LeaveContacts_BookingRecords_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "BookingRecords",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_LeaveContacts_BookingRecords_ReplacementId",
                        column: x => x.ReplacementId,
                        principalTable: "BookingRecords",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_LeaveContacts_DoctorLeaves_LeaveId",
                        column: x => x.LeaveId,
                        principalTable: "DoctorLeaves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "LeaveDecisions",
                columns: table => new
                {
                    LeaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Actor = table.Column<string>(
                        type: "nvarchar(450)",
                        maxLength: 450,
                        nullable: false
                    ),
                    State = table.Column<string>(
                        type: "nvarchar(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    Reason = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveDecisions", x => new { x.LeaveId, x.Version });
                    table.ForeignKey(
                        name: "FK_LeaveDecisions_DoctorLeaves_LeaveId",
                        column: x => x.LeaveId,
                        principalTable: "DoctorLeaves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "ContactAttempts",
                columns: table => new
                {
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    OperationKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Actor = table.Column<string>(
                        type: "nvarchar(450)",
                        maxLength: 450,
                        nullable: false
                    ),
                    Outcome = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    Channel = table.Column<string>(
                        type: "nvarchar(40)",
                        maxLength: 40,
                        nullable: false
                    ),
                    Notes = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Fingerprint = table.Column<string>(
                        type: "nvarchar(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactAttempts", x => new { x.AppointmentId, x.Version });
                    table.ForeignKey(
                        name: "FK_ContactAttempts_LeaveContacts_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "LeaveContacts",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_ContactAttempts_AppointmentId_OperationKey",
                table: "ContactAttempts",
                columns: new[] { "AppointmentId", "OperationKey" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_DoctorLeaves_DoctorId_State_StartUtc_EndUtc",
                table: "DoctorLeaves",
                columns: new[] { "DoctorId", "State", "StartUtc", "EndUtc" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_LeaveContacts_LeaveId",
                table: "LeaveContacts",
                column: "LeaveId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_LeaveContacts_ReplacementId",
                table: "LeaveContacts",
                column: "ReplacementId",
                unique: true,
                filter: "[ReplacementId] IS NOT NULL"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContactAttempts");

            migrationBuilder.DropTable(name: "LeaveDecisions");

            migrationBuilder.DropTable(name: "LeaveContacts");

            migrationBuilder.DropTable(name: "DoctorLeaves");
        }
    }
}
