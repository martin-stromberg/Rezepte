using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rezepte.Web.Migrations;

/// <inheritdoc />
public partial class AddPluginIntegritySchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AssetSha256",
            table: "PluginSourceReleases",
            type: "TEXT",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ManifestSha256",
            table: "PluginSourceReleases",
            type: "TEXT",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IntegrityArtifactPath",
            table: "PluginSettings",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IntegrityFailure",
            table: "PluginSettings",
            type: "TEXT",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IntegrityManifestSha256",
            table: "PluginSettings",
            type: "TEXT",
            maxLength: 64,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AssetSha256",
            table: "PluginSourceReleases");

        migrationBuilder.DropColumn(
            name: "ManifestSha256",
            table: "PluginSourceReleases");

        migrationBuilder.DropColumn(
            name: "IntegrityArtifactPath",
            table: "PluginSettings");

        migrationBuilder.DropColumn(
            name: "IntegrityFailure",
            table: "PluginSettings");

        migrationBuilder.DropColumn(
            name: "IntegrityManifestSha256",
            table: "PluginSettings");
    }
}
