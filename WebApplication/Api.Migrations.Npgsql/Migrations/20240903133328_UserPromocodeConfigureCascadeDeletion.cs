using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Migrations.Npgsql.Migrations
{
    /// <inheritdoc />
    public partial class UserPromocodeConfigureCascadeDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes");

            migrationBuilder.AddForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes");

            migrationBuilder.AddForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
