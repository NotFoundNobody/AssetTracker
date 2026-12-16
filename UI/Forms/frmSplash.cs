using AssetTracker.Data;
using UI.Localization;
using Core.Interfaces;
using Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Services;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using UI.Logging;
using UI.Forms;

namespace UI
{
    public partial class frmSplash : Form
    {
        public frmSplash()
        {
            InitializeComponent();
            
                this.Shown += FrmSplash_Shown!;

            
            

        }
        private async void FrmSplash_Shown(object sender, EventArgs e)
        {
            await InitializeApp();
        }

        private async Task InitializeApp()
        {
            try
            {
            await Task.Run(async () =>
            {
                // Create Database Folder
                var dbFolder = Path.Combine(AppContext.BaseDirectory, "Database");
                Directory.CreateDirectory(dbFolder);

                var host = Host.CreateDefaultBuilder()
                    .ConfigureLogging(logging =>
                    {
                        logging.ClearProviders();
                        logging.AddProvider(new FileLoggerProvider());

                        // Keep EF SQL out of the log; warnings and errors only.
                        logging.AddFilter(
                            "Microsoft.EntityFrameworkCore",
                            LogLevel.Warning);
                    })
                    .ConfigureServices((context, services) =>
                    {
                        var connection = context.Configuration.GetConnectionString("DefaultConnection");

                        services.AddDbContext<AppDbContext>(options =>
                            options.UseSqlite(connection));
                        services.AddTransient<frmLogin>();
                        services.AddScoped<IAuthenticationService, AuthenticationService>();
                        services.AddScoped<IPersonService, PersonService>();
                        services.AddScoped<IDashboardService, DashboardService>();
                        services.AddScoped<IEquipmentService, EquipmentService>();
                        services.AddScoped<ITransactionService, TransactionService>();
                        services.AddScoped<ICategoryService, CategoryService>();
                        services.AddScoped<IReportService, ReportService>();
                        services.AddScoped<IUserService, UserService>();
                    })
                    .Build();

                Program.ServiceProvider = host.Services;

                using (var scope = host.Services.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    await db.Database.MigrateAsync();
                   

                    await SeedData.InitializeAsync(db);
                }
            });

            var mainForm = Program.ServiceProvider!.GetRequiredService<frmLogin>();
            this.Hide();
            mainForm.ShowDialog();
            this.Close();
            }
            catch (Exception ex)
            {
                // Startup failed: log it and tell the user, do not crash silently.
                Program.LogException(ex, "Startup");

                LocalizedMessageBox.Show(
                    "The app could not start.\n" +
                    "Details were written to the Logs folder.\n\n" +
                    ex.Message,
                    "AssetTracker",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                Close();
            }
        }
      
    }
}
