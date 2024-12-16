using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations.ApiDb
{
    /// <inheritdoc />
    public partial class HandRebuild2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Hands",
                table: "Posts",
                newName: "HandsValues");

            migrationBuilder.AddColumn<string>(
                name: "HandsEmails",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HandsEmails",
                table: "Posts");

            migrationBuilder.RenameColumn(
                name: "HandsValues",
                table: "Posts",
                newName: "Hands");
        }
    }
}
