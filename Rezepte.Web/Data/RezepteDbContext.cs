using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Entities;
using Rezepte.Web.Services.BackgroundJobs;
using System.Collections.Generic;

namespace Rezepte.Web.Data;

/// <summary>
/// rezeptes the db context.
/// </summary>
/// <param name="options">The options parameter.</param>
/// <returns>The result.</returns>
public class RezepteDbContext(DbContextOptions<RezepteDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. User: The user type parameter.</returns>
    public DbSet<User> Users => Set<User>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. Cookbook: The cookbook type parameter.</returns>
    public DbSet<Cookbook> Cookbooks => Set<Cookbook>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. Recipe: The recipe type parameter.</returns>
    public DbSet<Recipe> Recipes => Set<Recipe>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. RecipeStep: The recipe step type parameter.</returns>
    public DbSet<RecipeStep> RecipeSteps => Set<RecipeStep>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. RecipeCookbook: The recipe cookbook type parameter.</returns>
    public DbSet<RecipeCookbook> RecipeCookbooks => Set<RecipeCookbook>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. RecipeSideDish: The recipe side dish type parameter.</returns>
    public DbSet<RecipeSideDish> RecipeSideDishes => Set<RecipeSideDish>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. RecipeIngredient: The recipe ingredient type parameter.</returns>
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public DbSet<RecipeImage> RecipeImages { get; set; } = null!;
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. AiRequestLog: The ai request log type parameter.</returns>
    public DbSet<AiRequestLog> AiRequestLogs => Set<AiRequestLog>();

    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. UserSetting: The user setting type parameter.</returns>
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. AppSetting: The app setting type parameter.</returns>
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. PluginSetting: The plugin setting type parameter.</returns>
    public DbSet<PluginSetting> PluginSettings => Set<PluginSetting>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. PluginSource: The plugin source type parameter.</returns>
    public DbSet<PluginSource> PluginSources => Set<PluginSource>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. PluginSourceRelease: The plugin source release type parameter.</returns>
    public DbSet<PluginSourceRelease> PluginSourceReleases => Set<PluginSourceRelease>();

    // Calendar events
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. CalendarEvent: The calendar event type parameter.</returns>
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. ShoppingListGroup: The shopping list group type parameter.</returns>
    public DbSet<ShoppingListGroup> ShoppingListGroups => Set<ShoppingListGroup>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. ShoppingListItem: The shopping list item type parameter.</returns>
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. BackgroundJob: The background job type parameter.</returns>
    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. UserExportFile: The user export file type parameter.</returns>
    public DbSet<UserExportFile> UserExportFiles => Set<UserExportFile>();
    /// <summary>
    /// Sets the value.
    /// </summary>
    /// <returns>The result. RecipeShareLink: The recipe share link type parameter.</returns>
    public DbSet<RecipeShareLink> RecipeShareLinks => Set<RecipeShareLink>();

    /// <summary>
    /// ons the model creating.
    /// </summary>
    /// <param name="modelBuilder">The model builder parameter.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>(b =>
        {
            b.HasKey(u => u.Id);
            b.Property(u => u.Username).IsRequired().HasMaxLength(64);
            b.Property(u => u.Email).HasMaxLength(256);
            b.Property(u => u.PasswordHash).IsRequired();
            b.Property(u => u.IsAdmin).HasDefaultValue(false);
            b.HasIndex(u => u.Username).IsUnique();
            b.HasIndex(u => u.Email).IsUnique(false);
        });

        modelBuilder.Entity<Cookbook>(b =>
        {
            b.HasKey(c => c.Id);
            b.Property(c => c.UserId).IsRequired().HasMaxLength(64);
            b.Property(c => c.Name).IsRequired().HasMaxLength(128);
            b.Property(c => c.Description).HasMaxLength(1024);
            b.Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Real CLR-Eigenschaft OrderIndex konfigurieren (nicht als Shadow-Property)
            b.Property(c => c.OrderIndex).HasDefaultValue(0);

            // Index auf UserId + OrderIndex für schnelle Sortierung
            b.HasIndex(c => new { c.UserId, c.OrderIndex });

            b.HasIndex(c => c.Name).IsUnique(false);
            b.HasIndex(c => new { c.UserId, c.Name });
        });

        modelBuilder.Entity<Recipe>(b =>
        {
            b.HasKey(r => r.Id);
            b.Property(r => r.UserId).IsRequired().HasMaxLength(64);
            b.Property(r => r.Title).IsRequired().HasMaxLength(200);
            b.Property(r => r.Description).HasMaxLength(4000);
            b.Property(r => r.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.HasIndex(r => new { r.UserId, r.Title });
        });

        modelBuilder.Entity<RecipeCookbook>(buildAction =>
        {
            buildAction.HasKey(rc => rc.Id);
            buildAction.HasOne(rc => rc.Cookbook)
                .WithMany(c => c.RecipeCookbooks)
                .HasForeignKey(rc => rc.CookbookId)
                .OnDelete(DeleteBehavior.Cascade);
            buildAction.HasOne(rc => rc.Recipe)
                .WithMany(r => r.RecipeCookbooks)
                .HasForeignKey(rc => rc.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            buildAction.HasIndex(rc => new { rc.CookbookId, rc.RecipeId }).IsUnique();
        });

        modelBuilder.Entity<RecipeSideDish>(b =>
        {
            b.HasKey(sd => sd.Id);
            b.Property(sd => sd.RecipeId).IsRequired().HasMaxLength(64);
            b.Property(sd => sd.SideDishRecipeId).IsRequired().HasMaxLength(64);
            b.Property(sd => sd.OrderIndex).HasDefaultValue(0);

            b.HasOne(sd => sd.Recipe)
                .WithMany(r => r.SideDishes)
                .HasForeignKey(sd => sd.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(sd => sd.SideDishRecipe)
                .WithMany(r => r.UsedAsSideDishFor)
                .HasForeignKey(sd => sd.SideDishRecipeId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(sd => new { sd.RecipeId, sd.SideDishRecipeId }).IsUnique();
            b.HasIndex(sd => sd.SideDishRecipeId);
        });

        modelBuilder.Entity<RecipeStep>(b =>
        {
            b.HasKey(s => s.Id);
            b.Property(s => s.Title).HasMaxLength(200);
            b.Property(s => s.Description).IsRequired().HasMaxLength(4000);
            b.Property(s => s.DurationMinutes).HasDefaultValue(0);
            b.HasOne<Recipe>()
                .WithMany(r => r.Steps)
                .HasForeignKey(s => s.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(s => new { s.RecipeId, s.StepIndex }).IsUnique();
        });

        modelBuilder.Entity<RecipeIngredient>(b =>
        {
            b.HasKey(i => i.Id);
            b.Property(i => i.Unit).HasMaxLength(64);
            b.Property(i => i.Name).IsRequired().HasMaxLength(200);
            b.HasOne<RecipeStep>()
                .WithMany(s => s.Ingredients)
                .HasForeignKey(i => i.StepId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Recipe>()
            .HasMany(r => r.Images)
            .WithOne(i => i.Recipe)
            .HasForeignKey(i => i.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AiRequestLog>(b =>
        {
            b.HasKey(a => a.Id);
            b.Property(a => a.UserId).IsRequired().HasMaxLength(64);
            b.Property(a => a.Service).IsRequired().HasMaxLength(100);
            b.Property(a => a.Timestamp).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.Property(a => a.Type).IsRequired();
            b.HasIndex(a => new { a.Type, a.Timestamp });
            b.HasIndex(a => new { a.UserId, a.Type, a.Timestamp });
        });

        // CalendarEvent configuration
        modelBuilder.Entity<CalendarEvent>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.UserId).IsRequired().HasMaxLength(64);
            b.Property(e => e.RecipeId).HasMaxLength(64).IsRequired(false);
            b.Property(e => e.StartDate).IsRequired();
            b.Property(e => e.TimeOfDay).IsRequired();
            b.Property(e => e.Portions).HasDefaultValue(1);
            b.Property(e => e.Recurrence).HasDefaultValue(RecurrenceType.None);
            b.Property(e => e.RecurrenceDays).HasDefaultValue(WeekDays.None);
            b.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.Property(e => e.ModifiedAt).IsRequired(false);

            // optional relationship to Recipe (if recipe removed, keep event but null RecipeId)
            b.HasOne(e => e.Recipe)
                .WithMany()
                .HasForeignKey(e => e.RecipeId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(e => new { e.UserId, e.StartDate });
            b.HasIndex(e => e.RecipeId);
        });

        modelBuilder.Entity<ShoppingListGroup>(b =>
        {
            b.HasKey(g => g.Id);
            b.Property(g => g.UserId).IsRequired().HasMaxLength(64);
            b.Property(g => g.Name).IsRequired().HasMaxLength(128);
            b.Property(g => g.RecipeId).HasMaxLength(64).IsRequired(false);
            b.Property(g => g.OrderIndex).HasDefaultValue(0);
            b.Property(g => g.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.Property(g => g.ModifiedAt).IsRequired(false);

            b.HasOne(g => g.Recipe)
                .WithMany()
                .HasForeignKey(g => g.RecipeId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(g => new { g.UserId, g.OrderIndex });
            b.HasIndex(g => g.RecipeId);
        });

        modelBuilder.Entity<ShoppingListItem>(b =>
        {
            b.HasKey(i => i.Id);
            b.Property(i => i.GroupId).IsRequired().HasMaxLength(64);
            b.Property(i => i.Amount).HasColumnType("TEXT");
            b.Property(i => i.Unit).HasMaxLength(64);
            b.Property(i => i.Name).IsRequired().HasMaxLength(200);
            b.Property(i => i.IsChecked).HasDefaultValue(false);
            b.Property(i => i.OrderIndex).HasDefaultValue(0);
            b.Property(i => i.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.Property(i => i.ModifiedAt).IsRequired(false);

            b.HasOne(i => i.Group)
                .WithMany(g => g.Items)
                .HasForeignKey(i => i.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(i => new { i.GroupId, i.OrderIndex });
        });

        modelBuilder.Entity<BackgroundJob>(b =>
        {
            b.HasKey(j => j.Id);
            b.Property(j => j.JobType).IsRequired().HasMaxLength(100);
            b.Property(j => j.InitiatorUserId).HasMaxLength(64);
            b.Property(j => j.CreatedAt).IsRequired();
            b.Property(j => j.Status).IsRequired();
            b.Property(j => j.Progress).HasDefaultValue(0);
            b.Property(j => j.PayloadJson).HasColumnType("TEXT");
            b.Property(j => j.ResultMessage).HasColumnType("TEXT");
            b.Property(j => j.Error).HasColumnType("TEXT");
            b.HasIndex(j => new { j.Status, j.CreatedAt });
            b.HasIndex(j => j.InitiatorUserId);
        });

        // Konfiguration für UserSetting
        modelBuilder.Entity<UserSetting>(b =>
        {
            b.HasKey(u => u.UserId);
            b.Property(u => u.UserId).IsRequired().HasMaxLength(64);
            b.Property(u => u.AiEnabled).IsRequired().HasDefaultValue(true);
            b.HasIndex(u => u.UserId).IsUnique();
        });

        // Konfiguration für AppSetting
        modelBuilder.Entity<AppSetting>(b =>
        {
            b.HasKey(a => a.Key);
            b.Property(a => a.Key).IsRequired().HasMaxLength(128);
            b.Property(a => a.Value).IsRequired();
        });

        modelBuilder.Entity<PluginSetting>(b =>
        {
            b.HasKey(p => p.PluginId);
            b.Property(p => p.PluginId).IsRequired().HasMaxLength(128);
            b.Property(p => p.DisplayName).IsRequired().HasMaxLength(200);
            b.Property(p => p.Description).HasMaxLength(1000);
            b.Property(p => p.AssemblyName).IsRequired().HasMaxLength(256);
            b.Property(p => p.TypeName).IsRequired().HasMaxLength(512);
            b.Property(p => p.Enabled).IsRequired();
            b.Property(p => p.OrderIndex).IsRequired();
            b.Property(p => p.Status).IsRequired().HasMaxLength(32);
            b.Property(p => p.Error).HasColumnType("TEXT");
            b.Property(p => p.DiscoveredAt).IsRequired();
            b.Property(p => p.LastSeenAt).IsRequired();
            b.Property(p => p.IntegrityFailure).HasMaxLength(32);
            b.Property(p => p.IntegrityArtifactPath).HasColumnType("TEXT");
            b.Property(p => p.IntegrityManifestSha256).HasMaxLength(64);
            b.HasIndex(p => p.OrderIndex);
        });

        modelBuilder.Entity<PluginSource>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).IsRequired().HasMaxLength(64);
            b.Property(p => p.RepositoryUrl).IsRequired().HasMaxLength(512);
            b.Property(p => p.Owner).IsRequired().HasMaxLength(128);
            b.Property(p => p.Repository).IsRequired().HasMaxLength(128);
            b.Property(p => p.SecretName).HasMaxLength(256);
            b.Property(p => p.LastSuccessfulReleaseTag).HasMaxLength(128);
            b.Property(p => p.LastError).HasColumnType("TEXT");
            b.Property(p => p.CreatedAt).IsRequired();
            b.Property(p => p.UpdatedAt).IsRequired();
            b.HasIndex(p => new { p.Owner, p.Repository }).IsUnique();
            b.HasIndex(p => p.Enabled);
        });

        modelBuilder.Entity<PluginSourceRelease>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).IsRequired().HasMaxLength(64);
            b.Property(p => p.PluginSourceId).IsRequired().HasMaxLength(64);
            b.Property(p => p.ReleaseTag).IsRequired().HasMaxLength(128);
            b.Property(p => p.AssetName).IsRequired().HasMaxLength(256);
            b.Property(p => p.Status).IsRequired().HasMaxLength(32);
            b.Property(p => p.Error).HasColumnType("TEXT");
            b.Property(p => p.ReloadStatus).HasMaxLength(32);
            b.Property(p => p.ReloadError).HasColumnType("TEXT");
            b.Property(p => p.AssetSha256).HasMaxLength(64);
            b.Property(p => p.ManifestSha256).HasMaxLength(64);
            b.Property(p => p.CreatedAt).IsRequired();
            b.HasIndex(p => new { p.PluginSourceId, p.ReleaseTag, p.AssetId }).IsUnique();
            b.HasIndex(p => new { p.PluginSourceId, p.Status });
            b.HasOne(p => p.PluginSource)
                .WithMany(p => p.Releases)
                .HasForeignKey(p => p.PluginSourceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserExportFile>(b =>
        {
            b.HasKey(f => f.Id);
            b.Property(f => f.UserId).IsRequired().HasMaxLength(64);
            b.Property(f => f.FileName).IsRequired().HasMaxLength(256);
            b.Property(f => f.Size).IsRequired();
            b.Property(f => f.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            b.HasIndex(f => f.UserId);
            b.HasIndex(f => new { f.UserId, f.CreatedAt });
        });

        modelBuilder.Entity<RecipeShareLink>(b =>
        {
            b.HasKey(l => l.Id);
            b.Property(l => l.Token).IsRequired().HasMaxLength(64);
            b.Property(l => l.RecipeId).IsRequired().HasMaxLength(64);
            b.Property(l => l.UserId).IsRequired().HasMaxLength(64);
            b.HasOne(l => l.Recipe)
                .WithMany()
                .HasForeignKey(l => l.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(l => l.Token).IsUnique();
            b.HasIndex(l => l.RecipeId);
        });
    }
}
