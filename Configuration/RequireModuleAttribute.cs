using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Genesis_Core_Api.Configuration;

public enum InstallationModule { Companies, Dependents }

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireModuleAttribute(InstallationModule module) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var profile = context.HttpContext.RequestServices
            .GetRequiredService<IOptions<InstallationOptions>>().Value;
        var enabled = module switch
        {
            InstallationModule.Companies => profile.Companies != CompanyMode.Disabled,
            InstallationModule.Dependents => profile.DependentsEnabled,
            _ => false
        };

        if (!enabled)
            context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
