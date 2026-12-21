using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FluentHelper.EntityFrameworkCore.Examples.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261221083149_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TestDataTable",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TestDataTable", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "TestDataAttr",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IsBeautiful = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TestDataAttr", x => x.Id);
                table.ForeignKey(
                    name: "FK_TestDataAttr_TestDataTable_Id",
                    column: x => x.Id,
                    principalTable: "TestDataTable",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TestDataChild",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IdParent = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TestDataChild", x => x.Id);
                table.ForeignKey(
                    name: "FK_TestDataChild_TestDataTable_IdParent",
                    column: x => x.IdParent,
                    principalTable: "TestDataTable",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TestDataChild_IdParent",
            table: "TestDataChild",
            column: "IdParent");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TestDataAttr");

        migrationBuilder.DropTable(
            name: "TestDataChild");

        migrationBuilder.DropTable(
            name: "TestDataTable");
    }
}
