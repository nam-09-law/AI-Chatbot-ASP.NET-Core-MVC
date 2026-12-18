
using AIServices.Models;
using AIServices.Services;
using AIServices.Data;
using Microsoft.EntityFrameworkCore;

namespace AIServices
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. Register MVC Services
            builder.Services.AddControllersWithViews();

            // 2. Configure SQL Server Database
            var connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Database connection string 'DefaultConnection' is missing."
                );
            }

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString)
            );

            // 3. Configure OpenAI Settings
            builder.Services.Configure<OpenAISettings>(
                builder.Configuration.GetSection("OpenAI")
            );

            // 4. Register AI Service using HttpClient
            builder.Services.AddHttpClient<IAIService, AIService>();

            var app = builder.Build();

            // 5. Configure Error Handling
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // 6. Configure HTTP Pipeline
            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            // 7. Default Route - Open Chatbot
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Chat}/{action=Index}/{id?}"
            );

            app.Run();
        }
    }
}
