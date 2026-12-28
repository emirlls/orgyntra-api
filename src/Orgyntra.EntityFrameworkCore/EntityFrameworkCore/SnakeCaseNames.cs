using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace Orgyntra.EntityFrameworkCore;

public static class SnakeCaseNames
{
    /// <summary>
    /// company_members.tenant_id instead of "CompanyMembers"."TenantId", so SQL written by hand needs no quotes.
    /// Call it last: it renames what the configurations before it produced.
    /// </summary>
    public static void UseSnakeCaseNames(this ModelBuilder builder)
    {
        var tables = builder.Model.GetEntityTypes().Where(e => e.GetTableName() is not null).ToList();

        // Types kept inside a JSON column have property names in the JSON, not columns; only the column is renamed.
        foreach (var root in tables.Where(e => e.IsMappedToJson() && e.FindOwnership()?.PrincipalEntityType.IsMappedToJson() == false))
        {
            root.SetContainerColumnName(root.GetContainerColumnName()!.ToSnakeCase());
        }

        tables.RemoveAll(e => e.IsMappedToJson());

        // Default key and index names are built from table and column names, so those come first.
        foreach (var table in tables)
        {
            table.SetTableName(table.GetTableName()!.ToSnakeCase());
            foreach (var property in table.GetProperties())
            {
                property.SetColumnName(property.GetColumnName().ToSnakeCase());
            }
        }

        foreach (var table in tables)
        {
            foreach (var key in table.GetKeys())
            {
                key.SetName(key.GetName()!.ToSnakeCase());
            }

            foreach (var foreignKey in table.GetForeignKeys())
            {
                foreignKey.SetConstraintName(foreignKey.GetConstraintName()!.ToSnakeCase());
            }

            foreach (var index in table.GetIndexes())
            {
                index.SetDatabaseName(index.GetDatabaseName()!.ToSnakeCase());
            }
        }
    }
}
