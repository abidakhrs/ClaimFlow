using ClaimFlow.Api.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimStatusHistory> ClaimStatusHistories => Set<ClaimStatusHistory>();
    public DbSet<ClaimAssignmentHistory> ClaimAssignmentHistories => Set<ClaimAssignmentHistory>();
    public DbSet<AdditionalInformationRequest> AdditionalInformationRequests => Set<AdditionalInformationRequest>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
            e.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Claim>(e =>
        {
            e.HasIndex(c => c.Reference).IsUnique();
            e.Property(c => c.Reference).HasMaxLength(30).IsRequired();
            e.Property(c => c.Title).HasMaxLength(200).IsRequired();
            e.Property(c => c.Description).HasMaxLength(4000).IsRequired();
            e.Property(c => c.IncidentLocation).HasMaxLength(300).IsRequired();
            e.Property(c => c.EstimatedAmount).HasPrecision(18, 2);
            e.Property(c => c.CurrentReviewRemarks).HasMaxLength(2000);

            e.HasOne(c => c.Claimant)
                .WithMany(u => u.SubmittedClaims)
                .HasForeignKey(c => c.ClaimantId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.AssignedOfficer)
                .WithMany(u => u.AssignedClaims)
                .HasForeignKey(c => c.AssignedOfficerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ClaimStatusHistory>(e =>
        {
            e.Property(h => h.Remarks).HasMaxLength(2000);
            e.HasOne(h => h.Claim).WithMany(c => c.StatusHistory).HasForeignKey(h => h.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ClaimAssignmentHistory>(e =>
        {
            e.Property(h => h.Action).HasMaxLength(100).IsRequired();
            e.HasOne(h => h.Claim).WithMany(c => c.AssignmentHistory).HasForeignKey(h => h.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AdditionalInformationRequest>(e =>
        {
            e.Property(r => r.Message).HasMaxLength(2000).IsRequired();
            e.HasOne(r => r.Claim).WithMany(c => c.InformationRequests).HasForeignKey(r => r.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ClaimDocument>(e =>
        {
            e.Property(d => d.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(d => d.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
            e.HasOne(d => d.Claim).WithMany(c => c.Documents).HasForeignKey(d => d.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
