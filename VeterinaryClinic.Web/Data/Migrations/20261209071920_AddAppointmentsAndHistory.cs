using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinaryClinic.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentsAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Appointments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnimalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ServiceNameSnapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ServiceTypeSnapshot = table.Column<int>(type: "int", nullable: false),
                    DurationMinutesSnapshot = table.Column<int>(type: "int", nullable: false),
                    BufferMinutesSnapshot = table.Column<int>(type: "int", nullable: false),
                    StartsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OccupiedUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Appointments", x => x.Id);
                    table.CheckConstraint("CK_Appointments_EndMatchesDuration", "[EndsAtUtc] = DATEADD(minute, [DurationMinutesSnapshot], [StartsAtUtc])");
                    table.CheckConstraint("CK_Appointments_NameNotEmpty", "LEN(LTRIM(RTRIM([ServiceNameSnapshot]))) > 0");
                    table.CheckConstraint("CK_Appointments_OccupiedUntilMatchesBuffer", "[OccupiedUntilUtc] = DATEADD(minute, [BufferMinutesSnapshot], [EndsAtUtc])");
                    table.CheckConstraint("CK_Appointments_ValidBuffer", "[BufferMinutesSnapshot] >= 0 AND CAST([DurationMinutesSnapshot] AS bigint) + CAST([BufferMinutesSnapshot] AS bigint) <= 1440");
                    table.CheckConstraint("CK_Appointments_ValidDates", "[CreatedAtUtc] < [StartsAtUtc] AND [LastChangedAtUtc] >= [CreatedAtUtc]");
                    table.CheckConstraint("CK_Appointments_ValidDuration", "[DurationMinutesSnapshot] BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Appointments_ValidServiceType", "[ServiceTypeSnapshot] IN (0, 1)");
                    table.CheckConstraint("CK_Appointments_ValidStatus", "[Status] BETWEEN 0 AND 7");
                    table.ForeignKey(
                        name: "FK_Appointments_Animals_AnimalId",
                        column: x => x.AnimalId,
                        principalTable: "Animals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Appointments_AspNetUsers_BookedByUserId",
                        column: x => x.BookedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Appointments_AspNetUsers_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Appointments_ClinicServices_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "ClinicServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AppointmentChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    PreviousDoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    NewDoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PreviousStartsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PreviousEndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PreviousOccupiedUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NewStartsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NewEndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NewOccupiedUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentChanges", x => x.Id);
                    table.CheckConstraint("CK_AppointmentChanges_PreviousState", "([Type] = 0 AND [PreviousStatus] IS NULL AND [PreviousDoctorId] IS NULL AND [PreviousStartsAtUtc] IS NULL AND [PreviousEndsAtUtc] IS NULL AND [PreviousOccupiedUntilUtc] IS NULL) OR ([Type] <> 0 AND [PreviousStatus] IS NOT NULL AND [PreviousDoctorId] IS NOT NULL AND [PreviousStartsAtUtc] IS NOT NULL AND [PreviousEndsAtUtc] IS NOT NULL AND [PreviousOccupiedUntilUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_AppointmentChanges_ReasonNotEmpty", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                    table.CheckConstraint("CK_AppointmentChanges_ValidNewInterval", "[NewStartsAtUtc] < [NewEndsAtUtc] AND [NewEndsAtUtc] <= [NewOccupiedUntilUtc]");
                    table.CheckConstraint("CK_AppointmentChanges_ValidNewStatus", "[NewStatus] BETWEEN 0 AND 7");
                    table.CheckConstraint("CK_AppointmentChanges_ValidPreviousInterval", "[PreviousStartsAtUtc] IS NULL OR ([PreviousStartsAtUtc] < [PreviousEndsAtUtc] AND [PreviousEndsAtUtc] <= [PreviousOccupiedUntilUtc])");
                    table.CheckConstraint("CK_AppointmentChanges_ValidPreviousStatus", "[PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 0 AND 7");
                    table.CheckConstraint("CK_AppointmentChanges_ValidType", "[Type] BETWEEN 0 AND 8");
                    table.ForeignKey(
                        name: "FK_AppointmentChanges_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentChanges_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentChanges_AspNetUsers_NewDoctorId",
                        column: x => x.NewDoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentChanges_AspNetUsers_PreviousDoctorId",
                        column: x => x.PreviousDoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentChanges_AppointmentDate",
                table: "AppointmentChanges",
                columns: new[] { "AppointmentId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentChanges_ChangedByUserId",
                table: "AppointmentChanges",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentChanges_NewDoctorId",
                table: "AppointmentChanges",
                column: "NewDoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentChanges_PreviousDoctorId",
                table: "AppointmentChanges",
                column: "PreviousDoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AnimalStart",
                table: "Appointments",
                columns: new[] { "AnimalId", "StartsAtUtc" },
                unique: true,
                filter: "[Status] <> 2 AND [Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_BookedByUserId",
                table: "Appointments",
                column: "BookedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorStart",
                table: "Appointments",
                columns: new[] { "DoctorId", "StartsAtUtc" },
                unique: true,
                filter: "[Status] <> 2 AND [Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ServiceId",
                table: "Appointments",
                column: "ServiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentChanges");

            migrationBuilder.DropTable(
                name: "Appointments");
        }
    }
}
