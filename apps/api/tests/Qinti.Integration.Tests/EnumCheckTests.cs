using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Integration.Tests;

// A value added to an enum without its migration fails only when saving, in the background (docs/testing.md 3).
[Collection(DatabaseTests.Name)]
public sealed partial class EnumCheckTests(DatabaseFixture db)
{
    [Fact]
    public async Task Every_enum_column_has_a_check_with_exactly_the_codes_of_its_enum()
    {
        await using AppDbContext context = db.CreatePostgresContext(tenantId: null);
        (Type Enum, string Table, string Column)[] columns = [.. EnumColumns(context.Model)];
        Assert.NotEmpty(columns);

        var differences = new List<string>();
        foreach ((Type enumType, string table, string column) in columns)
        {
            string name = $"{enumType.Name} vs {table}.{column}";
            List<string> checks = await context.Database.SqlQuery<string>($"""
                select pg_get_constraintdef(c.oid) as "Value"
                from pg_constraint c
                join pg_class t on t.oid = c.conrelid
                join pg_attribute a on a.attrelid = t.oid and a.attnum = c.conkey[1]
                where c.contype = 'c' and cardinality(c.conkey) = 1
                  and t.relnamespace = 'public'::regnamespace and t.relname = {table} and a.attname = {column}
                """).ToListAsync();
            if (checks.Count == 0)
            {
                differences.Add($"{name}: the column has no check.");
                continue;
            }

            HashSet<string> inCheck = [.. checks.SelectMany(c => Code().Matches(c).Select(m => m.Groups[1].Value))];
            HashSet<string> inEnum = [.. UpperSnake.GetCodes(enumType)];
            differences.AddRange(inEnum.Except(inCheck).Select(code => $"{name}: '{code}' is in the enum but not in the check."));
            differences.AddRange(inCheck.Except(inEnum).Select(code => $"{name}: '{code}' is in the check but not in the enum."));
        }

        Assert.Empty(differences);
    }

    private static IEnumerable<(Type Enum, string Table, string Column)> EnumColumns(IModel model) =>
        from entityType in model.GetEntityTypes()
        from property in entityType.GetProperties()
        let enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType
        where enumType.IsEnum
        select (enumType, entityType.GetTableName()!, property.GetColumnName());

    [GeneratedRegex("'([A-Z0-9_]+)'")]
    private static partial Regex Code();
}
