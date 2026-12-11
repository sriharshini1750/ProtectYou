using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.SqlRepository;

// Fills an empty database with demo data so a fresh clone runs with a realistic caseload.
// The generator uses a fixed seed, so every run produces the same claims.
public static class ClaimsDbSeeder
{
    private const string AdjusterId = "1750";
    private const string Market = "IN";
    private const string Currency = "INR";
    private const int GeneratedClaimCount = 100;
    private const int RandomSeed = 42;

    public static void Seed(ClaimsDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        db.Users.Add(new User
        {
            Id = AdjusterId,
            Name = "Sri Harshini Thammali",
            Email = "harshini@example.com",
            Username = "harshini",
            Password = "ChangeMe123",
            Market = Market,
            CreatedAt = new DateTime(2026, 12, 9),
        });

        var repairers = CreateRepairers();
        db.Repairers.AddRange(repairers);

        var claims = CreateOriginalClaims().Concat(GenerateClaims(repairers)).ToList();
        db.Claims.AddRange(claims);
        db.Events.AddRange(claims.SelectMany(c => CreateHistory(c, repairers)));

        db.SaveChanges();
    }

    private static List<Repairer> CreateRepairers() =>
    [
        Repairer("r1", "AutoFix Garage", ClaimType.Motor, "support@autofix.example.com"),
        Repairer("r2", "HomeRestore Services", ClaimType.Property, "help@homerestore.example.com"),
        Repairer("r3", "SpeedWheels Auto Care", ClaimType.Motor, "service@speedwheels.example.com"),
        Repairer("r4", "Metro Car Body Works", ClaimType.Motor, "desk@metrocarbody.example.com"),
        Repairer("r5", "Highway Motors Repair", ClaimType.Motor, "contact@highwaymotors.example.com"),
        Repairer("r6", "Precision Auto Glass", ClaimType.Motor, "book@precisionglass.example.com"),
        Repairer("r7", "BuildRight Home Repairs", ClaimType.Property, "jobs@buildright.example.com"),
        Repairer("r8", "AquaSeal Plumbing & Waterproofing", ClaimType.Property, "help@aquaseal.example.com"),
        Repairer("r9", "BrightSpark Electricals", ClaimType.Property, "service@brightspark.example.com"),
        Repairer("r10", "SafeNest Restoration", ClaimType.Property, "claims@safenest.example.com"),
    ];

    private static Repairer Repairer(string id, string name, ClaimType type, string email) => new()
    {
        Id = id,
        Name = name,
        Type = type,
        Market = Market,
        Email = email,
        Phone = $"+91-90000000{id[1..].PadLeft(2, '0')}",
    };

    private static List<Claim> CreateOriginalClaims() =>
    [
        Claim("c01", "CLM-1001", ClaimType.Motor, ClaimStatus.New, ClaimPriority.High, "POL-M-5001", "Ravi Kumar", new(2026, 11, 2), "Rear-end collision at traffic signal", 45000m, null, new(2026, 11, 3, 9, 0, 0)),
        Claim("c02", "CLM-1002", ClaimType.Property, ClaimStatus.New, ClaimPriority.Medium, "POL-P-6001", "Anita Sharma", new(2026, 11, 5), "Water damage from burst pipe in kitchen", 120000m, null, new(2026, 11, 6, 10, 30, 0)),
        Claim("c03", "CLM-1003", ClaimType.Motor, ClaimStatus.AssignedToRepairer, ClaimPriority.Medium, "POL-M-5002", "Suresh Reddy", new(2026, 11, 8), "Side mirror and door dent from parking incident", 18000m, "r1", new(2026, 11, 9, 11, 15, 0)),
        Claim("c04", "CLM-1004", ClaimType.Property, ClaimStatus.AssignedToRepairer, ClaimPriority.High, "POL-P-6002", "Meena Iyer", new(2026, 11, 10), "Roof leakage after heavy rain", 85000m, "r2", new(2026, 11, 11, 8, 45, 0)),
        Claim("c05", "CLM-1005", ClaimType.Motor, ClaimStatus.Approved, ClaimPriority.Low, "POL-M-5003", "Karthik Rao", new(2026, 10, 20), "Windshield crack from road debris", 9500m, "r1", new(2026, 10, 21, 9, 10, 0)),
        Claim("c06", "CLM-1006", ClaimType.Property, ClaimStatus.Approved, ClaimPriority.Medium, "POL-P-6003", "Divya Nair", new(2026, 10, 15), "Fire damage to living room curtains and sofa", 60000m, "r2", new(2026, 10, 16, 13, 0, 0)),
        Claim("c07", "CLM-1007", ClaimType.Motor, ClaimStatus.Revoked, ClaimPriority.Low, "POL-M-5004", "Arjun Mehta", new(2026, 9, 30), "Claim withdrawn by claimant", 22000m, null, new(2026, 10, 1, 10, 0, 0)),
        Claim("c08", "CLM-1008", ClaimType.Property, ClaimStatus.New, ClaimPriority.Low, "POL-P-6004", "Priya Singh", new(2026, 11, 18), "Broken window glass from storm", 12000m, null, new(2026, 11, 19, 9, 30, 0)),
        Claim("c09", "CLM-1009", ClaimType.Motor, ClaimStatus.AssignedToRepairer, ClaimPriority.High, "POL-M-5005", "Vikram Joshi", new(2026, 11, 22), "Front bumper and headlight damage in accident", 67000m, "r1", new(2026, 11, 23, 8, 0, 0)),
        Claim("c10", "CLM-1010", ClaimType.Property, ClaimStatus.Revoked, ClaimPriority.Medium, "POL-P-6005", "Lakshmi Pillai", new(2026, 9, 12), "Theft claim withdrawn after items recovered", 150000m, null, new(2026, 9, 13, 10, 20, 0)),
    ];

    private static Claim Claim(string id, string number, ClaimType type, ClaimStatus status, ClaimPriority priority,
        string policy, string claimant, DateTime incident, string description, decimal amount, string? repairerId,
        DateTime createdAt) => new()
    {
        Id = id,
        ClaimNumber = number,
        Type = type,
        Status = status,
        Priority = priority,
        Market = Market,
        Currency = Currency,
        PolicyNumber = policy,
        ClaimantName = claimant,
        ClaimantEmail = $"{claimant.ToLowerInvariant().Replace(' ', '.')}@example.com",
        IncidentDate = incident,
        Description = description,
        EstimatedAmount = amount,
        AssignedAdjusterId = AdjusterId,
        RepairerId = repairerId,
        CreatedAt = createdAt,
        UpdatedAt = createdAt,
    };

    private static IEnumerable<Claim> GenerateClaims(List<Repairer> repairers)
    {
        string[] firstNames = ["Aarav", "Vivaan", "Aditya", "Ishaan", "Rohan", "Kavya", "Ananya", "Diya", "Saanvi", "Meera", "Rahul", "Pooja", "Neha", "Arjun", "Sneha", "Kiran", "Manish", "Lakshmi", "Deepak", "Nisha", "Sanjay", "Asha", "Varun", "Rekha", "Gaurav"];
        string[] lastNames = ["Patel", "Sharma", "Iyer", "Nair", "Reddy", "Gupta", "Menon", "Das", "Rao", "Kapoor", "Joshi", "Bose", "Pillai", "Verma", "Shetty"];
        string[] motorIncidents = ["Side-swipe while changing lanes", "Windscreen cracked by flying stone", "Parking lot scrape on rear bumper", "Hit a pothole, damaged front suspension", "Rear-ended at a toll plaza", "Flood water entered engine bay", "Vandalism: side mirrors broken", "Collision with a two-wheeler at a junction"];
        string[] propertyIncidents = ["Ceiling leak after heavy rain", "Short circuit damaged kitchen wiring", "Tree branch fell on the roof", "Burglary: broken door and window", "Fire damage in the store room", "Seepage damaging bedroom walls", "Storm blew off terrace sheets", "Overflowing water tank flooded the hall"];
        // Weighted so most of the caseload is still open, as in a real queue.
        ClaimStatus[] statuses = [ClaimStatus.New, ClaimStatus.New, ClaimStatus.New, ClaimStatus.New, ClaimStatus.AssignedToRepairer, ClaimStatus.AssignedToRepairer, ClaimStatus.AssignedToRepairer, ClaimStatus.Approved, ClaimStatus.Approved, ClaimStatus.Revoked];
        ClaimPriority[] priorities = [ClaimPriority.Low, ClaimPriority.Medium, ClaimPriority.High];

        var random = new Random(RandomSeed);
        var now = new DateTime(2026, 12, 11, 9, 0, 0);

        for (var i = 0; i < GeneratedClaimCount; i++)
        {
            var n = 11 + i;
            var type = random.Next(2) == 0 ? ClaimType.Motor : ClaimType.Property;
            var status = statuses[random.Next(statuses.Length)];
            var claimant = $"{firstNames[random.Next(firstNames.Length)]} {lastNames[random.Next(lastNames.Length)]}";
            var incident = now.Date.AddDays(-random.Next(2, 121));
            var created = incident.AddDays(random.Next(0, 4)).AddHours(random.Next(8, 18));
            var updated = created.AddDays(random.Next(0, 21)).AddMinutes(random.Next(0, 601));
            if (updated > now) updated = now;
            var amount = type == ClaimType.Property ? random.Next(50, 2501) * 100m : random.Next(30, 1501) * 100m;
            var incidents = type == ClaimType.Motor ? motorIncidents : propertyIncidents;

            string? repairerId = null;
            if (status is ClaimStatus.AssignedToRepairer or ClaimStatus.Approved)
            {
                var candidates = repairers.Where(r => r.Type == type).ToList();
                repairerId = candidates[random.Next(candidates.Count)].Id;
            }

            var claim = Claim($"c{n:D3}", $"CLM-{1000 + n}", type, status, priorities[random.Next(priorities.Length)],
                $"POL-{type.ToString()[0]}-{7000 + n}", claimant, incident, incidents[random.Next(incidents.Length)],
                amount, repairerId, created);
            claim.ClaimantEmail = $"{claimant.ToLowerInvariant().Replace(' ', '.')}{n}@example.com";
            claim.UpdatedAt = updated;
            yield return claim;
        }
    }

    // Rebuilds a plausible history that ends in the claim's current status.
    private static IEnumerable<ClaimEvent> CreateHistory(Claim claim, List<Repairer> repairers)
    {
        var at = claim.CreatedAt;
        yield return Event(claim, ClaimEventType.ClaimCreated, "Claim registered", null, null, at);

        if (claim.Status == ClaimStatus.Revoked)
        {
            yield return Event(claim, ClaimEventType.StatusChanged, "Status changed from New to Revoked",
                nameof(ClaimStatus.New), nameof(ClaimStatus.Revoked), Later(claim, ref at));
            yield break;
        }

        if (claim.RepairerId is null)
        {
            yield break;
        }

        var repairerName = repairers.First(r => r.Id == claim.RepairerId).Name;
        yield return Event(claim, ClaimEventType.RepairerAssigned, $"Repairer set to {repairerName}",
            null, claim.RepairerId, Later(claim, ref at));
        yield return Event(claim, ClaimEventType.StatusChanged, "Status changed from New to Assigned To Repairer",
            nameof(ClaimStatus.New), nameof(ClaimStatus.AssignedToRepairer), at);

        if (claim.Status == ClaimStatus.Approved)
        {
            yield return Event(claim, ClaimEventType.StatusChanged,
                "Status changed from Assigned To Repairer to Approved",
                nameof(ClaimStatus.AssignedToRepairer), nameof(ClaimStatus.Approved), Later(claim, ref at));
        }
    }

    // Spreads events between creation and the last update so the timeline reads in order.
    private static DateTime Later(Claim claim, ref DateTime at)
    {
        var gap = (claim.UpdatedAt - at) / 2;
        at = gap > TimeSpan.FromHours(1) ? at + gap : at.AddHours(1);
        return at;
    }

    private static ClaimEvent Event(Claim claim, ClaimEventType type, string description, string? from, string? to,
        DateTime at) => new()
    {
        Id = $"{claim.Id}-{type}-{at.Ticks}",
        ClaimId = claim.Id,
        Type = type,
        Description = description,
        FromValue = from,
        ToValue = to,
        ActorId = AdjusterId,
        OccurredAt = at,
    };
}
