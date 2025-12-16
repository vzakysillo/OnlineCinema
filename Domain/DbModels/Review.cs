using Microsoft.AspNetCore.Identity;
using OnlineCinema.DbModels;

namespace OnlineCinema.DbModels
{
    public class Review
    {
        public int Id { get; set; }

        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; } = null!;

        public string? Comment { get; set; }

        public int Stars { get; set; }
    }
}
