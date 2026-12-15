using ISKOTrack.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Scholarship> Scholarships { get; set; } = null!;

    public DbSet<StudentProfile> StudentProfiles { get; set; } = null!;

    public DbSet<ScholarshipApplication> Applications { get; set; } = null!;

    public DbSet<ApplicationStatusHistory>
        ApplicationStatusHistory
    { get; set; } = null!;

    public DbSet<ApplicationDocument>
        ApplicationDocuments
    { get; set; } = null!;

    public DbSet<Announcement> Announcements { get; set; } = null!;

    public DbSet<ScholarshipRequirement>
        ScholarshipRequirements
    { get; set; } = null!;

    public DbSet<EligibilityCriterion>
        EligibilityCriteria
    { get; set; } = null!;

    public DbSet<SavedScholarship>
        SavedScholarships
    { get; set; } = null!;

    public DbSet<Notification> Notifications { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<StudentProfile>()
            .HasIndex(profile => profile.UserId)
            .IsUnique();

        builder.Entity<StudentProfile>()
            .HasIndex(profile => profile.StudentNumber)
            .IsUnique();

        builder.Entity<StudentProfile>()
            .Property(profile => profile.Gwa)
            .HasPrecision(3, 2);

        builder.Entity<StudentProfile>()
            .HasOne(profile => profile.User)
            .WithOne()
            .HasForeignKey<StudentProfile>(
                profile => profile.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ScholarshipApplication>()
            .HasIndex(application => new
            {
                application.StudentProfileId,
                application.ScholarshipId
            })
            .IsUnique();

        builder.Entity<ScholarshipApplication>()
            .HasOne(application => application.StudentProfile)
            .WithMany()
            .HasForeignKey(application => application.StudentProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ScholarshipApplication>()
            .HasOne(application => application.Scholarship)
            .WithMany()
            .HasForeignKey(application => application.ScholarshipId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationStatusHistory>()
            .HasOne(history => history.Application)
            .WithMany(application => application.StatusHistory)
            .HasForeignKey(history => history.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationStatusHistory>()
            .HasOne(history => history.ChangedByUser)
            .WithMany()
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationDocument>()
            .HasIndex(document => new
            {
                document.ApplicationId,
                document.RequirementId
            })
            .IsUnique();

        builder.Entity<ApplicationDocument>()
            .HasOne(document => document.Application)
            .WithMany()
            .HasForeignKey(document => document.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ApplicationDocument>()
            .HasOne(document => document.Requirement)
            .WithMany()
            .HasForeignKey(document => document.RequirementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Scholarship>()
            .Property(scholarship => scholarship.AwardAmount)
            .HasPrecision(12, 2);

        builder.Entity<Scholarship>()
            .Property(scholarship => scholarship.PublicationStatus)
            .HasDefaultValue(PublicationStatuses.Active);

        builder.Entity<Announcement>()
            .HasOne(announcement => announcement.PostedByUser)
            .WithMany()
            .HasForeignKey(announcement => announcement.PostedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Announcement>()
            .HasIndex(announcement => announcement.PostedAtUtc);

        builder.Entity<ScholarshipRequirement>()
            .HasOne(requirement => requirement.Scholarship)
            .WithMany(scholarship => scholarship.Requirements)
            .HasForeignKey(requirement => requirement.ScholarshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EligibilityCriterion>()
            .HasOne(criteria => criteria.Scholarship)
            .WithMany(scholarship => scholarship.EligibilityCriteria)
            .HasForeignKey(criteria => criteria.ScholarshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SavedScholarship>()
            .HasIndex(saved => new
            {
                saved.UserId,
                saved.ScholarshipId
            })
            .IsUnique();

        builder.Entity<SavedScholarship>()
            .HasOne(saved => saved.User)
            .WithMany()
            .HasForeignKey(saved => saved.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SavedScholarship>()
            .HasOne(saved => saved.Scholarship)
            .WithMany()
            .HasForeignKey(saved => saved.ScholarshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Notification>()
            .HasOne(notification => notification.User)
            .WithMany()
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Notification>()
            .HasIndex(notification => new
            {
                notification.UserId,
                notification.IsRead,
                notification.CreatedAtUtc
            });

        builder.Entity<Notification>()
            .HasIndex(notification => new
            {
                notification.UserId,
                notification.DedupeKey
            })
            .IsUnique()
            .HasFilter("[DedupeKey] IS NOT NULL");
    }
}