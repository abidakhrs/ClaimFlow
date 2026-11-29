using ClaimFlow.Api.Common;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Models.Entities;
using ClaimFlow.Api.Storage;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public interface IDocumentService
{
    Task<DocumentDto> UploadAsync(int claimId, IFormFile file, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string FileName, string ContentType)> DownloadAsync(int claimId, int documentId, CancellationToken cancellationToken = default);
}

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IFileStorage _storage;
    private readonly IFileSignatureValidator _signatureValidator;
    private readonly FileStorageOptions _options;

    public DocumentService(
        AppDbContext db,
        ICurrentUser user,
        IFileStorage storage,
        IFileSignatureValidator signatureValidator,
        Microsoft.Extensions.Options.IOptions<FileStorageOptions> options)
    {
        _db = db;
        _user = user;
        _storage = storage;
        _signatureValidator = signatureValidator;
        _options = options.Value;
    }

    public async Task<DocumentDto> UploadAsync(int claimId, IFormFile file, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var claim = await _db.Claims.AsNoTracking().FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw AppException.NotFound($"Claim {claimId} was not found.");

        EnsureCanAccess(claim);

        if (claim.Status is ClaimStatus.Rejected or ClaimStatus.Settled)
        {
            throw AppException.InvalidTransition($"Documents cannot be uploaded to a {claim.Status} claim.");
        }

        if (file.Length <= 0)
        {
            throw AppException.BadRequest("The uploaded file is empty.");
        }

        if (file.Length > _options.MaxSizeBytes)
        {
            throw AppException.BadRequest($"File exceeds the maximum size of {_options.MaxSizeBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_options.AllowedExtensions.Contains(extension))
        {
            throw AppException.BadRequest(
                $"File type '{extension}' is not allowed. Allowed: {string.Join(", ", _options.AllowedExtensions)}.");
        }

        await using var stream = file.OpenReadStream();
        if (!_signatureValidator.IsAllowed(stream, extension))
        {
            throw AppException.BadRequest("File content does not match its extension.");
        }

        var storedName = await _storage.SaveAsync(claimId, stream, file.FileName, cancellationToken);

        var document = new ClaimDocument
        {
            ClaimId = claimId,
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = storedName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeBytes = file.Length,
            UploadedById = userId,
            UploadedAt = DateTime.UtcNow
        };

        _db.ClaimDocuments.Add(document);
        await _db.SaveChangesAsync(cancellationToken);

        return new DocumentDto
        {
            Id = document.Id,
            FileName = document.OriginalFileName,
            ContentType = document.ContentType,
            SizeBytes = document.SizeBytes,
            UploadedAt = document.UploadedAt
        };
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> DownloadAsync(int claimId, int documentId, CancellationToken cancellationToken = default)
    {
        var claim = await _db.Claims.AsNoTracking().FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken)
            ?? throw AppException.NotFound($"Claim {claimId} was not found.");

        EnsureCanAccess(claim);

        var document = await _db.ClaimDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.ClaimId == claimId, cancellationToken)
            ?? throw AppException.NotFound("Document not found.");

        var stream = await _storage.OpenReadAsync(claimId, document.StoredFileName, cancellationToken)
            ?? throw AppException.NotFound("Document content is no longer available.");

        return (stream, document.OriginalFileName, document.ContentType);
    }

    private void EnsureCanAccess(Claim claim)
    {
        if (_user.IsOfficerOrManager())
        {
            return;
        }

        if (claim.ClaimantId != RequireUserId())
        {
            throw AppException.Forbidden("You are not allowed to access documents for this claim.");
        }
    }

    private string RequireUserId() => _user.UserId ?? throw AppException.Forbidden(ErrorCodes.Unauthorized);
}
