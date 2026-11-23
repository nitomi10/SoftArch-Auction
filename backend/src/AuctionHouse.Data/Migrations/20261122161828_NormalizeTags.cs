using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuctionHouse.Data.Migrations
{
    public partial class NormalizeTags : Migration
    {
        // Same result as ListingRules.NormalizeTag: ToLowerInvariant keeps İ, so a newline (already collapsed away) shields it from lower().
        private const string NormalizedNameSql = """
            replace(
                lower(
                    replace(
                        btrim(
                            regexp_replace(
                                replace(name, '&', ' and '),
                                '[\t\n\v\f\r \u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000]+',
                                ' ',
                                'g'),
                            ' '),
                        chr(304),
                        chr(10)) COLLATE pg_c_utf8),
                chr(10),
                chr(304))
            """;

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "tags",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.Sql($"UPDATE tags SET normalized_name = {NormalizedNameSql};");

            migrationBuilder.Sql("""
                INSERT INTO auction_tags (auction_id, tag_id)
                SELECT link.auction_id, kept.tag_id
                FROM auction_tags link
                JOIN tags old_tag ON old_tag.tag_id = link.tag_id
                JOIN (SELECT normalized_name, MIN(tag_id) AS tag_id FROM tags GROUP BY normalized_name) kept
                    ON kept.normalized_name = old_tag.normalized_name
                WHERE link.tag_id <> kept.tag_id
                ON CONFLICT (auction_id, tag_id) DO NOTHING;
                """);

            migrationBuilder.Sql("""
                DELETE FROM tags
                WHERE tag_id NOT IN (SELECT MIN(tag_id) FROM tags GROUP BY normalized_name);
                """);

            migrationBuilder.AlterColumn<string>(
                name: "normalized_name",
                table: "tags",
                type: "character varying(400)",
                maxLength: 400,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(400)",
                oldMaxLength: 400,
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "IX_tags_name",
                table: "tags");

            migrationBuilder.CreateIndex(
                name: "IX_tags_normalized_name",
                table: "tags",
                column: "normalized_name",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO tags (name, normalized_name) VALUES
                    ('Furniture', 'furniture'),
                    ('Electronics', 'electronics'),
                    ('Art & objects', 'art and objects'),
                    ('Books', 'books'),
                    ('Outdoors', 'outdoors')
                ON CONFLICT (normalized_name) DO UPDATE SET name = EXCLUDED.name;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tags_normalized_name",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "normalized_name",
                table: "tags");

            migrationBuilder.CreateIndex(
                name: "IX_tags_name",
                table: "tags",
                column: "name",
                unique: true);
        }
    }
}
