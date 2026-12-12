using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DepiProject.Migrations
{
    /// <inheritdoc />
    public partial class ClinicalMvpCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicalDocuments_Metadata",
                table: "ClinicalDocuments");

            migrationBuilder.AddColumn<string>(
                name: "Duration",
                table: "PrescriptionItem",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Allergies",
                table: "MedicalRecords",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AllergyStatus",
                table: "MedicalRecords",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "Unknown");

            migrationBuilder.AddColumn<string>(
                name: "ClinicalNotes",
                table: "MedicalRecords",
                type: "nvarchar(max)",
                maxLength: 12000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FollowUpUntil",
                table: "MedicalRecords",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedicalHistory",
                table: "MedicalRecords",
                type: "nvarchar(max)",
                maxLength: 12000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecommendationRecordId",
                table: "BookingRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicalDocuments_Metadata",
                table: "ClinicalDocuments",
                sql: "[Length]>0 AND [Status] IN ('Private','Released','Withdrawn')");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRecords_RecommendationRecordId",
                table: "BookingRecords",
                column: "RecommendationRecordId");

            migrationBuilder.AddForeignKey(
                name: "FK_BookingRecords_MedicalRecords_RecommendationRecordId",
                table: "BookingRecords",
                column: "RecommendationRecordId",
                principalTable: "MedicalRecords",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BookingRecords_MedicalRecords_RecommendationRecordId",
                table: "BookingRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicalDocuments_Metadata",
                table: "ClinicalDocuments");

            migrationBuilder.DropIndex(
                name: "IX_BookingRecords_RecommendationRecordId",
                table: "BookingRecords");

            migrationBuilder.DropColumn(
                name: "Duration",
                table: "PrescriptionItem");

            migrationBuilder.DropColumn(
                name: "Allergies",
                table: "MedicalRecords");

            migrationBuilder.DropColumn(
                name: "AllergyStatus",
                table: "MedicalRecords");

            migrationBuilder.DropColumn(
                name: "ClinicalNotes",
                table: "MedicalRecords");

            migrationBuilder.DropColumn(
                name: "FollowUpUntil",
                table: "MedicalRecords");

            migrationBuilder.DropColumn(
                name: "MedicalHistory",
                table: "MedicalRecords");

            migrationBuilder.DropColumn(
                name: "RecommendationRecordId",
                table: "BookingRecords");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicalDocuments_Metadata",
                table: "ClinicalDocuments",
                sql: "[Length]>0 AND [Status] IN ('Private','Released')");
        }
    }
}
