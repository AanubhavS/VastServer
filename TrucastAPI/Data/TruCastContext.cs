using System;
using System.Collections.Generic;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Data;

public partial class TruCastContext : DbContext
{
    public TruCastContext()
    {
    }

    public TruCastContext(DbContextOptions<TruCastContext> options)
        : base(options)
    {
    }

    public virtual DbSet<EmailTemplate> EmailTemplates { get; set; }

    public virtual DbSet<HostUrl> HostUrls { get; set; }

    public virtual DbSet<LoginDetail> LoginDetails { get; set; }

    public virtual DbSet<UserDetail> UserDetails { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    public virtual DbSet<UsersOtp> UsersOtps { get; set; }

    public virtual DbSet<ChannelDetails> ChannelDetails { get; set; } //Added by Tufail

    public virtual DbSet<RequestSong> RequestSong { get; set; } //Added by Tufail

    public virtual DbSet<UserDeviceTokens> UserDeviceTokens { get; set; } //Added by Tufail

    public virtual DbSet<NotificationDetails> NotificationDetails { get; set; } //Added by Tufail

    public virtual DbSet<Metadata> Metadata { get; set; } //Added by Tufail
    public virtual DbSet<UserChannelMapping> UserChannelMapping { get; set; }

    public virtual DbSet<ChannelPlayerSetting> ChannelPlayerSetting { get; set; }
    public virtual DbSet<ChannelScheduler> ChannelScheduler { get; set; }
    public virtual DbSet<ChannelShowScheduler> ChannelShowScheduler { get; set; }
    public virtual DbSet<UserOfflineMusic> UserOfflineMusics { get; set; }
    public virtual DbSet<StartupAds> StartupAds { get; set; }
    public virtual DbSet<RSSFeedData> RSSFeedData { get; set; }
    public virtual DbSet<CustomRSSFeed> CustomRSSFeed { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupChannel> GroupChannels { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EmailTemplate>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Subject).HasMaxLength(255);
        });

        modelBuilder.Entity<HostUrl>(entity =>
        {
            entity.ToTable("HostURL");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.HostUrl1).HasColumnName("HostUrl");
        });

        modelBuilder.Entity<LoginDetail>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.Property(e => e.UserId)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("UserID");
            entity.Property(e => e.IsVerified).HasDefaultValue(false);
            entity.Property(e => e.UserEmail)
                .HasMaxLength(255)
                .IsUnicode(false);

            entity.HasOne(d => d.UserRoleNavigation).WithMany(p => p.LoginDetails)
                .HasForeignKey(d => d.UserRole)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<UserDetail>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CreatedOn).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UserEmail)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.UserId)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.UserDetails)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.UserRoleNavigation).WithMany(p => p.UserDetails)
                .HasForeignKey(d => d.UserRole)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserDetails_LoginDetails_UserIDRole");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatedOn).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__UserSess__3214EC07AC1902B9");

            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.LoginTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.LogoutTime).HasColumnType("datetime");
            entity.Property(e => e.Username).HasMaxLength(100);
        });


        modelBuilder.Entity<UsersOtp>(entity =>
        {
            entity.ToTable("UsersOtp");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.GeneratedOn).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Otp)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("OTP");
            entity.Property(e => e.UserId)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("UserID");
        });

        modelBuilder.Entity<RequestSong>() //Added by Tufail
            .HasKey(rs => rs.ID);

        modelBuilder.Entity<RequestSong>() //Added by Tufail
            .HasOne(rs => rs.ChannelDetails)
            .WithMany()
            .HasForeignKey(rs => rs.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RequestSong>() //Added by Tufail
            .HasOne(rs => rs.LoginDetail)
            .WithMany()
            .HasForeignKey(rs => rs.UserID)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserOfflineMusic>(entity =>
        {
            entity.ToTable("UserOfflineMusic"); // exact table name in SQL
            entity.HasKey(e => e.Id);           // primary key
            entity.Property(e => e.UserId)
                  .IsRequired()
                  .HasMaxLength(500);
            entity.Property(e => e.Music)
                  .IsRequired();
            entity.Property(e => e.UploadedOn)
                  .HasDefaultValueSql("GETDATE()");
        });

        modelBuilder.Entity<GroupChannel>()
           .HasOne(gc => gc.Group)
           .WithMany(g => g.GroupChannels)
           .HasForeignKey(gc => gc.GroupId);

        modelBuilder.Entity<GroupChannel>()
            .HasOne(gc => gc.Channel)
            .WithMany()
            .HasForeignKey(gc => gc.ChannelId);
        OnModelCreatingPartial(modelBuilder);

        

    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
