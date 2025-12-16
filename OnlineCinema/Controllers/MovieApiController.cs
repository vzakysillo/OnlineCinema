using Microsoft.AspNetCore.Mvc;
using OnlineCinema.DbModels;
using OnlineCinema.Services;

namespace OnlineCinema.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class MovieApiController : ControllerBase
    {
        private readonly CinemaService _movieService;
        private readonly AzureBlobService _blobService;

        public MovieApiController(CinemaService movieService, AzureBlobService blobService)
        {
            _movieService = movieService;
            _blobService = blobService;
        }

        [HttpGet]
        public IActionResult GetMovies()
        {
            var movies = _movieService.GetAll();

            foreach (var movie in movies)
            {
                if (!string.IsNullOrEmpty(movie.Poster) && !movie.Poster.Contains("sig="))
                {
                    var fileName = Path.GetFileName(movie.Poster);
                    movie.Poster = _blobService.GetBlobSasUrl(fileName, "posters", 24);
                }
            }

            return Ok(movies);
        }
    }
}
