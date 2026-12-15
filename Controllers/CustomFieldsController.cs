using System.ComponentModel.DataAnnotations;
using Genesis_Core_Api.Configuration;
using Genesis_Core_Api.CustomFields;
using Genesis_Core_Api.Data;
using Genesis_Core_Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Genesis_Core_Api.Controllers;

[ApiController]
[Route("api/custom-fields")]
public sealed class CustomFieldsController(
    AppDbContext db, FieldValues values, IOptions<InstallationOptions> installation) : ControllerBase
{
    [HttpGet("{scope}")]
    public async Task<IActionResult> Definitions(FieldScope scope, bool includeArchived = false)
    {
        if (!Enabled(scope)) return NotFound();
        if (includeArchived && !User.IsInRole("Administrator")) return Forbid();

        return Ok(await db.Set<FieldDefinition>().AsNoTracking()
            .Where(field => field.Scope == scope && (includeArchived || !field.Archived))
            .OrderBy(field => field.SortOrder).ThenBy(field => field.Id).ToListAsync());
    }

    [HttpGet("{scope}/records/{id:int}")]
    public async Task<IActionResult> Record(FieldScope scope, int id)
    {
        if (!Enabled(scope)) return NotFound();

        return scope switch
        {
            FieldScope.Affiliate => Ok(await values.Read<Affiliate>(id)),
            FieldScope.Dependent => Ok(await values.Read<Dependent>(id)),
            FieldScope.ServicePlan => Ok(await values.Read<ServicePlan>(id)),
            FieldScope.AffiliatePayment => Ok(await values.Read<AffiliatePayment>(id)),
            FieldScope.Company => Ok(await values.Read<Company>(id)),
            _ => NotFound()
        };
    }

    [HttpPost("{scope}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(FieldScope scope, CreateField request)
    {
        if (!Enabled(scope)) return NotFound();
        if (!Enum.IsDefined(request.Kind)) return BadRequest();

        var field = new FieldDefinition
        {
            Scope = scope, Kind = request.Kind,
            Label = request.Label.Trim(), SortOrder = request.SortOrder,
            Required = request.Required
        };
        db.Add(field);
        await db.SaveChangesAsync();
        return StatusCode(201, field);
    }

    [HttpPut("{scope}/{id:int}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Update(FieldScope scope, int id, UpdateField request)
    {
        if (!Enabled(scope)) return NotFound();
        var field = await db.Set<FieldDefinition>().SingleOrDefaultAsync(item => item.Id == id && item.Scope == scope);
        if (field is null) return NotFound();

        field.Label = request.Label.Trim();
        field.SortOrder = request.SortOrder;
        field.Required = request.Required;
        field.Archived = request.Archived;
        await db.SaveChangesAsync();
        return Ok(field);
    }

    private static Dictionary<string, string> OptionalFields(FieldScope scope) => scope switch
    {
        FieldScope.Affiliate => new() { ["email"] = "Correo", ["phone"] = "Teléfono", ["address"] = "Dirección", ["position"] = "Cargo" },
        FieldScope.Dependent => new() { ["phone"] = "Teléfono" },
        FieldScope.Company => new() { ["phone"] = "Teléfono", ["address"] = "Dirección" },
        FieldScope.ServicePlan => new() { ["description"] = "Descripción" },
        FieldScope.AffiliatePayment => new() { ["referenceNumber"] = "Referencia", ["notes"] = "Notas" },
        _ => new()
    };

    [HttpGet("{scope}/base")]
    public async Task<IActionResult> BaseFields(FieldScope scope)
    {
        if (!Enabled(scope)) return NotFound();
        var hidden = await db.Set<HiddenBaseField>().Where(field => field.Scope == scope)
            .Select(field => field.Key).ToListAsync();
        return Ok(OptionalFields(scope).Select(item => new { item.Key, Label = item.Value, Hidden = hidden.Contains(item.Key) }));
    }

    [HttpPut("{scope}/base/{key}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> SetBaseField(FieldScope scope, string key, BaseVisibility request)
    {
        if (!Enabled(scope) || !OptionalFields(scope).ContainsKey(key)) return NotFound();
        var current = await db.Set<HiddenBaseField>().FindAsync(scope, key);
        if (request.Hidden && current is null)
            db.Add(new HiddenBaseField { Scope = scope, Key = key });
        else if (!request.Hidden && current is not null)
            db.Remove(current);
        await db.SaveChangesAsync();
        return NoContent();
    }

    public sealed record BaseVisibility(bool Hidden);

    private bool Enabled(FieldScope scope) => scope switch
    {
        FieldScope.Company => installation.Value.Companies != CompanyMode.Disabled,
        FieldScope.Dependent => installation.Value.DependentsEnabled,
        FieldScope.Affiliate or FieldScope.ServicePlan or FieldScope.AffiliatePayment => true,
        _ => false
    };

    public sealed record CreateField([Required, StringLength(80)] string Label, FieldKind Kind, int SortOrder, bool Required);
    public sealed record UpdateField([Required, StringLength(80)] string Label, int SortOrder, bool Required, bool Archived);
}
