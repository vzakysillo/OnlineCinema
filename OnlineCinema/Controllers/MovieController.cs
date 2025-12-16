using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OnlineCinema.DbModels;
using OnlineCinema.Services;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace OnlineCinema.Controllers
{
    public class MovieController : Controller
    {
        private readonly CinemaService _movieService;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly AzureBlobService _blobService;

        public MovieController(CinemaService movieService, UserManager<IdentityUser> userManager, AzureBlobService blobService)
        {
            _movieService = movieService;
            _userManager = userManager;
            _blobService = blobService;
        }

        // --- PRIVATE HELPER ---
        private string GetPosterUrl(string? poster)
        {
            if (string.IsNullOrEmpty(poster))
                return "/images/no-poster.png";

            try
            {
                var fileName = new Uri(poster).Segments.Last();
                return _blobService.GetBlobSasUrl(fileName);
            }
            catch
            {
                return poster;
            }
        }

        // GET: /Movie
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Movie/Details/5
        public IActionResult Details(int id)
        {
            var movie = _movieService.GetByIdWithGenre(id);
            if (movie == null) return NotFound();

            if (!string.IsNullOrEmpty(movie.Poster) && !movie.Poster.Contains("sig="))
            {
                var fileName = Path.GetFileName(movie.Poster);
                movie.Poster = _blobService.GetBlobSasUrl(fileName, "posters", 24);
            }

            return View(movie);
        }

        // POST: Add Review
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> AddReview(int movieId, string? comment, int stars)
        {
            if (stars < 1 || stars > 5)
                ModelState.AddModelError("Stars", "Оцінка має бути від 1 до 5");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Forbid();

            if (!ModelState.IsValid)
            {
                var movie = _movieService.GetByIdWithGenre(movieId);
                movie.Poster = GetPosterUrl(movie.Poster);
                return View("Details", movie);
            }

            var review = new Review
            {
                MovieId = movieId,
                UserId = user.Id,
                Comment = comment,
                Stars = stars
            };

            _movieService.AddReview(review);

            return RedirectToAction("Details", new { id = movieId });
        }

        // GET: Create Movie
        public IActionResult Create()
        {
            ViewBag.Genres = new SelectList(_movieService.GetAllGenres(), "Id", "Name");
            return View();
        }

        // POST: Create Movie
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Movie movie, IFormFile? posterFile)
        {
            if (movie.GenreId == 0)
            {
                ModelState.AddModelError("GenreId", "Потрібно вибрати жанр");
            }

            //if (ModelState.IsValid)
            {
                if (posterFile != null && posterFile.Length > 0)
                {
                    using var stream = posterFile.OpenReadStream();
                    await _blobService.UploadAsync(stream, posterFile.FileName, "posters");
                    movie.Poster = _blobService.GetBlobSasUrl(posterFile.FileName, "posters", 24);
                }

                _movieService.AddMovie(movie);
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Genres = new SelectList(_movieService.GetAllGenres(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        // GET: Edit Movie
        [Authorize(Roles = "Admin")]
        public IActionResult Edit(int id)
        {
            var movie = _movieService.GetById(id);
            if (movie == null)
                return NotFound();

            ViewData["Genres"] = new SelectList(_movieService.GetAllGenres(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        // POST: Edit Movie
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Movie movie)
        {
            if (id != movie.Id)
                return BadRequest();

            if (ModelState.IsValid)
            {
                _movieService.UpdateMovie(movie);
                return RedirectToAction(nameof(Index));
            }

            ViewData["Genres"] = new SelectList(_movieService.GetAllGenres(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        // GET: Delete Movie
        [Authorize(Roles = "Admin")]
        public IActionResult Delete(int id)
        {
            var movie = _movieService.GetById(id);
            if (movie == null)
                return NotFound();

            movie.Poster = GetPosterUrl(movie.Poster);
            return View(movie);
        }

        // POST: Delete Confirmed
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = _movieService.GetById(id);
            if (movie == null)
                return NotFound();

            if (!string.IsNullOrEmpty(movie.Poster))
            {
                try
                {
                    var uri = new Uri(movie.Poster);
                    var blobName = uri.Segments.Last();
                    await _blobService.DeleteAsync(blobName, "posters");
                }
                catch { }
            }

            _movieService.DeleteMovie(id);
            return RedirectToAction(nameof(Index));
        }
    }
}

