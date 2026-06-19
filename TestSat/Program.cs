using TestSat.Contracts;
using TestSat.Services;
using TestSat.Services.Agents;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddOpenApi();

builder.Services.AddSingleton<IEvidenceRepository, InMemoryEvidenceRepository>();
builder.Services.AddSingleton<IWorkflowRepository, InMemoryWorkflowRepository>();
builder.Services.AddSingleton<IAuditLogRepository, InMemoryAuditLogRepository>();
builder.Services.AddSingleton<IRiskScoringService, DeterministicRiskScoringService>();
builder.Services.AddSingleton<IAiClient, StubAiClient>();

builder.Services.AddSingleton<IEvidenceIntakeAgent, EvidenceIntakeAgent>();
builder.Services.AddSingleton<IPolicyCheckAgent, PolicyCheckAgent>();
builder.Services.AddSingleton<IRiskAnalystAgent, RiskAnalystAgent>();
builder.Services.AddSingleton<IActionPlannerAgent, ActionPlannerAgent>();
builder.Services.AddSingleton<IWorkflowOrchestrator, SupervisorWorkflowOrchestrator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
