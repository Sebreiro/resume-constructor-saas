using Microsoft.AspNetCore.Builder;
using ResumeConstructor.Core.API;
using ResumeConstructor.Core.Application;
using ResumeConstructor.Core.CompositionRoot.Hosting;
using ResumeConstructor.Core.DAL;
using ResumeConstructor.Core.Integration.Google;
using ResumeConstructor.Core.Integration.GoogleStandIn;
using ResumeConstructor.Core.Integration.MailCatcher;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args: args);
builder.Logging.AddRequestLineFloor();
builder.Services.AddDal(configuration: builder.Configuration, contentRootPath: builder.Environment.ContentRootPath);
builder.Services.AddApplication();
builder.Services.AddMailCatcher();
builder.Services.AddGoogleStandIn();
builder.Services.AddGoogle();
builder.Services.AddApi();

WebApplication app = builder.Build();
HostingLog.ServiceStarting(logger: app.Logger, environment: app.Environment.EnvironmentName);
app.UseApi();
app.MapGoogleStandIn();
await app.RunAsync();
