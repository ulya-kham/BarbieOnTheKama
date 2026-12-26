using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Kama.Migrations
{
    /// <inheritdoc />
    public partial class GameTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (string script in new[] { "01_schema", "02_seed" })
            {
                using StreamReader reader = new(
                    typeof(GameTables).Assembly
                        .GetManifestResourceStream(script)!);
                migrationBuilder.Sql(reader.ReadToEnd());
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bait_preferences");

            migrationBuilder.DropTable(
                name: "catches");

            migrationBuilder.DropTable(
                name: "inventory");

            migrationBuilder.DropTable(
                name: "fishing_attempts");

            migrationBuilder.DropTable(
                name: "items");

            migrationBuilder.DropTable(
                name: "players");

            migrationBuilder.DropTable(
                name: "river_fish");

            migrationBuilder.DropTable(
                name: "fish_species");

            migrationBuilder.DropTable(
                name: "rivers");
        }
    }
}

