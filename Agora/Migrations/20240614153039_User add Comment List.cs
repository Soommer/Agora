using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations
{
    /// <inheritdoc />
    public partial class UseraddCommentList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LikedComments",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LikedComments",
                table: "AspNetUsers");
        }
    }
}
