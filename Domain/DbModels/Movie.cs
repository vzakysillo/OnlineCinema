

namespace OnlineCinema.DbModels
{
    public class Movie
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime ReleaseDate { get; set; }

        public int GenreId { get; set; }
        public Genre Genre { get; set; } = null!;

        public double Rating { get; set; }

        public string? Poster { get; set; }

        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
