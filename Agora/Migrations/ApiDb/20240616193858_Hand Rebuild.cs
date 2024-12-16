using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations.ApiDb
{
    /// <inheritdoc />
    public partial class HandRebuild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DownVotes",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "DownVotesUserList",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "UpVotes",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "UpVotesUserList",
                table: "Posts");

            migrationBuilder.AddColumn<string>(
                name: "Hands",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Hands",
                table: "Posts");

            migrationBuilder.AddColumn<int>(
                name: "DownVotes",
                table: "Posts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DownVotesUserList",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpVotes",
                table: "Posts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "UpVotesUserList",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
