using OnlineCinema.DbModels;
using OnlineCinema.Repository;
using Microsoft.EntityFrameworkCore;

namespace OnlineCinema.Services
{
    public class CinemaService
    {
        private readonly IRepository<Movie> _movieRepository;
        private readonly IRepository<Review> _reviewRepository;
        private readonly IRepository<Genre> _genreRepository;

        public CinemaService(IRepository<Movie> movieRepository, IRepository<Review> reviewRepository, IRepository<Genre> genreRepository)
        {
            _movieRepository = movieRepository;
            _reviewRepository = reviewRepository;
            _genreRepository = genreRepository;
        }

        public void AddProduct(Movie pr)
        {
            _movieRepository.Create(pr);
        }

        public IEnumerable<Movie> GetAll()
        {
            return _movieRepository.GetAll();
        }

        public Movie? GetById(int id)
        {
            return _movieRepository.Get(id);
        }

        public void UpdateMovie(Movie updatedMovie)
        {
            var movie = _movieRepository.Get(updatedMovie.Id);
            if (movie == null) return;

            movie.Title = updatedMovie.Title;
            movie.Description = updatedMovie.Description;
            movie.ReleaseDate = updatedMovie.ReleaseDate;
            movie.GenreId = updatedMovie.GenreId;
            movie.Rating = updatedMovie.Rating;

            _movieRepository.Update(movie);
        }

        public void DeleteMovie(int id)
        {
            _movieRepository.Delete(id);
        }

        public Movie? GetByIdWithGenre(int id)
        {
            return _movieRepository
                .GetAllQuery()
                .Include(m => m.Genre)
                .Include(m => m.Reviews)
                    .ThenInclude(r => r.User)
                .FirstOrDefault(m => m.Id == id);
        }

        public void AddReview(Review review)
        {
            _reviewRepository.Create(review);
        }

        public IEnumerable<Genre> GetAllGenres()
        {
            return _genreRepository.GetAll();
        }

        public void AddMovie(Movie movie)
        {
            _movieRepository.Create(movie);
        }

        public void AddGenre(Genre genre)
        {
            _genreRepository.Create(genre);
        }
    }
}
