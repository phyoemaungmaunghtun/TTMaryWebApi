using TTMaryWebAPI.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TTMaryWebAPI;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseOracle(builder.Configuration.GetConnectionString("DefaultConnection"))
//           .LogTo(Console.WriteLine, LogLevel.Information) // 🔍 Logs SQL to console
//           .EnableSensitiveDataLogging()); // Shows parameter values

builder.Services.Configure<SpacesOptions>(
    builder.Configuration.GetSection("DigitalOcean"));

builder.Services.AddSingleton<ISpacesService, SpacesService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            new MySqlServerVersion(new Version(8, 0, 3)) // ✅ Use your installed MySQL version
        )
        .LogTo(Console.WriteLine, LogLevel.Information) // 🔍 Logs SQL to console
        .EnableSensitiveDataLogging()); // Shows parameter values

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseMySql(
//        builder.Configuration.GetConnectionString("DefaultConnection"),
//        new MySqlServerVersion(new Version(8, 0, 3)),
//        mySqlOptions => mySqlOptions.EnableRetryOnFailure()  // <-- Enable retry here
//    )
//    .LogTo(Console.WriteLine, LogLevel.Information)
//    .EnableSensitiveDataLogging()
//);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.UseSwagger();
    //app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
