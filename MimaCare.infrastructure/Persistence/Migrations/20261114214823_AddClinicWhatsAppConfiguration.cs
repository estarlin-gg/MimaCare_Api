using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MimaCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicWhatsAppConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowsWhatsAppReminders",
                table: "SubscriptionPlans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppAccessToken",
                table: "Clinics",
                type: "character varying(4096)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsAppEnabled",
                table: "Clinics",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "Clinics",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppPhoneNumberId",
                table: "Clinics",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppTemplateLanguage",
                table: "Clinics",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppTemplateName",
                table: "Clinics",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppTokenUpdatedAt",
                table: "Clinics",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppVerifiedAt",
                table: "Clinics",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppVerifiedName",
                table: "Clinics",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("c3a00000-0000-4000-8000-000000000001"),
                column: "AllowsWhatsAppReminders",
                value: false);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("c3a00000-0000-4000-8000-000000000002"),
                column: "AllowsWhatsAppReminders",
                value: true);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("c3a00000-0000-4000-8000-000000000003"),
                column: "AllowsWhatsAppReminders",
                value: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clinics_WhatsAppPhoneNumberId",
                table: "Clinics",
                column: "WhatsAppPhoneNumberId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Clinics_WhatsAppPhoneNumberId",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "AllowsWhatsAppReminders",
                table: "SubscriptionPlans");

            migrationBuilder.DropColumn(
                name: "WhatsAppAccessToken",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppEnabled",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppPhoneNumberId",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppTemplateLanguage",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppTemplateName",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppTokenUpdatedAt",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerifiedAt",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerifiedName",
                table: "Clinics");
        }
    }
}
