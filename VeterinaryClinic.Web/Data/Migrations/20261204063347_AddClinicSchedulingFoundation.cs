using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinaryClinic.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicSchedulingFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    BufferMinutes = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicServices", x => x.Id);
                    table.CheckConstraint("CK_ClinicServices_NameNotEmpty", "LEN(LTRIM(RTRIM([Name]))) > 0");
                    table.CheckConstraint("CK_ClinicServices_ValidBuffer", "[BufferMinutes] >= 0 AND CAST([DurationMinutes] AS bigint) + CAST([BufferMinutes] AS bigint) <= 1440");
                    table.CheckConstraint("CK_ClinicServices_ValidDuration", "[DurationMinutes] BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_ClinicServices_ValidType", "[Type] IN (0, 1)");
                });

            migrationBuilder.CreateTable(
                name: "ClinicWorkingHours",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicWorkingHours", x => x.Id);
                    table.CheckConstraint("CK_ClinicWorkingHours_ValidDay", "[Day] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_ClinicWorkingHours_ValidInterval", "[StartTime] < [EndTime]");
                });

            migrationBuilder.CreateTable(
                name: "DoctorAbsences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    StartsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorAbsences", x => x.Id);
                    table.CheckConstraint("CK_DoctorAbsences_ReasonNotEmpty", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                    table.CheckConstraint("CK_DoctorAbsences_ValidInterval", "[StartsAtUtc] < [EndsAtUtc]");
                    table.ForeignKey(
                        name: "FK_DoctorAbsences_AspNetUsers_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DoctorWorkingHours",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorWorkingHours", x => x.Id);
                    table.CheckConstraint("CK_DoctorWorkingHours_ValidDay", "[Day] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_DoctorWorkingHours_ValidInterval", "[StartTime] < [EndTime]");
                    table.ForeignKey(
                        name: "FK_DoctorWorkingHours_AspNetUsers_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkingHoursExceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkingHoursExceptions", x => x.Id);
                    table.CheckConstraint("CK_WorkingHoursExceptions_ReasonNotEmpty", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                    table.CheckConstraint("CK_WorkingHoursExceptions_ValidHours", "([IsClosed] = 1 AND [StartTime] IS NULL AND [EndTime] IS NULL) OR ([IsClosed] = 0 AND [StartTime] IS NOT NULL AND [EndTime] IS NOT NULL AND [StartTime] < [EndTime])");
                    table.ForeignKey(
                        name: "FK_WorkingHoursExceptions_AspNetUsers_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicServices_Name",
                table: "ClinicServices",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicWorkingHours_ActiveDayStart",
                table: "ClinicWorkingHours",
                columns: new[] { "Day", "StartTime" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorAbsences_DoctorStart",
                table: "DoctorAbsences",
                columns: new[] { "DoctorId", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorWorkingHours_ActiveDoctorDayStart",
                table: "DoctorWorkingHours",
                columns: new[] { "DoctorId", "Day", "StartTime" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHoursExceptions_ActiveClosedDay",
                table: "WorkingHoursExceptions",
                columns: new[] { "Date", "DoctorId" },
                unique: true,
                filter: "[IsActive] = 1 AND [IsClosed] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHoursExceptions_ActiveOpenStart",
                table: "WorkingHoursExceptions",
                columns: new[] { "Date", "DoctorId", "StartTime" },
                unique: true,
                filter: "[IsActive] = 1 AND [IsClosed] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHoursExceptions_DoctorId",
                table: "WorkingHoursExceptions",
                column: "DoctorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicServices");

            migrationBuilder.DropTable(
                name: "ClinicWorkingHours");

            migrationBuilder.DropTable(
                name: "DoctorAbsences");

            migrationBuilder.DropTable(
                name: "DoctorWorkingHours");

            migrationBuilder.DropTable(
                name: "WorkingHoursExceptions");
        }
    }
}
