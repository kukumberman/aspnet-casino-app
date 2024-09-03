using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Migrations.Npgsql.Migrations
{
    /// <inheritdoc />
    public partial class UserPromocodeAllowNullUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "UserPromocodes",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "UserPromocodes",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_UserPromocodes_Users_UserId",
                table: "UserPromocodes",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
