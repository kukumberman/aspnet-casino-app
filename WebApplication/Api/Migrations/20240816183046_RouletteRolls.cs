using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Migrations
{
    /// <inheritdoc />
    public partial class RouletteRolls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RouletteRollsAtDate",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ServerSeed = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Lottery = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouletteRollsAtDate", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RouletteRolls",
                columns: table => new
                {
                    RoundId = table.Column<int>(type: "int", nullable: false),
                    RolledNumber = table.Column<int>(type: "int", nullable: false),
                    Time = table.Column<TimeOnly>(type: "time", nullable: false),
                    RollId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouletteRolls", x => x.RoundId);
                    table.ForeignKey(
                        name: "FK_RouletteRolls_RouletteRollsAtDate_RollId",
                        column: x => x.RollId,
                        principalTable: "RouletteRollsAtDate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RouletteRolls_RollId",
                table: "RouletteRolls",
                column: "RollId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RouletteRolls");

            migrationBuilder.DropTable(
                name: "RouletteRollsAtDate");
        }
    }
}
