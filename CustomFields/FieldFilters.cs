using System.Globalization;
using System.Text.Json;
using Genesis_Core_Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Genesis_Core_Api.CustomFields;

public sealed class FieldFilters(AppDbContext db)
{
    private sealed record Filter(int Id, string? Text, string? Min, string? Max);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IQueryable<TEntity>> Apply<TEntity>(
        IQueryable<TEntity> query, FieldScope scope, string? json) where TEntity : class
    {
        if (string.IsNullOrWhiteSpace(json)) return query;
        if (json.Length > 8192) throw new FormatException();

        var filters = JsonSerializer.Deserialize<List<Filter>>(json, JsonOptions) ?? [];
        if (filters.Count > 20 || filters.Any(filter => filter is null)) throw new FormatException();

        var definitions = await db.Set<FieldDefinition>().Where(field => field.Scope == scope && !field.Archived)
            .ToDictionaryAsync(field => field.Id);
        foreach (var filter in filters)
        {
            var id = filter.Id;
            if (!definitions.TryGetValue(id, out var field)) throw new FormatException();
            var values = db.Set<FieldValue<TEntity>>().Where(value => value.DefinitionId == id);
            switch (field.Kind)
            {
                case FieldKind.Text:
                    var text = filter.Text?.Trim();
                    if (string.IsNullOrEmpty(text) || text.Length > 512) throw new FormatException();
                    values = values.Where(value => value.Text != null && value.Text.Contains(text));
                    break;
                case FieldKind.Boolean:
                    var boolean = bool.Parse(filter.Text ?? "");
                    values = values.Where(value => value.Boolean == boolean);
                    break;
                case FieldKind.Number:
                    if (filter.Min is null && filter.Max is null) throw new FormatException();
                    if (filter.Min is not null)
                    {
                        var minimum = decimal.Parse(filter.Min, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                        values = values.Where(value => value.Number >= minimum);
                    }
                    if (filter.Max is not null)
                    {
                        var maximum = decimal.Parse(filter.Max, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                        values = values.Where(value => value.Number <= maximum);
                    }
                    break;
                case FieldKind.Date:
                    if (filter.Min is null && filter.Max is null) throw new FormatException();
                    if (filter.Min is not null)
                    {
                        var minimum = DateOnly.ParseExact(filter.Min, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                        values = values.Where(value => value.Date >= minimum);
                    }
                    if (filter.Max is not null)
                    {
                        var maximum = DateOnly.ParseExact(filter.Max, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                        values = values.Where(value => value.Date <= maximum);
                    }
                    break;
            }

            var ids = values.Select(value => value.OwnerId);
            query = query.Where(record => ids.Contains(EF.Property<int>(record, "Id")));
        }

        return query;
    }

    public static bool Invalid(Exception exception) =>
        exception is JsonException or FormatException or OverflowException;
}
