using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting; // IHostEnvironment
using OnlineCinema.Context;
using OnlineCinema.DbModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OnlineCinema.Services
{
    public static class PosterMigrator
    {
        public class Report
        {
            public int UploadedFiles { get; set; }
            public List<string> UploadedPaths { get; set; } = new();
            public List<string> Failed { get; set; } = new();
            public int UpdatedMovies { get; set; }
            public List<int> UpdatedMovieIds { get; set; } = new();
        }

        public static async Task<Report> MigratePostersAsync(IServiceProvider services, bool deleteLocalAfterUpload = false)
        {
            var report = new Report();

            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;

            var logger = provider.GetService<ILoggerFactory>()?.CreateLogger("PosterMigrator");
            var env = provider.GetRequiredService<IHostEnvironment>();
            var blobService = provider.GetRequiredService<AzureBlobService>();
            var db = provider.GetRequiredService<AppDbContext>();

            var webRoot = Path.Combine(env.ContentRootPath, "wwwroot");
            var postersFolder = Path.Combine(webRoot, "posters");

            if (!Directory.Exists(postersFolder))
            {
                logger?.LogWarning("Папка wwwroot/posters не найдена: {path}", postersFolder);
                return report;
            }

            var files = Directory.GetFiles(postersFolder, "*.*", SearchOption.TopDirectoryOnly);
            logger?.LogInformation("Найдено {n} файлов в {path}", files.Length, postersFolder);

            var movies = db.Movies.ToList();

            static string ExtractLocalFileName(string posterValue)
            {
                if (string.IsNullOrWhiteSpace(posterValue)) return string.Empty;
                if (posterValue.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    posterValue.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    return string.Empty;
                return Path.GetFileName(posterValue);
            }

            var localNameToMovieIds = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in movies)
            {
                var name = ExtractLocalFileName(m.Poster ?? "");
                if (!string.IsNullOrEmpty(name))
                {
                    if (!localNameToMovieIds.TryGetValue(name, out var list))
                    {
                        list = new List<int>();
                        localNameToMovieIds[name] = list;
                    }
                    list.Add(m.Id);
                }
            }

            foreach (var path in files)
            {
                var fileName = Path.GetFileName(path);
                try
                {
                    var blobUrl = await blobService.UploadFileAsync(path, fileName, "posters");
                    report.UploadedFiles++;
                    report.UploadedPaths.Add(blobUrl);
                    logger?.LogInformation("Uploaded {file} -> {url}", fileName, blobUrl);

                    if (localNameToMovieIds.TryGetValue(fileName, out var movieIds))
                    {
                        foreach (var id in movieIds)
                        {
                            var movie = db.Movies.Find(id);
                            if (movie != null)
                            {
                                movie.Poster = blobUrl;
                                report.UpdatedMovieIds.Add(movie.Id);
                                report.UpdatedMovies++;
                                logger?.LogInformation("Updated Movie.Id={id} Poster -> {url}", movie.Id, blobUrl);
                            }
                        }
                        await db.SaveChangesAsync();
                    }

                    if (deleteLocalAfterUpload)
                    {
                        try
                        {
                            File.Delete(path);
                            logger?.LogInformation("Удалён локальный файл {path}", path);
                        }
                        catch (Exception ex)
                        {
                            logger?.LogWarning(ex, "Не удалось удалить {path}", path);
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger?.LogError(ex, "Ошибка при загрузке {file}", path);
                    report.Failed.Add($"{path} -> {ex.Message}");
                }
            }

            return report;
        }
    }
}
