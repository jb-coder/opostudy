using OpoStudy.Infrastructure.Gradings;
using OpoStudy.Infrastructure.MockExams;
using OpoStudy.Infrastructure.Persistence;
using OpoStudy.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<OpoStudyDbContext>(
    "opostudy", configureDbContextOptions: OpoStudyDbContext.ApplyConventions);
builder.Services.AddGrading(builder.Configuration);
builder.Services.AddHostedService<GradingWorker>();
builder.Services.AddMockExamCleanup(builder.Configuration);
builder.Services.AddHostedService<MockExamCleanupWorker>();

var host = builder.Build();
host.Run();