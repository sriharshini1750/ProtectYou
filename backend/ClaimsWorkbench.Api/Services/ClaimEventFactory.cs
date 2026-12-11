using System.Globalization;
using System.Text.RegularExpressions;
using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.Services;

public static partial class ClaimEventFactory
{
    public static ClaimEvent Create(string claimId, ClaimEventType type, string description, string actorId,
        string? fromValue = null, string? toValue = null) => new()
    {
        Id = Guid.NewGuid().ToString(),
        ClaimId = claimId,
        Type = type,
        Description = description,
        FromValue = fromValue,
        ToValue = toValue,
        ActorId = actorId,
        OccurredAt = DateTime.UtcNow,
    };

    // "AssignedToRepairer" -> "Assigned To Repairer"
    public static string Humanize<TEnum>(TEnum value) where TEnum : struct, Enum
        => CapitalBoundary().Replace(value.ToString(), "$1 $2");

    public static string Money(decimal? amount, string? currency)
        => amount is null ? "none" : $"{currency} {amount.Value.ToString("N2", CultureInfo.InvariantCulture)}".Trim();

    [GeneratedRegex("([a-z])([A-Z])")]
    private static partial Regex CapitalBoundary();
}
