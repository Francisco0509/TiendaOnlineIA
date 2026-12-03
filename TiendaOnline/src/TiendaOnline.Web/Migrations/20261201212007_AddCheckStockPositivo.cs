using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaOnline.Migrations;

/// <inheritdoc />
public partial class _20261201212007_AddCheckStockPositivo : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "ALTER TABLE [Productos] ADD CONSTRAINT [CK_Productos_StockActual_NoNegativo] CHECK ([StockActual] >= 0);");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("ALTER TABLE [Productos] DROP CONSTRAINT [CK_Productos_StockActual_NoNegativos];");
    }
}
