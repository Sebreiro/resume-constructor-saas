using Microsoft.AspNetCore.Builder;
using ResumeConstructor.Core.API;
using ResumeConstructor.Core.Application;
using ResumeConstructor.Core.CompositionRoot.Hosting;
using ResumeConstructor.Core.DAL;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args: args);
builder.Services.AddApi();
builder.Services.AddApplication();
builder.Services.AddDal(configuration: builder.Configuration, contentRootPath: builder.Environment.ContentRootPath);

WebApplication app = builder.Build();
HostingLog.ServiceStarting(logger: app.Logger, environment: app.Environment.EnvironmentName);
app.UseApi();
await app.RunAsync();
