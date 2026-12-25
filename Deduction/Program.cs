using Deduction.Web.Services;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<DeductionDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

builder.Services.AddScoped<PaymentOrderParser>();
//builder.Services.AddScoped<PaymentOrderPurposeParser>();
builder.Services.AddScoped<PaymentOrderMatchingService>();

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
