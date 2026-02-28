using Microsoft.EntityFrameworkCore;
using abc.Hubs;
using abc.Data;


namespace abc
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<DatmonQRDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DatmonQR")));

            // Add services to the container.
            builder.Services.AddControllersWithViews()
            .AddJsonOptions(options =>
             {
                 options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                 options.JsonSerializerOptions.WriteIndented = true;
                 options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
             });

            // ✅ Thêm SignalR
            builder.Services.AddSignalR();
            builder.Services.AddSession();
            builder.Services.AddHttpContextAccessor(); // Thêm dòng này
            var app = builder.Build();

            //Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage(); // Chỉ hiển thị lỗi chi tiết khi đang dev
            }
            else
            {
                app.UseExceptionHandler("/Home/Error"); // Hiển thị trang lỗi user-friendly khi production
                app.UseHsts();
            }

            //app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseSession();
            

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Auth}/{action=Login}/{id?}");

            app.MapHub<OrderHub>("/orderHub");
            app.MapHub<TableHub>("/tableHub");
            app.Run();
        }
    }
}
