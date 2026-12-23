"""Split the template's EF baseline at operation boundaries without changing its migration ID."""

from pathlib import Path

directory = Path("source/container-apps/web/platform/postgres/migrations")
migration, = directory.glob("*_Initial.cs")
source = migration.read_text()
header, _ = source.split("    /// <inheritdoc />\n    protected override void Up", 1)
tables, rest = source.split("        migrationBuilder.InsertData(", 1)
companion = directory / "initial-seed-indexes-and-rollback.cs"
with companion.open("x") as output:
    output.write(header + """    private static void SeedAndCreateIndexes(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(""" + rest)
migration.write_text(tables + """        SeedAndCreateIndexes(migrationBuilder);
    }
}
""")
