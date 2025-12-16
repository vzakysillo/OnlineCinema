using Microsoft.AspNetCore.Mvc;
using OnlineCinema.DbModels;
using OnlineCinema.Services;

namespace OnlineCinema.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GenreApiController : ControllerBase
    {
        private readonly CinemaService _movieService;

        public GenreApiController(CinemaService movieService)
        {
            _movieService = movieService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<Genre>> GetGenres()
        {
            var genres = _movieService.GetAllGenres();
            return Ok(genres);
        }
    }
}
