namespace Genesis_Core_Api.Configuration;

public enum CompanyMode { Required, Optional, Disabled }

public sealed class InstallationOptions
{
    public CompanyMode Companies { get; set; } = CompanyMode.Required;
    public string IdentificationLabel { get; set; } = "Cédula";
    public string[] WebOrigins { get; set; } = [];
    public bool DependentsEnabled { get; set; } = true;
}
