using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MimaCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentWhatsAppConfirmations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReminderDaysBefore",
                table: "Clinics",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<bool>(
                name: "ReminderEnabled",
                table: "Clinics",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "AppointmentConfirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Token = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProviderMessageId = table.Column<string>(type: "text", nullable: true),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResponseText = table.Column<string>(type: "text", nullable: true),
                    Error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentConfirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppointmentConfirmations_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AppointmentConfirmations_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointmentConfirmations_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmations_AppointmentId_SentAt",
                table: "AppointmentConfirmations",
                columns: new[] { "AppointmentId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmations_ClinicId",
                table: "AppointmentConfirmations",
                column: "ClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmations_PatientId",
                table: "AppointmentConfirmations",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmations_Status_SentAt",
                table: "AppointmentConfirmations",
                columns: new[] { "Status", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmations_Token",
                table: "AppointmentConfirmations",
                column: "Token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentConfirmations");

            migrationBuilder.DropColumn(
                name: "ReminderDaysBefore",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "ReminderEnabled",
                table: "Clinics");
        }
    }
}
