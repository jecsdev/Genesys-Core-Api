using System.Text.Json;
using System.Text.Json.Serialization;

namespace Genesis_Core_Api.CustomFields;

[JsonConverter(typeof(JsonStringEnumConverter<FieldScope>))]
public enum FieldScope { Affiliate, Dependent, ServicePlan, AffiliatePayment, Company }

[JsonConverter(typeof(JsonStringEnumConverter<FieldKind>))]
public enum FieldKind { Text, Number, Date, Boolean }

public sealed class FieldDefinition
{
    public int Id { get; set; }
    public FieldScope Scope { get; set; }
    public FieldKind Kind { get; set; }
    public string Label { get; set; } = "";
    public int SortOrder { get; set; }
    public bool Required { get; set; }
    public bool Archived { get; set; }
}

public sealed class FieldValue<TEntity> where TEntity : class
{
    public int OwnerId { get; set; }
    public TEntity Owner { get; set; } = null!;
    public int DefinitionId { get; set; }
    public FieldDefinition Definition { get; set; } = null!;
    public string? Text { get; set; }
    public decimal? Number { get; set; }
    public DateOnly? Date { get; set; }
    public bool? Boolean { get; set; }

    public object? GetValue() => (object?)Text ?? (object?)Number ?? (object?)Date ?? Boolean;
}

public abstract class FieldInput
{
    public Dictionary<int, JsonElement>? CustomFields { get; set; }
}

public sealed class HiddenBaseField
{
    public FieldScope Scope { get; set; }
    public string Key { get; set; } = "";
}
