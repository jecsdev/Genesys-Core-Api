using Microsoft.Extensions.Options;
using Genesis_Core_Api.CustomFields;
using ClosedXML.Excel;
using Genesis_Core_Api.Data;
using Genesis_Core_Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Genesis_Core_Api.Configuration;

namespace Genesis_Core_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportController : ControllerBase
    {
        private readonly AppDbContext _context;

        private readonly InstallationOptions _installation;

        public ReportController(AppDbContext context, IOptions<InstallationOptions> installation)
        {
            _context = context;
            _installation = installation.Value;
        }

        // GET: api/report/companies
        [HttpGet("companies")]
        [RequireModule(InstallationModule.Companies)]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetCompaniesReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var companies = await (await filters.Apply(_context.Companies, FieldScope.Company, fieldFilters))
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Empresas");

                    ws.Cell(1, 1).Value = "ID";
                    ws.Cell(1, 2).Value = "Nombre";
                    ws.Cell(1, 3).Value = "RNC";
                    ws.Cell(1, 4).Value = "Teléfono";
                    ws.Cell(1, 5).Value = "Dirección";
                    ws.Cell(1, 6).Value = "Estado";
                    ws.Cell(1, 7).Value = "Fecha Registro";

                    var headerRange = ws.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int i = 0; i < companies.Count; i++)
                    {
                        var c = companies[i];
                        var row = i + 2;
                        ws.Cell(row, 1).Value = c.Id;
                        ws.Cell(row, 2).Value = c.Name;
                        ws.Cell(row, 3).Value = c.Rnc;
                        ws.Cell(row, 4).Value = c.Phone;
                        ws.Cell(row, 5).Value = c.Address;
                        ws.Cell(row, 6).Value = c.IsActive ? "Activa" : "Inactiva";
                        ws.Cell(row, 7).Value = c.CreatedAt.ToString("dd/MM/yyyy");

                        if (i % 2 == 1)
                            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                    }

                    await export.AddColumns<Company>(ws, FieldScope.Company, companies.Select(record => record.Id).ToArray(), 8);
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"empresas_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/affiliates
        [HttpGet("affiliates")]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetAffiliatesReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var affiliates = await (await filters.Apply(_context.Affiliates, FieldScope.Affiliate, fieldFilters))
                    .AsNoTracking()
                    .Include(a => a.Company)
                    .Include(a => a.Dependents)
                    .OrderBy(a => a.LastName)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Titulares");

                    ws.Cell(1, 1).Value = "Nº Afiliado";
                    ws.Cell(1, 2).Value = "Nombre";
                    ws.Cell(1, 3).Value = "Apellido";
                    ws.Cell(1, 4).Value = _installation.IdentificationLabel;
                    ws.Cell(1, 5).Value = "Email";
                    ws.Cell(1, 6).Value = "Teléfono";
                    ws.Cell(1, 7).Value = "Empresa";
                    ws.Cell(1, 8).Value = "Cargo";
                    ws.Cell(1, 9).Value = "Dependientes";
                    ws.Cell(1, 10).Value = "Estado";
                    ws.Cell(1, 11).Value = "Fecha Registro";

                    var headerRange = ws.Range(1, 1, 1, 11);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int i = 0; i < affiliates.Count; i++)
                    {
                        var a = affiliates[i];
                        var row = i + 2;
                        ws.Cell(row, 1).Value = a.AffiliateNumber;
                        ws.Cell(row, 2).Value = a.FirstName;
                        ws.Cell(row, 3).Value = a.LastName;
                        ws.Cell(row, 4).Value = a.Identification;
                        ws.Cell(row, 5).Value = a.Email;
                        ws.Cell(row, 6).Value = a.Phone;
                        ws.Cell(row, 7).Value = a.Company?.Name ?? "";
                        ws.Cell(row, 8).Value = a.Position;
                        ws.Cell(row, 9).Value = a.Dependents.Count;
                        ws.Cell(row, 10).Value = a.IsActive ? "Activo" : "Inactivo";
                        ws.Cell(row, 11).Value = a.CreatedAt.ToString("dd/MM/yyyy");

                        if (i % 2 == 1)
                            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                    }

                    await export.AddColumns<Affiliate>(ws, FieldScope.Affiliate, affiliates.Select(record => record.Id).ToArray(), 12);
                    if (!_installation.DependentsEnabled) ws.Column(9).Delete();
                    if (_installation.Companies == CompanyMode.Disabled) ws.Column(8).Delete();
                    if (_installation.Companies == CompanyMode.Disabled) ws.Column(7).Delete();
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"titulares_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/dependents
        [HttpGet("dependents")]
        [RequireModule(InstallationModule.Dependents)]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetDependentsReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var dependents = await (await filters.Apply(_context.Dependents, FieldScope.Dependent, fieldFilters))
                    .AsNoTracking()
                    .Include(d => d.Affiliate)
                        .ThenInclude(a => a!.Company)
                    .OrderBy(d => d.LastName)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Dependientes");

                    ws.Cell(1, 1).Value = "Nº Dependiente";
                    ws.Cell(1, 2).Value = "Nombre";
                    ws.Cell(1, 3).Value = "Apellido";
                    ws.Cell(1, 4).Value = _installation.IdentificationLabel;
                    ws.Cell(1, 5).Value = "Parentesco";
                    ws.Cell(1, 6).Value = "Teléfono";
                    ws.Cell(1, 7).Value = "Titular";
                    ws.Cell(1, 8).Value = "Nº Afiliado";
                    ws.Cell(1, 9).Value = "Empresa";
                    ws.Cell(1, 10).Value = "Estado";
                    ws.Cell(1, 11).Value = "Fecha Registro";

                    var headerRange = ws.Range(1, 1, 1, 11);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int i = 0; i < dependents.Count; i++)
                    {
                        var d = dependents[i];
                        var row = i + 2;
                        ws.Cell(row, 1).Value = d.DependentNumber;
                        ws.Cell(row, 2).Value = d.FirstName;
                        ws.Cell(row, 3).Value = d.LastName;
                        ws.Cell(row, 4).Value = d.Identification;
                        ws.Cell(row, 5).Value = d.Relationship;
                        ws.Cell(row, 6).Value = d.Phone;
                        ws.Cell(row, 7).Value = d.Affiliate != null
                            ? $"{d.Affiliate.FirstName} {d.Affiliate.LastName}" : "";
                        ws.Cell(row, 8).Value = d.Affiliate?.AffiliateNumber ?? "";
                        ws.Cell(row, 9).Value = d.Affiliate?.Company?.Name ?? "";
                        ws.Cell(row, 10).Value = d.IsActive ? "Activo" : "Inactivo";
                        ws.Cell(row, 11).Value = d.CreatedAt.ToString("dd/MM/yyyy");

                        if (i % 2 == 1)
                            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                    }

                    await export.AddColumns<Dependent>(ws, FieldScope.Dependent, dependents.Select(record => record.Id).ToArray(), 12);
                    if (_installation.Companies == CompanyMode.Disabled) ws.Column(9).Delete();
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"dependientes_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/affiliates-by-company
        [HttpGet("affiliates-by-company")]
        [RequireModule(InstallationModule.Companies)]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetAffiliatesByCompanyReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var filteredIds = fieldFilters is null ? null : await (await filters.Apply(_context.Affiliates, FieldScope.Affiliate, fieldFilters)).Select(record => record.Id).ToHashSetAsync();
                var companies = await _context.Companies
                    .AsNoTracking()
                    .Include(c => c.Affiliates)
                        .ThenInclude(a => a.Dependents)
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Titulares por Empresa");

                    ws.Cell(1, 1).Value = "Empresa";
                    ws.Cell(1, 2).Value = "Nº Afiliado";
                    ws.Cell(1, 3).Value = "Nombre Completo";
                    ws.Cell(1, 4).Value = _installation.IdentificationLabel;
                    ws.Cell(1, 5).Value = "Cargo";
                    ws.Cell(1, 6).Value = "Dependientes";
                    ws.Cell(1, 7).Value = "Estado";

                    var headerRange = ws.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    var ids = new List<int>();
                    int row = 2;
                    foreach (var company in companies)
                    {
                        foreach (var a in company.Affiliates.OrderBy(a => a.LastName))
                        {
                            if (filteredIds is not null && !filteredIds.Contains(a.Id)) continue;
                            ids.Add(a.Id);
                            ws.Cell(row, 1).Value = company.Name;
                            ws.Cell(row, 2).Value = a.AffiliateNumber;
                            ws.Cell(row, 3).Value = $"{a.FirstName} {a.LastName}";
                            ws.Cell(row, 4).Value = a.Identification;
                            ws.Cell(row, 5).Value = a.Position;
                            ws.Cell(row, 6).Value = a.Dependents.Count;
                            ws.Cell(row, 7).Value = a.IsActive ? "Activo" : "Inactivo";

                            if (row % 2 == 1)
                                ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                            row++;
                        }
                    }

                    await export.AddColumns<Affiliate>(ws, FieldScope.Affiliate, ids, 8);
                    if (!_installation.DependentsEnabled) ws.Column(6).Delete();
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"titulares_por_empresa_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/payments
        [HttpGet("payments")]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetPaymentsReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var payments = await (await filters.Apply(_context.AffiliatePayments, FieldScope.AffiliatePayment, fieldFilters))
                    .AsNoTracking()
                    .Include(p => p.Affiliate)
                        .ThenInclude(a => a!.Company)
                    .OrderByDescending(p => p.PaymentDate)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Pagos");

                    ws.Cell(1, 1).Value = "ID";
                    ws.Cell(1, 2).Value = "Nº Afiliado";
                    ws.Cell(1, 3).Value = "Nombre Completo";
                    ws.Cell(1, 4).Value = "Empresa";
                    ws.Cell(1, 5).Value = "Fecha Pago";
                    ws.Cell(1, 6).Value = "Fecha Vencimiento";
                    ws.Cell(1, 7).Value = "Monto";
                    ws.Cell(1, 8).Value = "Método de Pago";
                    ws.Cell(1, 9).Value = "Nº Referencia";
                    ws.Cell(1, 10).Value = "Estado";
                    ws.Cell(1, 11).Value = "Notas";

                    var headerRange = ws.Range(1, 1, 1, 11);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int i = 0; i < payments.Count; i++)
                    {
                        var p = payments[i];
                        var row = i + 2;
                        ws.Cell(row, 1).Value = p.Id;
                        ws.Cell(row, 2).Value = p.Affiliate?.AffiliateNumber ?? "";
                        ws.Cell(row, 3).Value = p.Affiliate != null ? $"{p.Affiliate.FirstName} {p.Affiliate.LastName}" : "";
                        ws.Cell(row, 4).Value = p.Affiliate?.Company?.Name ?? "";
                        ws.Cell(row, 5).Value = p.PaymentDate.ToString("dd/MM/yyyy");
                        ws.Cell(row, 6).Value = p.DueDate.ToString("dd/MM/yyyy");
                        ws.Cell(row, 7).Value = (double)p.Amount;
                        ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0.00";
                        ws.Cell(row, 8).Value = p.PaymentMethod;
                        ws.Cell(row, 9).Value = p.ReferenceNumber ?? "";
                        ws.Cell(row, 10).Value = p.Status switch
                        {
                            PaymentStatus.Paid => "Pagado",
                            PaymentStatus.Overdue => "Vencido",
                            _ => "Pendiente"
                        };
                        ws.Cell(row, 11).Value = p.Notes ?? "";

                        if (i % 2 == 1)
                            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                    }

                    await export.AddColumns<AffiliatePayment>(ws, FieldScope.AffiliatePayment, payments.Select(record => record.Id).ToArray(), 12);
                    if (_installation.Companies == CompanyMode.Disabled) ws.Column(4).Delete();
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"pagos_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/payments-by-status
        [HttpGet("payments-by-status")]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetPaymentsByStatusReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var payments = await (await filters.Apply(_context.AffiliatePayments, FieldScope.AffiliatePayment, fieldFilters))
                    .AsNoTracking()
                    .Include(p => p.Affiliate)
                        .ThenInclude(a => a!.Company)
                    .OrderBy(p => p.Status)
                        .ThenByDescending(p => p.PaymentDate)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Pagos por Estado");

                    ws.Cell(1, 1).Value = "Estado";
                    ws.Cell(1, 2).Value = "Nº Afiliado";
                    ws.Cell(1, 3).Value = "Nombre Completo";
                    ws.Cell(1, 4).Value = "Empresa";
                    ws.Cell(1, 5).Value = "Fecha Pago";
                    ws.Cell(1, 6).Value = "Fecha Vencimiento";
                    ws.Cell(1, 7).Value = "Monto";
                    ws.Cell(1, 8).Value = "Método de Pago";
                    ws.Cell(1, 9).Value = "Nº Referencia";
                    ws.Cell(1, 10).Value = "Notas";

                    var headerRange = ws.Range(1, 1, 1, 10);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int i = 0; i < payments.Count; i++)
                    {
                        var p = payments[i];
                        var row = i + 2;
                        ws.Cell(row, 1).Value = p.Status switch
                        {
                            PaymentStatus.Paid => "Pagado",
                            PaymentStatus.Overdue => "Vencido",
                            _ => "Pendiente"
                        };
                        ws.Cell(row, 2).Value = p.Affiliate?.AffiliateNumber ?? "";
                        ws.Cell(row, 3).Value = p.Affiliate != null ? $"{p.Affiliate.FirstName} {p.Affiliate.LastName}" : "";
                        ws.Cell(row, 4).Value = p.Affiliate?.Company?.Name ?? "";
                        ws.Cell(row, 5).Value = p.PaymentDate.ToString("dd/MM/yyyy");
                        ws.Cell(row, 6).Value = p.DueDate.ToString("dd/MM/yyyy");
                        ws.Cell(row, 7).Value = (double)p.Amount;
                        ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0.00";
                        ws.Cell(row, 8).Value = p.PaymentMethod;
                        ws.Cell(row, 9).Value = p.ReferenceNumber ?? "";
                        ws.Cell(row, 10).Value = p.Notes ?? "";

                        if (i % 2 == 1)
                            ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                    }

                    await export.AddColumns<AffiliatePayment>(ws, FieldScope.AffiliatePayment, payments.Select(record => record.Id).ToArray(), 11);
                    if (_installation.Companies == CompanyMode.Disabled) ws.Column(4).Delete();
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"pagos_por_estado_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        // GET: api/report/payments-by-company
        [HttpGet("payments-by-company")]
        [RequireModule(InstallationModule.Companies)]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetPaymentsByCompanyReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var filteredIds = fieldFilters is null ? null : await (await filters.Apply(_context.AffiliatePayments, FieldScope.AffiliatePayment, fieldFilters)).Select(record => record.Id).ToHashSetAsync();
                var companies = await _context.Companies
                    .AsNoTracking()
                    .Include(c => c.Affiliates)
                        .ThenInclude(a => a.Payments)
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                byte[] content;
                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Pagos por Empresa");

                    ws.Cell(1, 1).Value = "Empresa";
                    ws.Cell(1, 2).Value = "Nº Afiliado";
                    ws.Cell(1, 3).Value = "Nombre Completo";
                    ws.Cell(1, 4).Value = "Fecha Pago";
                    ws.Cell(1, 5).Value = "Fecha Vencimiento";
                    ws.Cell(1, 6).Value = "Monto";
                    ws.Cell(1, 7).Value = "Método de Pago";
                    ws.Cell(1, 8).Value = "Nº Referencia";
                    ws.Cell(1, 9).Value = "Estado";
                    ws.Cell(1, 10).Value = "Notas";

                    var headerRange = ws.Range(1, 1, 1, 10);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F0A500");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    var ids = new List<int>();
                    int row = 2;
                    foreach (var company in companies)
                    {
                        foreach (var a in company.Affiliates.OrderBy(a => a.LastName))
                        {
                            foreach (var p in a.Payments.OrderByDescending(p => p.PaymentDate))
                            {
                                if (filteredIds is not null && !filteredIds.Contains(p.Id)) continue;
                                ids.Add(p.Id);
                                ws.Cell(row, 1).Value = company.Name;
                                ws.Cell(row, 2).Value = a.AffiliateNumber;
                                ws.Cell(row, 3).Value = $"{a.FirstName} {a.LastName}";
                                ws.Cell(row, 4).Value = p.PaymentDate.ToString("dd/MM/yyyy");
                                ws.Cell(row, 5).Value = p.DueDate.ToString("dd/MM/yyyy");
                                ws.Cell(row, 6).Value = (double)p.Amount;
                                ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                                ws.Cell(row, 7).Value = p.PaymentMethod;
                                ws.Cell(row, 8).Value = p.ReferenceNumber ?? "";
                                ws.Cell(row, 9).Value = p.Status switch
                                {
                                    PaymentStatus.Paid => "Pagado",
                                    PaymentStatus.Overdue => "Vencido",
                                    _ => "Pendiente"
                                };
                                ws.Cell(row, 10).Value = p.Notes ?? "";

                                if (row % 2 == 1)
                                    ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F9FAFB");
                                row++;
                            }
                        }
                    }

                    await export.AddColumns<AffiliatePayment>(ws, FieldScope.AffiliatePayment, ids, 11);
                    ws.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    content = stream.ToArray();
                }

                return File(content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"pagos_por_empresa_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, detail = ex.StackTrace });
            }
        }

        [HttpGet("plans")]
        [Authorize(Roles = "Administrator, Accountant")]
        public async Task<IActionResult> GetPlansReport(string? fieldFilters, [FromServices] FieldFilters filters, [FromServices] FieldExport export)
        {
            try
            {
                var plans = await (await filters.Apply(_context.ServicePlans, FieldScope.ServicePlan, fieldFilters))
                    .AsNoTracking().OrderBy(plan => plan.Name).ToListAsync();
                using var workbook = new XLWorkbook();
                var sheet = workbook.Worksheets.Add("Planes");
                string[] headings = ["Nombre", "Descripción", "Precio base", "Dependientes incluidos", "Precio extra", "Activo"];
                for (var col = 0; col < headings.Length; col++)
                {
                    sheet.Cell(1, col + 1).Value = headings[col];
                    sheet.Cell(1, col + 1).Style.Font.Bold = true;
                }
                for (var index = 0; index < plans.Count; index++)
                {
                    var plan = plans[index];
                    var row = index + 2;
                    sheet.Cell(row, 1).Value = plan.Name;
                    sheet.Cell(row, 2).Value = plan.Description;
                    sheet.Cell(row, 3).Value = (double)plan.BasePrice;
                    sheet.Cell(row, 4).Value = plan.IncludedDependents;
                    sheet.Cell(row, 5).Value = (double)plan.ExtraDependentPrice;
                    sheet.Cell(row, 6).Value = plan.IsActive ? "Sí" : "No";
                }
                await export.AddColumns<ServicePlan>(sheet, FieldScope.ServicePlan, plans.Select(plan => plan.Id).ToArray(), 7);
                if (!_installation.DependentsEnabled) sheet.Columns(4, 5).Delete();
                sheet.Columns().AdjustToContents();
                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "planes.xlsx");
            }
            catch (Exception exception) when (FieldFilters.Invalid(exception))
            {
                return BadRequest(new { message = "Filtros de campos inválidos." });
            }
        }

    }
}
