using Microsoft.EntityFrameworkCore;
using Restaurant_QR_Code.Hubs;
using abc.Data;

namespace Customer
{
    public class Program
    {
        public static void Main(string[] args)
        {

            var builder = WebApplication.CreateBuilder(args);


            builder.Services.AddDbContext<DatmonQRDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DatmonQR")));

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            //builder.Services.AddSignalR();
            //app.MapHub<OrderHub>("/orderHub");

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Customer}/{action=Menu}/{id?}");

            app.Run();
        }
    }
}
