using HeThongNopBai.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HeThongNopBai.Api.Endpoints;

public static class AssignmentEndpoints
{
    public static IEndpointRouteBuilder MapAssignmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/assignments", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
        {
            var assignments = await dbContext.Assignments
                .AsNoTracking()
                .Where(assignment => assignment.IsActive)
                .OrderBy(assignment => assignment.Id)
                .Select(assignment => new
                {
                    assignment.Id,
                    assignment.Title,
                    assignment.Description,
                    assignment.DueAtUtc,
                    assignment.MaxScore
                })
                .ToListAsync(cancellationToken);

            return Results.Ok(assignments);
        });

        return endpoints;
    }
}
