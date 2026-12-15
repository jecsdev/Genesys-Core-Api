using Microsoft.Data.SqlClient;
using Genesis_Core_Api.CustomFields;
﻿using Genesis_Core_Api.Data;
using Genesis_Core_Api.Models;
using Genesis_Core_Api.Models.dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Genesis_Core_Api.Configuration;
using Microsoft.Extensions.Options;

namespace Genesis_Core_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AffiliateController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly FieldValues _fieldValues;

        private readonly CompanyMode _companyMode;

        public AffiliateController(AppDbContext context, FieldValues fieldValues, IOptions<InstallationOptions> installation)
        {
            _context = context;
            _fieldValues = fieldValues;
            _companyMode = installation.Value.Companies;
        }

        // GET: api/Affiliate
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AffiliateDto>>> GetAffiliates(string? fieldFilters, [FromServices] FieldFilters filters)
        {
            try
            {
                var query = await filters.Apply(_context.Affiliates, FieldScope.Affiliate, fieldFilters);
                return await query
                    .Include(a => a.Company)
                    .Include(a => a.Dependents)
                    .Include(a => a.ServicePlan)
                    .Select(a => new AffiliateDto
                    {
                        Id = a.Id,
                        AffiliateNumber = a.AffiliateNumber,
                        FirstName = a.FirstName,
                        LastName = a.LastName,
                        Identification = a.Identification,
                        Email = a.Email,
                        Phone = a.Phone,
                        Address = a.Address,
                        Position = a.Position,
                        IsActive = a.IsActive,
                        CreatedAt = a.CreatedAt,
                        CompanyId = a.CompanyId,
                        CompanyName = a.Company != null ? a.Company.Name : "",
                        DependentsCount = a.Dependents.Count,
                        ServicePlanId = a.ServicePlanId,
                        ServicePlanName = a.ServicePlan != null ? a.ServicePlan.Name : "",
                        ServicePlanBasePrice = a.ServicePlan != null ? a.ServicePlan.BasePrice : 0,
                        IncludedDependents = a.ServicePlan != null ? a.ServicePlan.IncludedDependents : 0,
                        ExtraDependentPrice = a.ServicePlan != null ? a.ServicePlan.ExtraDependentPrice : 0,
                        PlanStartDate = a.PlanStartDate,
                        MonthlyAmount = a.ServicePlan == null ? 0 :
                            a.ServicePlan.BasePrice +
                            (Math.Max(0, a.Dependents.Count - a.ServicePlan.IncludedDependents) * a.ServicePlan.ExtraDependentPrice)
                    })
                    .ToListAsync();
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
        }

        // GET: api/Affiliate/5
        [HttpGet("{id}")]
        public async Task<ActionResult<AffiliateDto>> GetAffiliate(int id)
        {
            var a = await _context.Affiliates
                .Include(a => a.Company)
                .Include(a => a.Dependents)
                .Include(a => a.ServicePlan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (a == null)
                return NotFound();

            return new AffiliateDto
            {
                Id = a.Id,
                AffiliateNumber = a.AffiliateNumber,
                FirstName = a.FirstName,
                LastName = a.LastName,
                Identification = a.Identification,
                Email = a.Email,
                Phone = a.Phone,
                Address = a.Address,
                Position = a.Position,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                CompanyId = a.CompanyId,
                CompanyName = a.Company != null ? a.Company.Name : "",
                DependentsCount = a.Dependents.Count,
                ServicePlanId = a.ServicePlanId,
                ServicePlanName = a.ServicePlan != null ? a.ServicePlan.Name : "",
                ServicePlanBasePrice = a.ServicePlan != null ? a.ServicePlan.BasePrice : 0,
                IncludedDependents = a.ServicePlan != null ? a.ServicePlan.IncludedDependents : 0,
                ExtraDependentPrice = a.ServicePlan != null ? a.ServicePlan.ExtraDependentPrice : 0,
                PlanStartDate = a.PlanStartDate,
                MonthlyAmount = a.ServicePlan == null ? 0 :
                    a.ServicePlan.BasePrice +
                    (Math.Max(0, a.Dependents.Count - a.ServicePlan.IncludedDependents) * a.ServicePlan.ExtraDependentPrice)
            };
        }

        // GET: api/Affiliate/cedula/{identification}
        [HttpGet("cedula/{identification}")]
        public async Task<ActionResult<AffiliateDto>> GetAffiliateByCedula(string identification)
        {
            var a = await _context.Affiliates
                .Include(a => a.Company)
                .Include(a => a.Dependents)
                .Include(a => a.ServicePlan)
                .FirstOrDefaultAsync(a => a.Identification == identification);

            if (a == null)
                return NotFound(new { message = "No se encontró ningún titular con esa cédula." });

            return new AffiliateDto
            {
                Id = a.Id,
                AffiliateNumber = a.AffiliateNumber,
                FirstName = a.FirstName,
                LastName = a.LastName,
                Identification = a.Identification,
                Email = a.Email,
                Phone = a.Phone,
                Address = a.Address,
                Position = a.Position,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                CompanyId = a.CompanyId,
                CompanyName = a.Company != null ? a.Company.Name : "",
                DependentsCount = a.Dependents.Count,
                ServicePlanId = a.ServicePlanId,
                ServicePlanName = a.ServicePlan != null ? a.ServicePlan.Name : "",
                ServicePlanBasePrice = a.ServicePlan != null ? a.ServicePlan.BasePrice : 0,
                IncludedDependents = a.ServicePlan != null ? a.ServicePlan.IncludedDependents : 0,
                ExtraDependentPrice = a.ServicePlan != null ? a.ServicePlan.ExtraDependentPrice : 0,
                PlanStartDate = a.PlanStartDate,
                MonthlyAmount = a.ServicePlan == null ? 0 :
                    a.ServicePlan.BasePrice +
                    (Math.Max(0, a.Dependents.Count - a.ServicePlan.IncludedDependents) * a.ServicePlan.ExtraDependentPrice)
            };
        }

        // POST: api/Affiliate
        [HttpPost]
        [Authorize(Roles = "Administrator,Accountant")]
        public async Task<ActionResult<AffiliateDto>> PostAffiliate(CreateAffiliateDto dto)
        {
            // Validar que el plan exista y esté activo
            if (string.IsNullOrWhiteSpace(dto.Identification))
                return BadRequest(new { message = "La identificación es obligatoria." });

            var companyError = await ValidateCompany(dto.CompanyId);
            if (companyError is not null)
                return BadRequest(new { message = companyError });

            var plan = await _context.ServicePlans.FindAsync(dto.ServicePlanId);
            if (plan == null || !plan.IsActive)
                return BadRequest(new { message = "El plan seleccionado no existe o está inactivo." });

            // Generar número de afiliado automáticamente
            var count = await _context.Affiliates.CountAsync();
            var affiliateNumber = $"AF-{DateTime.UtcNow.Year}-{String.Format("{0:000}", count + 1)}";

            var affiliate = new Affiliate
            {
                AffiliateNumber = affiliateNumber,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Identification = dto.Identification.Trim(),
                Email = dto.Email,
                Phone = dto.Phone,
                Address = dto.Address,
                Position = dto.Position,
                IsActive = dto.IsActive,
                CompanyId = dto.CompanyId,
                ServicePlanId = dto.ServicePlanId,
                PlanStartDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            _context.Affiliates.Add(affiliate);
            var fieldError = await _fieldValues.PrepareSave(FieldScope.Affiliate, affiliate, null, dto);
            if (fieldError is not null)
                return BadRequest(new { message = fieldError });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                return Conflict(new { message = "La identificación o el número de afiliado ya están registrados." });
            }

            return CreatedAtAction(nameof(GetAffiliate), new { id = affiliate.Id }, new AffiliateDto
            {
                Id = affiliate.Id,
                AffiliateNumber = affiliate.AffiliateNumber,
                FirstName = affiliate.FirstName,
                LastName = affiliate.LastName,
                Identification = affiliate.Identification,
                Email = affiliate.Email,
                Phone = affiliate.Phone,
                Address = affiliate.Address,
                Position = affiliate.Position,
                IsActive = affiliate.IsActive,
                CreatedAt = affiliate.CreatedAt,
                CompanyId = affiliate.CompanyId,
                CompanyName = "",
                DependentsCount = 0,
                ServicePlanId = affiliate.ServicePlanId,
                ServicePlanName = plan.Name,
                ServicePlanBasePrice = plan.BasePrice,
                IncludedDependents = plan.IncludedDependents,
                ExtraDependentPrice = plan.ExtraDependentPrice,
                PlanStartDate = affiliate.PlanStartDate,
                MonthlyAmount = plan.BasePrice
            });
        }

        // PUT: api/Affiliate/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Administrator,Accountant")]
        public async Task<IActionResult> PutAffiliate(int id, CreateAffiliateDto dto)
        {
            var affiliate = await _context.Affiliates.FindAsync(id);

            if (affiliate == null)
                return NotFound();

            // Validar el plan
            if (string.IsNullOrWhiteSpace(dto.Identification))
                return BadRequest(new { message = "La identificación es obligatoria." });

            var companyError = await ValidateCompany(dto.CompanyId);
            if (companyError is not null)
                return BadRequest(new { message = companyError });

            var plan = await _context.ServicePlans.FindAsync(dto.ServicePlanId);
            if (plan == null || !plan.IsActive)
                return BadRequest(new { message = "El plan seleccionado no existe o está inactivo." });

            // Si cambió de plan, actualizar la fecha de inicio
            if (affiliate.ServicePlanId != dto.ServicePlanId)
            {
                affiliate.PlanStartDate = DateTime.UtcNow;
            }

            affiliate.FirstName = dto.FirstName;
            affiliate.LastName = dto.LastName;
            affiliate.Identification = dto.Identification.Trim();
            affiliate.Email = dto.Email;
            affiliate.Phone = dto.Phone;
            affiliate.Address = dto.Address;
            affiliate.Position = dto.Position;
            affiliate.IsActive = dto.IsActive;
            affiliate.CompanyId = dto.CompanyId;
            affiliate.ServicePlanId = dto.ServicePlanId;

            var fieldError = await _fieldValues.PrepareSave(FieldScope.Affiliate, affiliate, id, dto);
            if (fieldError is not null)
                return BadRequest(new { message = fieldError });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                return Conflict(new { message = "La identificación o el número de afiliado ya están registrados." });
            }

            return NoContent();
        }

        // DELETE: api/Affiliate/5
        private async Task<string?> ValidateCompany(int? companyId)
        {
            if (_companyMode == CompanyMode.Disabled)
                return companyId.HasValue ? "El módulo de compañías está deshabilitado." : null;

            if (!companyId.HasValue)
                return _companyMode == CompanyMode.Required ? "La empresa es obligatoria." : null;

            return await _context.Companies.AnyAsync(c => c.Id == companyId.Value)
                ? null
                : "La empresa indicada no existe.";
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Administrator,Accountant")]
        public async Task<IActionResult> DeleteAffiliate(int id)
        {
            var affiliate = await _context.Affiliates.FindAsync(id);

            if (affiliate == null)
                return NotFound();

            _context.Affiliates.Remove(affiliate);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
