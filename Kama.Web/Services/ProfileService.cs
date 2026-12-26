using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Kama;

/// <summary>Создаёт профиль и выдаёт стартовые вещи.</summary>
public sealed class ProfileService(
    GameDb db,
    UserManager<IdentityUser> users,
    RoleManager<IdentityRole> roles)
{
    /// <summary>Регистрирует игрока одной транзакцией.</summary>
    public async Task<IdentityUser?> RegisterAsync(
        string name, string password)
    {
        await using IDbContextTransaction tx =
            await db.Database.BeginTransactionAsync();
        IdentityUser user = new(name);
        IdentityResult result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return null;
        }
        db.Add(new Player { UserId = user.Id });
        List<Stock> initial = await db.Set<Item>()
            .Where(i => i.InitialQty > 0)
            .Select(i => new Stock
            {
                PlayerId = user.Id,
                ItemId = i.Id,
                Quantity = i.InitialQty
            }).ToListAsync();
        db.AddRange(initial);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return user;
    }

    /// <summary>Назначает роль только из консоли владельца.</summary>
    public async Task PromoteAsync(string name)
    {
        IdentityUser user = await users.FindByNameAsync(name)
            ?? throw new InvalidOperationException("Игрок не найден");
        if (!await roles.RoleExistsAsync("Admin"))
        {
            IdentityResult created = await roles.CreateAsync(
                new IdentityRole("Admin"));
            if (!created.Succeeded)
            {
                throw new InvalidOperationException("Ошибка роли");
            }
        }
        if (!await users.IsInRoleAsync(user, "Admin"))
        {
            IdentityResult saved = await users.AddToRoleAsync(user, "Admin");
            if (!saved.Succeeded)
            {
                throw new InvalidOperationException("Ошибка назначения");
            }
        }
        Console.WriteLine("Роль выдана. Войдите заново.");
    }
}
