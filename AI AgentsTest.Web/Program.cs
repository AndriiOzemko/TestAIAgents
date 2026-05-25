using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using AI_AgentsTest.Web;
using AI_AgentsTest.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure API base address (will be set from AppHost configuration)
var apiBaseAddress = builder.Configuration["ApiBaseAddress"] ?? "https://localhost:7195";
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseAddress) });

// Register Finance API service
builder.Services.AddScoped<FinanceApiService>();

await builder.Build().RunAsync();
