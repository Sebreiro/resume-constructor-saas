using Microsoft.AspNetCore.Builder;
using ResumeConstructor.Core.API;
using ResumeConstructor.Core.CompositionRoot.Hosting;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args: args);
builder.Services.AddApi();

WebApplication app = builder.Build();
HostingLog.ServiceStarting(logger: app.Logger, environment: app.Environment.EnvironmentName);
app.UseApi();
await app.RunAsync();
