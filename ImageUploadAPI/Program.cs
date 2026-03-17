using ImageUploadAPI.Middleware;
using ImageUploadAPI.Services;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// ─── Services ────────────────────────────────────────────────────────────────

builder.Services.AddControllers();

// Register the image service via dependency injection (scoped lifetime).
builder.Services.AddScoped<IImageService, ImageService>();

// Allow Cross-Origin requests from any origin so the WPF client can reach the API
// even on a different port. Tighten this policy in production.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Increase the maximum allowed request body size (default 30 MB is fine but
// we set it explicitly to be clear about intent).
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(opt =>
{
    opt.MultipartBodyLengthLimit = 10 * 1024 * 1024; // 10 MB hard-limit at HTTP layer
});

// ─── Swagger / OpenAPI ───────────────────────────────────────────────────────

builder.Services.AddSwaggerGen();


// ─── App Pipeline ─────────────────────────────────────────────────────────────

var app = builder.Build();

// Global exception handler (catches everything other middleware doesn't).
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Image Upload API v1");
        c.RoutePrefix = string.Empty;   // Serve Swagger UI at the root URL.
    });
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();
