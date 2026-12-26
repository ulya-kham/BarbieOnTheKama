using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Kama;

/// <summary>Единица работы с игровой базой.</summary>
public sealed class GameDb(DbContextOptions<GameDb> options)
    : IdentityDbContext<IdentityUser>(options)
{
    /// <summary>Связи, ограничения и версии строк.</summary>
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Player>().HasOne<IdentityUser>()
            .WithOne().HasForeignKey<Player>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Player>().Property(p => p.Version)
            .IsConcurrencyToken();
        model.Entity<Cast>().Property(c => c.Sequence)
            .IsConcurrencyToken();
        model.Entity<Catch>().Property(c => c.Decision)
            .IsConcurrencyToken();
        model.Entity<Habitat>().HasOne<River>()
            .WithMany().HasForeignKey(x => x.RiverId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Habitat>().HasOne<Species>()
            .WithMany().HasForeignKey(x => x.FishId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Preference>().HasOne<Species>()
            .WithMany().HasForeignKey(x => x.FishId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Preference>().HasOne<Item>()
            .WithMany().HasForeignKey(x => x.BaitId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Stock>().HasOne<Player>()
            .WithMany().HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Stock>().HasOne<Item>()
            .WithMany().HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Cast>().HasOne<Player>()
            .WithMany().HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Cast>().HasOne<Item>()
            .WithMany().HasForeignKey(x => x.RodId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Cast>().HasOne<Item>()
            .WithMany().HasForeignKey(x => x.FloatId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Cast>().HasOne<Item>()
            .WithMany().HasForeignKey(x => x.BaitId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Catch>().HasOne<Cast>()
            .WithMany().HasForeignKey(x => x.AttemptId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Cast>().HasOne<Habitat>()
            .WithMany()
            .HasForeignKey(x => new { x.RiverId, x.FishId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

