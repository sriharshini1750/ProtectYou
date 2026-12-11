using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.Services;
using NSubstitute;

namespace ClaimsWorkbench.Tests.Unit;

public class ClaimServiceTests
{
    private readonly IClaimRepositoryService _claims = Substitute.For<IClaimRepositoryService>();
    private readonly IRepairerRepositoryService _repairers = Substitute.For<IRepairerRepositoryService>();
    private readonly ClaimService _service;
    private List<ClaimEvent> _savedEvents = [];

    public ClaimServiceTests()
    {
        _service = new ClaimService(_claims, _repairers);
        _claims.UpdateClaimAsync(Arg.Any<Claim>(), Arg.Do<IEnumerable<ClaimEvent>>(e => _savedEvents = e.ToList()),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Claim>());
        _repairers.GetRepairerById(TestClaims.MotorRepairerId, Arg.Any<CancellationToken>())
            .Returns(TestClaims.Repairer(TestClaims.MotorRepairerId, ClaimType.Motor));
        _repairers.GetRepairerById(TestClaims.PropertyRepairerId, Arg.Any<CancellationToken>())
            .Returns(TestClaims.Repairer(TestClaims.PropertyRepairerId, ClaimType.Property));
    }

    private void GivenClaim(Claim claim)
        => _claims.GetClaimById(claim.Id, Arg.Any<CancellationToken>()).Returns(claim);

    [Fact]
    public async Task Update_returns_null_when_the_claim_does_not_exist()
    {
        // Arrange
        _claims.GetClaimById("missing", Arg.Any<CancellationToken>()).Returns((Claim?)null);

        // Act
        var result = await _service.UpdateClaimAsync("missing", new ClaimsInput { Priority = ClaimPriority.High });

        // Assert
        Assert.Null(result);
        await _claims.DidNotReceiveWithAnyArgs().UpdateClaimAsync(default!, default!, default);
    }

    [Theory]
    [InlineData(ClaimStatus.New, ClaimStatus.Approved)]
    [InlineData(ClaimStatus.Approved, ClaimStatus.New)]
    [InlineData(ClaimStatus.Revoked, ClaimStatus.New)]
    [InlineData(ClaimStatus.Revoked, ClaimStatus.Approved)]
    public async Task Update_rejects_a_status_change_the_lifecycle_does_not_allow(ClaimStatus from, ClaimStatus to)
    {
        // Arrange
        GivenClaim(TestClaims.Claim(from, repairerId: TestClaims.MotorRepairerId));

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { Status = to });

        // Assert
        var error = await Assert.ThrowsAsync<ClaimValidationException>(act);
        Assert.Contains($"from {from} to {to}", error.Message);
        await _claims.DidNotReceiveWithAnyArgs().UpdateClaimAsync(default!, default!, default);
    }

    [Theory]
    [InlineData(ClaimStatus.New, ClaimStatus.Revoked)]
    [InlineData(ClaimStatus.AssignedToRepairer, ClaimStatus.Approved)]
    [InlineData(ClaimStatus.Approved, ClaimStatus.Revoked)]
    public async Task Update_allows_a_valid_status_change_and_records_it(ClaimStatus from, ClaimStatus to)
    {
        // Arrange
        GivenClaim(TestClaims.Claim(from, repairerId: TestClaims.MotorRepairerId));

        // Act
        var result = await _service.UpdateClaimAsync("c01", new ClaimsInput { Status = to });

        // Assert
        Assert.Equal(to, result!.Status);
        var statusEvent = Assert.Single(_savedEvents);
        Assert.Equal(ClaimEventType.StatusChanged, statusEvent.Type);
        Assert.Equal(from.ToString(), statusEvent.FromValue);
        Assert.Equal(to.ToString(), statusEvent.ToValue);
    }

    [Fact]
    public async Task Update_requires_a_repairer_before_assigning_to_a_repairer()
    {
        // Arrange
        GivenClaim(TestClaims.Claim(ClaimStatus.New));

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { Status = ClaimStatus.AssignedToRepairer });

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
    }

    [Fact]
    public async Task Update_assigns_a_repairer_and_moves_status_in_one_request()
    {
        // Arrange
        GivenClaim(TestClaims.Claim(ClaimStatus.New));

        // Act
        var result = await _service.UpdateClaimAsync("c01", new ClaimsInput
        {
            Status = ClaimStatus.AssignedToRepairer,
            RepairerId = TestClaims.MotorRepairerId,
        });

        // Assert
        Assert.Equal(TestClaims.MotorRepairerId, result!.RepairerId);
        Assert.Equal(ClaimStatus.AssignedToRepairer, result.Status);
        Assert.Equal([ClaimEventType.StatusChanged, ClaimEventType.RepairerAssigned], _savedEvents.Select(e => e.Type));
    }

    [Fact]
    public async Task Update_rejects_a_repairer_who_handles_a_different_claim_type()
    {
        // Arrange
        GivenClaim(TestClaims.Claim(type: ClaimType.Motor));

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { RepairerId = TestClaims.PropertyRepairerId });

        // Assert
        var error = await Assert.ThrowsAsync<ClaimValidationException>(act);
        Assert.Contains("handles Property claims", error.Message);
    }

    [Fact]
    public async Task Update_rejects_an_unknown_repairer()
    {
        // Arrange
        GivenClaim(TestClaims.Claim());
        _repairers.GetRepairerById("nope", Arg.Any<CancellationToken>()).Returns((Repairer?)null);

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { RepairerId = "nope" });

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_rejects_an_empty_claimant_name(string name)
    {
        // Arrange
        GivenClaim(TestClaims.Claim());

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { ClaimantName = name });

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
    }

    [Fact]
    public async Task Update_rejects_a_negative_estimate()
    {
        // Arrange
        GivenClaim(TestClaims.Claim());

        // Act
        var act = () => _service.UpdateClaimAsync("c01", new ClaimsInput { EstimatedAmount = -1m });

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
    }

    [Fact]
    public async Task Update_changes_only_the_fields_that_were_sent()
    {
        // Arrange
        var claim = TestClaims.Claim();
        var updatedBefore = claim.UpdatedAt;
        GivenClaim(claim);

        // Act
        var result = await _service.UpdateClaimAsync("c01", new ClaimsInput { Priority = ClaimPriority.High });

        // Assert
        Assert.Equal(ClaimPriority.High, result!.Priority);
        Assert.Equal(ClaimStatus.New, result.Status);
        Assert.Equal("Ravi Kumar", result.ClaimantName);
        Assert.Equal(45000m, result.EstimatedAmount);
        Assert.Equal("Rear-end collision", result.Description);
        Assert.True(result.UpdatedAt > updatedBefore);
        Assert.Equal(ClaimEventType.PriorityChanged, Assert.Single(_savedEvents).Type);
    }

    [Fact]
    public async Task Update_with_unchanged_values_and_a_new_description_records_no_events()
    {
        // Arrange
        GivenClaim(TestClaims.Claim());

        // Act
        await _service.UpdateClaimAsync("c01", new ClaimsInput
        {
            Status = ClaimStatus.New,
            Priority = ClaimPriority.Medium,
            Description = "Updated notes",
        });

        // Assert
        Assert.Empty(_savedEvents);
    }

    [Fact]
    public async Task Update_records_an_estimate_change_with_both_amounts()
    {
        // Arrange
        GivenClaim(TestClaims.Claim());

        // Act
        await _service.UpdateClaimAsync("c01", new ClaimsInput { EstimatedAmount = 50000m });

        // Assert
        var estimateEvent = Assert.Single(_savedEvents);
        Assert.Equal(ClaimEventType.EstimateChanged, estimateEvent.Type);
        Assert.Equal("Estimate changed from INR 45,000.00 to INR 50,000.00", estimateEvent.Description);
    }

    [Fact]
    public async Task Caseload_summary_counts_open_claims_and_totals_exposure_per_currency()
    {
        // Arrange
        _claims.GetSummaryRows(TestClaims.AdjusterId, Arg.Any<CancellationToken>()).Returns(
        [
            (ClaimStatus.New, ClaimPriority.High, "INR", 100m),
            (ClaimStatus.Approved, ClaimPriority.Low, "INR", 50m),
            (ClaimStatus.AssignedToRepairer, ClaimPriority.High, "GBP", 30m),
            (ClaimStatus.New, ClaimPriority.Medium, "INR", null),
            (ClaimStatus.Revoked, ClaimPriority.High, "INR", 999m),
        ]);

        // Act
        var summary = await _service.GetCaseloadSummary(TestClaims.AdjusterId);

        // Assert
        Assert.Equal(5, summary.TotalClaims);
        Assert.Equal(4, summary.OpenClaims);
        Assert.Equal(2, summary.HighPriorityOpen);
        Assert.Equal(1, summary.OpenWithoutEstimate);
        Assert.Collection(summary.Exposure,
            inr => { Assert.Equal("INR", inr.Currency); Assert.Equal(150m, inr.Amount); Assert.Equal(2, inr.Claims); },
            gbp => { Assert.Equal("GBP", gbp.Currency); Assert.Equal(30m, gbp.Amount); });
        Assert.Equal(1, summary.ByStatus.Single(s => s.Status == ClaimStatus.Revoked).Count);
    }
}
