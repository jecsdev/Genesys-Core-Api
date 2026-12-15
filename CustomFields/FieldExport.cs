using ClosedXML.Excel;
using Genesis_Core_Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Genesis_Core_Api.CustomFields;

public sealed class FieldExport(AppDbContext db)
{
    public async Task AddColumns<TEntity>(IXLWorksheet worksheet, FieldScope scope, IReadOnlyList<int> ids, int startColumn)
        where TEntity : class
    {
        var definitions = await db.Set<FieldDefinition>().AsNoTracking()
            .Where(field => field.Scope == scope && !field.Archived)
            .OrderBy(field => field.SortOrder).ThenBy(field => field.Id).ToListAsync();

        if (definitions.Count == 0) return;

        var definitionIds = definitions.Select(field => field.Id).ToArray();
        var values = await db.Set<FieldValue<TEntity>>().AsNoTracking()
            .Where(value => ids.Contains(value.OwnerId) && definitionIds.Contains(value.DefinitionId))
            .ToDictionaryAsync(value => (value.OwnerId, value.DefinitionId));

        for (var col = 0; col < definitions.Count; col++)
        {
            var definition = definitions[col];
            var header = worksheet.Cell(1, startColumn + col);
            header.Value = definition.Label;
            header.Style.Font.Bold = true;

            for (var row = 0; row < ids.Count; row++)
            {
                if (!values.TryGetValue((ids[row], definition.Id), out var value)) continue;
                var cell = worksheet.Cell(row + 2, startColumn + col);
                cell.Value = value.GetValue() switch
                {
                    string text => text,
                    decimal number => (double)number,
                    DateOnly date => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    bool flag => flag ? "Sí" : "No",
                    _ => Blank.Value
                };
            }
        }
    }
}
