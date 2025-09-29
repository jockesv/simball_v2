using Simball.v2.Models;
using Simball.v2.Services;

var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
        policy =>
        {
            policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
        });
});
builder.Services.AddSingleton<AiService>();
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/Player/setup", () =>
{
    return new TeamSetup
    {
        Name = "AI Dominator",
        PrimaryColor = new TeamColors { Jearsey = "#FF0000", Pants = "#FFFFFF", Socks = "#000000" },
        SecondaryColor = new TeamColors { Jearsey = "#FFFFFF", Pants = "#000000", Socks = "#FF0000" }
    };
});

app.MapPost("/Player/update", (GameStatusExtended gameStatus, AiService aiService) =>
{
    return aiService.GetInstructions(gameStatus);
});
app.UseCors(MyAllowSpecificOrigins);
app.Run();
