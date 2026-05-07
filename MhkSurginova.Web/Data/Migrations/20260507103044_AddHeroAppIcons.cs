using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MhkSurginova.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHeroAppIcons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HeroAppIcons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PlatformKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IconUrl = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    LinkUrl = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    AccentColor = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeroAppIcons", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HeroAppIcons_DisplayOrder",
                table: "HeroAppIcons",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_HeroAppIcons_PlatformKey",
                table: "HeroAppIcons",
                column: "PlatformKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HeroAppIcons");
        }
    }
}
