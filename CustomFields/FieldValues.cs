using System.Text.Json;
using Genesis_Core_Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Genesis_Core_Api.CustomFields;

public sealed class FieldValues(AppDbContext db)
{
    public async Task<string?> PrepareSave<TEntity>(
        FieldScope scope, TEntity owner, int? ownerId, FieldInput input) where TEntity : class
    {
        var definitions = await db.Set<FieldDefinition>()
            .Where(field => field.Scope == scope && !field.Archived)
            .ToDictionaryAsync(field => field.Id);

        var stored = ownerId is int id
            ? await db.Set<FieldValue<TEntity>>().Where(value => value.OwnerId == id)
                .ToDictionaryAsync(value => value.DefinitionId)
            : new Dictionary<int, FieldValue<TEntity>>();

        var changes = input.CustomFields ?? new Dictionary<int, JsonElement>();
        foreach (var (key, value) in changes)
        {
            if (!definitions.TryGetValue(key, out var field))
                return "Uno de los campos personalizados no está disponible.";
            if (value.ValueKind != JsonValueKind.Null && !IsValid(field.Kind, value))
                return $"El valor de «{field.Label}» no es válido.";
        }

        foreach (var field in definitions.Values.Where(field => field.Required))
        {
            var present = changes.TryGetValue(field.Id, out var value)
                ? value.ValueKind != JsonValueKind.Null
                : stored.ContainsKey(field.Id);
            if (!present)
                return $"Completa el campo «{field.Label}».";
        }

        foreach (var (key, value) in changes)
        {
            stored.TryGetValue(key, out var entry);
            if (value.ValueKind == JsonValueKind.Null)
            {
                if (entry is not null)
                    db.Remove(entry);
                continue;
            }

            if (entry is null)
            {
                entry = new FieldValue<TEntity> { DefinitionId = key, Owner = owner };
                db.Add(entry);
            }
            entry.Text = definitions[key].Kind == FieldKind.Text ? value.GetString()!.Trim() : null;
            entry.Number = definitions[key].Kind == FieldKind.Number ? value.GetDecimal() : null;
            entry.Date = definitions[key].Kind == FieldKind.Date ? DateOnly.ParseExact(value.GetString()!, "yyyy-MM-dd", null) : null;
            entry.Boolean = definitions[key].Kind == FieldKind.Boolean ? value.GetBoolean() : null;
        }
        return null;
    }

    public async Task<Dictionary<int, object?>> Read<TEntity>(int id) where TEntity : class
    {
        var rows = await db.Set<FieldValue<TEntity>>().AsNoTracking()
            .Where(value => value.OwnerId == id && !value.Definition.Archived)
            .ToListAsync();
        return rows.ToDictionary(value => value.DefinitionId, value => value.GetValue());
    }

    private static bool IsValid(FieldKind kind, JsonElement value) => kind switch
    {
        FieldKind.Text => value.ValueKind == JsonValueKind.String &&
            value.GetString()!.Trim().Length is > 0 and <= 512,
        FieldKind.Number => value.ValueKind == JsonValueKind.Number &&
            value.TryGetDecimal(out var number) && Math.Abs(number) <= 999999999999m &&
            decimal.Round(number, 6) == number,
        FieldKind.Date => value.ValueKind == JsonValueKind.String &&
            DateOnly.TryParseExact(value.GetString(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out _),
        FieldKind.Boolean => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        _ => false
    };
}
