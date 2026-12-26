using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Kama;

/// <summary>Редактор разрешённых игровых данных.</summary>
[Area("Admin"), Authorize(Roles = "Admin")]
public sealed class CatalogController(GameDb db) : Controller
{
    /// <summary>Единственный список доступных моделей.</summary>
    public static readonly Dictionary<string, string> Titles = new()
    {
        ["River"] = "Реки", ["Species"] = "Рыбы",
        ["Item"] = "Товары", ["Habitat"] = "Места обитания",
        ["Preference"] = "Наживки", ["Player"] = "Профили",
        ["Stock"] = "Инвентарь", ["Cast"] = "Забросы",
        ["Catch"] = "Уловы"
    };

    /// <summary>Русские названия полей.</summary>
    public static readonly Dictionary<string, string> Labels = new()
    {
        ["UserId"] = "Код аккаунта",
        ["TotalXp"] = "Опыт",
        ["Balance"] = "Баланс",
        ["Version"] = "Версия",
        ["Id"] = "Код",
        ["Name"] = "Название",
        ["Description"] = "Описание",
        ["ImageKey"] = "Ключ картинки",
        ["RequiredLevel"] = "Уровень",
        ["WaterLine"] = "Граница воды",
        ["IsActive"] = "Открыта",
        ["MinG"] = "Минимум г",
        ["MaxG"] = "Максимум г",
        ["QualifyingG"] = "Зачёт г",
        ["TrophyG"] = "Трофей г",
        ["XpRate"] = "Опыт за грамм",
        ["MoneyRate"] = "Монет за грамм",
        ["Difficulty"] = "Сложность",
        ["RiverId"] = "Река",
        ["FishId"] = "Вид",
        ["Population"] = "Численность",
        ["Kind"] = "Тип",
        ["Price"] = "Цена",
        ["PackSize"] = "Упаковка",
        ["InitialQty"] = "На старте",
        ["BaitId"] = "Наживка",
        ["Affinity"] = "Привлекательность",
        ["PlayerId"] = "Игрок",
        ["ItemId"] = "Предмет",
        ["Quantity"] = "Количество",
        ["RodId"] = "Удочка",
        ["FloatId"] = "Поплавок",
        ["WeightG"] = "Масса г",
        ["State"] = "Этап",
        ["StartedAt"] = "Начало",
        ["BiteAt"] = "Поклёвка",
        ["HookDeadline"] = "Конец окна",
        ["LastAt"] = "Последняя команда",
        ["Reeling"] = "Удержание",
        ["Distance"] = "Расстояние",
        ["Tension"] = "Натяжение",
        ["Sequence"] = "Номер команды",
        ["AttemptId"] = "Заброс",
        ["CaughtAt"] = "Время улова",
        ["BaseXp"] = "Опыт за улов",
        ["SaleValue"] = "Стоимость",
        ["IsTrophy"] = "Трофей",
        ["Decision"] = "Решение",
    };

    /// <summary>Выводит одну страницу в стабильном порядке.</summary>
    public async Task<IActionResult> Index(
        string table = "River", int page = 1)
    {
        if (!Titles.ContainsKey(table) || page is < 1 or > 100000)
        {
            return BadRequest();
        }
        int skip = (page - 1) * 20;
        IQueryable<object> rows = table switch
        {
            "Player" => db.Set<Player>()
                .OrderBy(x => x.UserId),
            "River" => db.Set<River>()
                .OrderBy(x => x.Id),
            "Species" => db.Set<Species>()
                .OrderBy(x => x.Id),
            "Habitat" => db.Set<Habitat>()
                .OrderBy(x => x.RiverId).ThenBy(x => x.FishId),
            "Item" => db.Set<Item>()
                .OrderBy(x => x.Id),
            "Preference" => db.Set<Preference>()
                .OrderBy(x => x.FishId).ThenBy(x => x.BaitId),
            "Stock" => db.Set<Stock>()
                .OrderBy(x => x.PlayerId).ThenBy(x => x.ItemId),
            "Cast" => db.Set<Cast>()
                .OrderBy(x => x.Id),
            "Catch" => db.Set<Catch>()
                .OrderBy(x => x.AttemptId),
            _ => throw new InvalidOperationException()
        };
        Type type = Type.GetType("Kama." + table)!;
        ViewBag.Fields = type.GetProperties();
        ViewBag.Keys = Keys(type);
        ViewBag.Table = table;
        ViewBag.Number = page;
        ViewBag.Images = Directory.GetFiles(
            Path.Combine(HttpContext.RequestServices
                .GetRequiredService<IWebHostEnvironment>()
                .WebRootPath, "images"), "*.webp")
            .Select(Path.GetFileNameWithoutExtension).ToArray();
        return View(await rows.Skip(skip).Take(21).ToListAsync());
    }

    /// <summary>Читает состав ключа из метаданных EF.</summary>
    private string[] Keys(Type type)
    {
        IEntityType entity = db.Model.FindEntityType(type)!;
        return entity.FindPrimaryKey()!.Properties
            .Select(p => p.Name).ToArray();
    }

    /// <summary>Преобразует поля строго в тип модели.</summary>
    private static object Parse(Type type, string raw)
    {
        string text = raw.Trim();
        if (text.Length is 0 or > 500)
        {
            throw new FormatException();
        }
        if (type == typeof(Guid))
        {
            return Guid.Parse(text);
        }
        if (type == typeof(decimal))
        {
            return decimal.Parse(text.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture);
        }
        return Convert.ChangeType(text, type,
            CultureInfo.InvariantCulture);
    }

    /// <summary>Запрещает редактирование системных полей.</summary>
    public static bool Editable(string table, string name)
    {
        return table switch
        {
            "Cast" or "Catch" => false,
            "Player" => name is "TotalXp" or "Balance",
            _ => name != "Id"
        };
    }

    /// <summary>Изменяет запись по полному первичному ключу.</summary>
    [HttpPost]
    public async Task<IActionResult> Save(
        string table, string operation, int page)
    {
        if (!Titles.ContainsKey(table)
            || operation is not ("add" or "edit" or "delete"))
        {
            return BadRequest();
        }
        try
        {
            await ApplyAsync(table, operation);
            TempData["Notice"] = "Изменения сохранены.";
        }
        catch (Exception ex) when (ex is FormatException
            or OverflowException or DbUpdateException
            or InvalidOperationException or ArgumentException)
        {
            HttpContext.RequestServices
                .GetRequiredService<ILogger<CatalogController>>()
                .LogWarning("Отказ операции {Operation} для {Table}: {Type}",
                    operation, table, ex.GetType().Name);
            TempData["Notice"] = "Операция отклонена. Проверьте " +
                "значения, связи, дубликаты и активные забросы.";
        }
        return RedirectToAction("Index", new { table, page });
    }

    /// <summary>Защищает изменение связанных записей.</summary>
    private async Task ApplyAsync(string table, string operation)
    {
        Type type = Type.GetType("Kama." + table)!;
        string[] keys = Keys(type);
        IFormCollection data = await Request.ReadFormAsync();
        object entity;
        if (operation == "add")
        {
            if (table is "Cast" or "Catch" or "Player")
            {
                throw new FormatException();
            }
            entity = Activator.CreateInstance(type)!;
            db.Add(entity);
        }
        else
        {
            object[] values = keys.Select(k => Parse(
                type.GetProperty(k)!.PropertyType,
                data[k].ToString())).ToArray();
            entity = await db.FindAsync(type, values)
                ?? throw new FormatException();
        }
        if (operation == "delete")
        {
            await DeleteAsync(entity);
        }
        else
        {
            if (entity is Cast or Catch)
            {
                throw new FormatException();
            }
            foreach (PropertyInfo field in type.GetProperties())
            {
                if (Editable(table, field.Name)
                    && (operation == "add" || !keys.Contains(field.Name)))
                {
                    field.SetValue(entity, Parse(field.PropertyType,
                        data[field.Name].ToString()));
                }
            }
            await ValidateAsync(entity);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Проверяет типы предметов и ограничения профиля.</summary>
    private async Task ValidateAsync(object row)
    {
        string? key = row switch
        {
            Item i => i.ImageKey, River r => r.ImageKey,
            Species s => s.ImageKey, _ => null
        };
        if (key != null && (!Regex.IsMatch(key, "^[a-z0-9_]+$")
            || !System.IO.File.Exists(Path.Combine(
                HttpContext.RequestServices
                    .GetRequiredService<IWebHostEnvironment>()
                    .WebRootPath, "images", key + ".webp"))))
        {
            throw new FormatException();
        }
        if (row is Species species && species.Id != 0
            && await db.Set<Cast>().AnyAsync(c => c.FishId == species.Id
                && (c.State == "Waiting" || c.State == "Reeling")))
        {
            throw new FormatException();
        }
        if (row is Item item && item.Id != 0
            && db.Entry(item).Property(i => i.Kind)
                .OriginalValue != item.Kind)
        {
            throw new FormatException();
        }
        if (row is Preference pref && !await db.Set<Item>()
            .AnyAsync(i => i.Id == pref.BaitId && i.Kind == "Bait"))
        {
            throw new FormatException();
        }
        if (row is Stock stock)
        {
            if (stock.Quantity > 1 && !await db.Set<Item>()
                .AnyAsync(i => i.Id == stock.ItemId && i.Kind == "Bait"))
            {
                throw new FormatException();
            }
            await LockPlayerAsync(stock.PlayerId);
        }
        if (row is Player player)
        {
            await LockPlayerAsync(player.UserId);
        }
    }

    /// <summary>Запрещает правки во время ловли.</summary>
    private async Task<Player> LockPlayerAsync(string id)
    {
        Player player = await db.Set<Player>().SingleAsync(
            p => p.UserId == id);
        if (await db.Set<Cast>().AnyAsync(c => c.PlayerId == id
            && (c.State == "Waiting" || c.State == "Reeling"
                || c.State == "PendingChoice")))
        {
            throw new FormatException();
        }
        player.Version++;
        return player;
    }

    /// <summary>Отменяет последствия удаляемого улова.</summary>
    private async Task DeleteAsync(object entity)
    {
        if (entity is Stock stock)
        {
            await LockPlayerAsync(stock.PlayerId);
        }
        if (entity is Cast cast && cast.State is
            "Waiting" or "Reeling" or "PendingChoice")
        {
            throw new FormatException();
        }
        if (entity is Catch fish)
        {
            Cast source = await db.Set<Cast>().SingleAsync(
                c => c.Id == fish.AttemptId);
            Player owner = await LockPlayerAsync(source.PlayerId);
            owner.TotalXp -= fish.BaseXp *
                (fish.Decision == "Release" ? 2 : 1);
            if (fish.Decision == "Sell")
            {
                owner.Balance -= fish.SaleValue;
            }
            Stock? bait = await db.Set<Stock>().FindAsync(
                source.PlayerId, source.BaitId);
            if (bait == null)
            {
                bait = new Stock { PlayerId = source.PlayerId,
                    ItemId = source.BaitId };
                db.Add(bait);
            }
            bait.Quantity++;
            source.State = "Cancelled";
            source.Sequence++;
        }
        if (entity is Player profile)
        {
            Microsoft.AspNetCore.Identity.IdentityUser account =
                await db.Users.SingleAsync(u => u.Id == profile.UserId);
            if (await db.UserRoles.AnyAsync(r => r.UserId == account.Id))
            {
                throw new FormatException();
            }
            db.Remove(profile);
            db.Remove(account);
            return;
        }
        db.Remove(entity);
    }
}
