using System.Text.Json.Serialization;
using Azure.Identity;
using Microsoft.PowerPlatform.Dataverse.Client;
using Web2Lead.Options;
using Web2Lead.Services;

var builder = WebApplication.CreateBuilder(args);

// Dataverse:ClientId / Dataverse:ClientSecret are never stored in appsettings*.json or committed
// to source control. Locally, they're read from a JSON file outside the repo (see README). In
// Azure, this pulls them from Key Vault instead, authenticating with the App Service's Managed
// Identity — no secret ever touches source control or an app setting.
if (builder.Environment.IsDevelopment())
{
    // Deliberately NOT SpecialFolder.MyDocuments: on machines with OneDrive Known Folder Move
    // enabled, "Documents" resolves to a OneDrive-synced path, which would silently upload this
    // secrets file to the cloud. UserProfile (C:\Users\<you>) is never redirected that way.
    var localSecretsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Secrets", "web2lead.secrets.json");
    builder.Configuration.AddJsonFile(localSecretsPath, optional: true, reloadOnChange: true);
}
else
{
    var keyVaultUri = builder.Configuration["KeyVault:Uri"];
    if (!string.IsNullOrWhiteSpace(keyVaultUri))
    {
        builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
    }
}

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<DataverseOptions>(builder.Configuration.GetSection(DataverseOptions.SectionName));

// Wrapped in Lazy<T> so the (expensive) OAuth connection to Dataverse is only established the
// first time a request actually needs it, not while ASP.NET Core is resolving the controller's
// constructor dependency graph — otherwise a bad/unreachable Dataverse config would 500 every
// request, including ones that should short-circuit on model validation before ever touching Dataverse.
builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataverseOptions>>().Value;
    var logger = sp.GetRequiredService<ILogger<ServiceClient>>();
    return new Lazy<IOrganizationServiceAsync2>(
        () => new ServiceClient(new Uri(options.Url), options.ClientId, options.ClientSecret, useUniqueInstance: true, logger));
});

builder.Services.AddScoped<IDataverseLeadService, DataverseLeadService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
