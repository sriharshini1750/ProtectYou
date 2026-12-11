using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.FileStorage;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ClaimsWorkbench.Tests.Unit;

public class ClaimFileServiceTests
{
    private readonly IClaimRepositoryService _claims = Substitute.For<IClaimRepositoryService>();
    private readonly IClaimFileRepositoryService _files = Substitute.For<IClaimFileRepositoryService>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ClaimFileService _service;

    public ClaimFileServiceTests()
    {
        _service = new ClaimFileService(_claims, _files, _storage, NullLogger<ClaimFileService>.Instance);
        _claims.GetClaimById("c01", Arg.Any<CancellationToken>()).Returns(TestClaims.Claim());
    }

    private static FileUpload Upload(string contentType, long length = 1024, string name = "photo.png") => new()
    {
        FileName = name,
        ContentType = contentType,
        Length = length,
        Content = new MemoryStream(new byte[Math.Min(length, 16)]),
    };

    [Fact]
    public async Task Upload_stores_the_file_and_returns_it_without_the_disk_path()
    {
        // Arrange
        var upload = Upload("image/png");

        // Act
        var saved = await _service.UploadFile("c01", upload);

        // Assert
        Assert.NotNull(saved);
        Assert.Equal("photo.png", saved.Name);
        Assert.Equal($"/api/claims/c01/files/{saved.Id}/content", saved.ContentUrl);
        await _storage.Received(1).SaveAsync(Arg.Is<string>(p => p.StartsWith("c01") && p.EndsWith(".png")),
            Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        await _files.Received(1).AddFile(Arg.Any<ClaimFile>(),
            Arg.Is<ClaimEvent>(e => e.Type == ClaimEventType.FileUploaded), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("image/svg+xml")]
    [InlineData("text/html")]
    [InlineData("application/zip")]
    public async Task Upload_rejects_unsupported_types_without_storing_anything(string contentType)
    {
        // Arrange
        var upload = Upload(contentType);

        // Act
        var act = () => _service.UploadFile("c01", upload);

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ClaimFileService.MaxFileBytes + 1)]
    public async Task Upload_rejects_empty_and_oversized_files(long length)
    {
        // Arrange
        var upload = Upload("image/jpeg", length);

        // Act
        var act = () => _service.UploadFile("c01", upload);

        // Assert
        await Assert.ThrowsAsync<ClaimValidationException>(act);
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }

    [Fact]
    public async Task Upload_deletes_the_stored_file_when_saving_its_record_fails()
    {
        // Arrange
        string? storedPath = null;
        await _storage.SaveAsync(Arg.Do<string>(p => storedPath = p), Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        _files.AddFile(Arg.Any<ClaimFile>(), Arg.Any<ClaimEvent>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("database unavailable"));

        // Act
        var act = () => _service.UploadFile("c01", Upload("image/png"));

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.NotNull(storedPath);
        _storage.Received(1).Delete(storedPath);
    }

    [Fact]
    public async Task Upload_returns_null_for_an_unknown_claim()
    {
        // Arrange
        _claims.GetClaimById("missing", Arg.Any<CancellationToken>()).Returns((Claim?)null);

        // Act
        var saved = await _service.UploadFile("missing", Upload("image/png"));

        // Assert
        Assert.Null(saved);
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }
}
