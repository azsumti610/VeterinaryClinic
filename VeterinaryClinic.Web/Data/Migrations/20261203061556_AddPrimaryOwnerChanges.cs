using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinaryClinic.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrimaryOwnerChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrimaryOwnerChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnimalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousOwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    NewOwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrimaryOwnerChanges", x => x.Id);
                    table.CheckConstraint("CK_PrimaryOwnerChanges_DifferentOwners", "[PreviousOwnerId] <> [NewOwnerId]");
                    table.CheckConstraint("CK_PrimaryOwnerChanges_ReasonNotEmpty", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                    table.ForeignKey(
                        name: "FK_PrimaryOwnerChanges_Animals_AnimalId",
                        column: x => x.AnimalId,
                        principalTable: "Animals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrimaryOwnerChanges_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrimaryOwnerChanges_AspNetUsers_NewOwnerId",
                        column: x => x.NewOwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrimaryOwnerChanges_AspNetUsers_PreviousOwnerId",
                        column: x => x.PreviousOwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrimaryOwnerChanges_AnimalDate",
                table: "PrimaryOwnerChanges",
                columns: new[] { "AnimalId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PrimaryOwnerChanges_ChangedByUserId",
                table: "PrimaryOwnerChanges",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrimaryOwnerChanges_NewOwnerId",
                table: "PrimaryOwnerChanges",
                column: "NewOwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PrimaryOwnerChanges_PreviousOwnerId",
                table: "PrimaryOwnerChanges",
                column: "PreviousOwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrimaryOwnerChanges");
        }
    }
}
