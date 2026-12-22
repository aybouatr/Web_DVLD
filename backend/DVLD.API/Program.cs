using DVLD.API.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
    };
});
builder.Services.AddDvldServices(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(builder.Configuration["Frontend:Url"] ?? "http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddDvldSwagger();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "DVLD API - Swagger";
        options.SwaggerEndpoint("v1/swagger.json", "DVLD API v1");
        options.EnableTryItOutByDefault();
        options.DisplayRequestDuration();
    });
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", IResult (ILogger<Program> logger) =>
    {
        try
        {
            return Results.Ok(new { status = "ok" });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to execute the health endpoint.");
            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "Server error", detail: "An unexpected error occurred. Please try again later.");
        }
    })
    .ProducesProblem(StatusCodes.Status500InternalServerError);
app.MapControllers();

app.Run();
