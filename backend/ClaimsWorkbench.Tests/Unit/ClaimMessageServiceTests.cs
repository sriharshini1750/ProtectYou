using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.Services;
using NSubstitute;

namespace ClaimsWorkbench.Tests.Unit;

public class ClaimMessageServiceTests
{
    private readonly IClaimRepositoryService _claims = Substitute.For<IClaimRepositoryService>();
    private readonly IRepairerRepositoryService _repairers = Substitute.For<IRepairerRepositoryService>();
    private readonly IClaimMessageRepositoryService _messages = Substitute.For<IClaimMessageRepositoryService>();
    private readonly ClaimMessageService _service;

    public ClaimMessageServiceTests()
    {
        _service = new ClaimMessageService(_claims, _repairers, _messages);
        _repairers.GetRepairerById(TestClaims.MotorRepairerId, Arg.Any<CancellationToken>())
            .Returns(TestClaims.Repairer(TestClaims.MotorRepairerId, ClaimType.Motor));
    }

    [Fact]
    public async Task Sending_requires_an_assigned_repairer()
    {
        // Arrange
        _claims.GetClaimById("c01", Arg.Any<CancellationToken>()).Returns(TestClaims.Claim(repairerId: null));

        // Act
        var act = () => _service.AddMessage("c01", new MessageInput { Body = "Hello" });

        // Assert
        var error = await Assert.ThrowsAsync<ClaimValidationException>(act);
        Assert.Contains("Assign a repairer", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Sending_rejects_an_empty_message(string? body)
    {
        // Arrange
        _claims.GetClaimById("c01", Arg.Any<CancellationToken>())
            .Returns(TestClaims.Claim(repairerId: TestClaims.MotorRepairerId));

        // Act
        var act = () => _service.AddMessage("c01", new MessageInput { Body = body });

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
    }

    [Fact]
    public async Task A_recorded_reply_is_attributed_to_the_repairer_and_logged_in_history()
    {
        // Arrange
        _claims.GetClaimById("c01", Arg.Any<CancellationToken>())
            .Returns(TestClaims.Claim(repairerId: TestClaims.MotorRepairerId));

        // Act
        var message = await _service.AddMessage("c01",
            new MessageInput { Body = "  Can inspect on Monday  ", Direction = MessageDirection.FromRepairer });

        // Assert
        Assert.Equal("Can inspect on Monday", message!.Body);
        Assert.Equal("AutoFix Garage", message.SentBy);
        await _messages.Received(1).AddMessage(Arg.Any<ClaimMessage>(),
            Arg.Is<ClaimEvent>(e => e.Type == ClaimEventType.MessageReceived), Arg.Any<CancellationToken>());
    }
}
