using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineCinema.Context;
using OnlineCinema.Repository;
using OnlineCinema.Services;
using OnlineCinema.DbModels;

namespace OnlineCinema
{
    public class Program
    {
        //Адмінку видавать через бд

        public static void InitTestEntities(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            context.Database.EnsureCreated();

            var roles = new[] { "Admin", "User" };
            foreach (var role in roles)
            {
                if (!roleManager.RoleExistsAsync(role).Result)
                {
                    var result = roleManager.CreateAsync(new IdentityRole(role)).Result;
                    if (!result.Succeeded)
                        throw new Exception($"Failed to create role {role}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }

            if (!context.Genres.Any())
            {
                var genres = new List<Genre>
                {
                    new Genre { Name = "Action" },
                    new Genre { Name = "Drama" },
                    new Genre { Name = "Comedy" }
                };
                context.Genres.AddRange(genres);
                context.SaveChanges();
            }

            if (!context.Movies.Any())
            {
                var action = context.Genres.First(g => g.Name == "Action");
                var drama = context.Genres.First(g => g.Name == "Drama");

                var movies = new List<Movie>
                {
                    new Movie
                    {
                        Title = "Inception",
                        Description = "A mind-bending thriller by Christopher Nolan.",
                        ReleaseDate = new DateTime(2010, 7, 16),
                        GenreId = action.Id,
                        Rating = 8.8,
                        Poster = "/posters/Inception.jpg"
                    },
                    new Movie
                    {
                        Title = "The Shawshank Redemption",
                        Description = "Hope is a dangerous thing.",
                        ReleaseDate = new DateTime(1994, 9, 22),
                        GenreId = drama.Id,
                        Rating = 9.3,
                        Poster = "/posters/ShawshankRedemption.jpg"
                    }
                };
                context.Movies.AddRange(movies);
                context.SaveChanges();
            }

        }


        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            //Register context services
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));



            //Register identity services
            builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 6;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.User.RequireUniqueEmail = true;
            })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            //Services connection
            builder.Services.AddScoped<EmailService>();
            builder.Services.AddScoped<CinemaService>();

            builder.Services.AddSingleton<AzureBlobService>();

            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
            });

            var app = builder.Build();

            //Init test entities
            //InitTestEntities(app.Services);

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Movie}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            var runPosterMigration = false;
            if (runPosterMigration)
            {
                using (var scope = app.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    try
                    {
                        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
                        logger.LogInformation("Starting posters migration...");

                        // вот здесь вместо await
                        var report = PosterMigrator
                            .MigratePostersAsync(services, deleteLocalAfterUpload: true)
                            .GetAwaiter().GetResult();

                        logger.LogInformation(
                            "Posters migration finished. Uploaded: {u}, UpdatedMovies: {m}, Failed: {f}",
                            report.UploadedFiles, report.UpdatedMovies, report.Failed.Count
                        );

                        foreach (var fail in report.Failed)
                            logger.LogWarning("Migration fail: {s}", fail);

                        // После успешного прогона — убери runPosterMigration = false или комментируй этот блок.
                    }
                    catch (Exception ex)
                    {
                        var logger2 = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
                        logger2.LogError(ex, "Ошибка при миграции постеров");
                    }
                }
            }


            app.Run();
        }
    }
}
