using EventBooking.Api.Infrastructure;
using EventBooking.Api.Services.EventService;
using EventBooking.Api.Services.SeatService;
using EventBooking.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
// Scoped, not singleton: EfEventService depends on the scoped AppDbContext (avoids a captive dependency).
builder.Services.AddScoped<IEventService, EfEventService>();
builder.Services.AddScoped<ISeatService, EfSeatService>();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    await DevDataSeeder.SeedAsync(db, time);
}

// Wrap the middleware and endpoints below so their unhandled exceptions become ProblemDetails responses.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
