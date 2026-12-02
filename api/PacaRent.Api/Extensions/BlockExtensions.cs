using Microsoft.EntityFrameworkCore;
using PacaRent.Infra.Data;

namespace PacaRent.Api.Extensions;

public static class BlockExtensions
{
    /// <summary>True jika salah satu pihak memblokir pihak lain (dua arah).</summary>
    public static Task<bool> IsBlockedBetweenAsync(this PacaRentDbContext db, Guid a, Guid b, CancellationToken ct) =>
        db.UserBlocks.AsNoTracking().AnyAsync(x => (x.BlockerId == a && x.BlockedId == b) || (x.BlockerId == b && x.BlockedId == a), ct);
}
