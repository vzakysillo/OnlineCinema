// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

<script>
    $(document).ready(function () {
        $.ajax({
            url: '/api/movieapi',
            type: 'GET',
            success: function (movies) {
                let container = $('#movies-container');
                container.empty();

                movies.forEach(movie => {
                    container.append(`
                        <div class="movie-card">
                            <h3>${movie.title}</h3>
                            <p><strong>Genre ID:</strong> ${movie.genreId}</p>
                            <p><strong>Release:</strong> ${movie.releaseDate}</p>
                            <p><strong>Rating:</strong> ${movie.rating}</p>
                            <p>${movie.description}</p>
                        </div>
                        <hr />
                    `);
                });
            },
            error: function () {
                alert('Failed to load movies.');
            }
        });
    });
</script>