using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SmartBus.Application.Common.Interfaces;
using SmartBus.Domain.Entities;

namespace SmartBus.API.Endpoints;

public record SubmitReviewRequest(int Rating, string? Comment);

public record PublicReviewDto(string Name, int Rating, string Comment, DateTime CreatedAtUtc);

public record ReviewSummaryDto(double AverageRating, int TotalReviews, List<PublicReviewDto> Reviews);

public static class ReviewEndpoints
{
    public const int MaxCommentLength = 500;

    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reviews", GetReviews)
            .WithTags("Passenger Reviews")
            .WithSummary("Latest passenger reviews and the average rating (public)");

        app.MapPost("/api/passenger/reviews", SubmitReview)
            .RequireAuthorization("RequirePassengerRole")
            .WithTags("Passenger Reviews")
            .WithSummary("Add or update the signed-in passenger's review");

        return app;
    }

    public static async Task<IResult> GetReviews(IApplicationDbContext db)
    {
        var total = await db.PassengerReviews.CountAsync();
        var average = total == 0 ? 0 : await db.PassengerReviews.AverageAsync(r => (double)r.Rating);

        var latest = await db.PassengerReviews
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(30)
            .Select(r => new { r.Passenger!.FullName, r.Rating, r.Comment, r.CreatedAtUtc })
            .ToListAsync();

        var reviews = latest
            .Select(r => new PublicReviewDto(ShortName(r.FullName), r.Rating, r.Comment, r.CreatedAtUtc))
            .ToList();

        return Results.Ok(new ReviewSummaryDto(Math.Round(average, 1), total, reviews));
    }

    public static async Task<IResult> SubmitReview(SubmitReviewRequest request, ClaimsPrincipal user, IApplicationDbContext db)
    {
        if (!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var passengerId))
        {
            return Results.Unauthorized();
        }

        var comment = request.Comment?.Trim() ?? string.Empty;
        if (request.Rating is < 1 or > 5)
        {
            return Results.BadRequest(new { message = "Choose a rating from 1 to 5." });
        }
        if (comment.Length is 0 or > MaxCommentLength)
        {
            return Results.BadRequest(new { message = $"Write a comment of up to {MaxCommentLength} characters." });
        }

        var review = await db.PassengerReviews.FirstOrDefaultAsync(r => r.PassengerId == passengerId);
        if (review is null)
        {
            review = new PassengerReview { PassengerId = passengerId };
            db.PassengerReviews.Add(review);
        }

        review.Rating = request.Rating;
        review.Comment = comment;
        review.CreatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Thank you for your review." });
    }

    // Only the first name and last initial are made public.
    private static string ShortName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "Passenger",
            1 => parts[0],
            _ => $"{parts[0]} {parts[^1][0]}."
        };
    }
}
