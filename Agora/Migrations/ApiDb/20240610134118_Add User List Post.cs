using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations.ApiDb
{
    /// <inheritdoc />
    public partial class AddUserListPost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DownVotesUserList",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpVotesUserList",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DownVotesUserList",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "UpVotesUserList",
                table: "Posts");
        }
    }
}
