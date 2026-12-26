using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Страницы игрока и команды рыбалки.</summary>
[Authorize]
public sealed class HomeController(
    GameDb db, FishingService fishing) : Controller
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Заглавная страница.</summary>
    [AllowAnonymous]
    public IActionResult Index() => View();

    /// <summary>Подсказки по управлению.</summary>
    [AllowAnonymous]
    public IActionResult RulesPage() => View();

    /// <summary>Настройки отображения.</summary>
    public IActionResult Settings() => View();

    /// <summary>Профиль текущего пользователя.</summary>
    private Task<Player> ProfileAsync() =>
        db.Set<Player>().SingleAsync(p => p.UserId == Owner);

    /// <summary>Карта с перечнем обитателей.</summary>
    public async Task<IActionResult> Rivers()
    {
        List<River> rivers = await db.Set<River>().AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.RequiredLevel).ToListAsync();
        List<Residents> fish = await (
            from h in db.Set<Habitat>()
            join f in db.Set<Species>() on h.FishId equals f.Id
            select new Residents(h.RiverId, f)).AsNoTracking().ToListAsync();
        return View(new MapPage(await ProfileAsync(), rivers,
            fish, await fishing.ActiveAsync(Owner)));
    }

    /// <summary>Справочник рыб.</summary>
    [AllowAnonymous]
    public async Task<IActionResult> Guide() =>
        View(await db.Set<Species>().AsNoTracking()
            .OrderBy(f => f.Name).ToListAsync());

    /// <summary>Список товаров с остатками одним запросом.</summary>
    private Task<List<Product>> GoodsAsync() => (
        from i in db.Set<Item>()
        join s in db.Set<Stock>().Where(s => s.PlayerId == Owner)
            on i.Id equals s.ItemId into stock
        from row in stock.DefaultIfEmpty()
        orderby i.Kind, i.Price
        select new Product(i, row == null ? 0 : row.Quantity))
        .AsNoTracking().ToListAsync();

    /// <summary>Выбирает доступную наживку для помощи.</summary>
    private static Product? FreeWorm(
        Player player, List<Product> products)
    {
        Product[] baits = products.Where(g => g.Item.Kind == "Bait"
            && g.Item.RequiredLevel <= Rules.Level(player.TotalXp))
            .ToArray();
        if (baits.Length == 0 || !Rules.NeedsWorm(player.Balance,
            baits.Min(g => g.Item.Price),
            products.Any(g => g.Item.Kind == "Bait" && g.Qty > 0)))
        {
            return null;
        }
        return baits.FirstOrDefault(g => g.Item.ImageKey == "worm");
    }

    /// <summary>Выдаёт один экземпляр с проверкой версии.</summary>
    [HttpPost]
    public async Task<IActionResult> Help()
    {
        Player player = await ProfileAsync();
        Product? worm = FreeWorm(player, await GoodsAsync());
        if (worm == null)
        {
            return BadRequest("Сначала используйте доступную наживку.");
        }
        Stock? stock = await db.Set<Stock>().FindAsync(
            Owner, worm.Item.Id);
        if (stock == null)
        {
            stock = new Stock { PlayerId = Owner, ItemId = worm.Item.Id };
            db.Add(stock);
        }
        stock.Quantity = 1;
        player.Version++;
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = "В сумке один бесплатный червь.";
        }
        catch (DbUpdateException)
        {
            TempData["Notice"] = "Запас уже изменился.";
        }
        return RedirectToAction(nameof(Shop));
    }

    /// <summary>Магазин и личный инвентарь.</summary>
    public async Task<IActionResult> Shop(bool owned = false)
    {
        Player player = await ProfileAsync();
        List<Product> goods = await GoodsAsync();
        ViewBag.Help = FreeWorm(player, goods) != null;
        ViewBag.Player = player;
        ViewBag.Owned = owned;
        return View(goods);
    }

    /// <summary>Покупка по цене из справочника.</summary>
    [HttpPost]
    public async Task<IActionResult> Buy(int id)
    {
        Player player = await ProfileAsync();
        Item? item = await db.Set<Item>().FindAsync(id);
        if (item == null)
        {
            return NotFound();
        }
        Stock? stock = await db.Set<Stock>().FindAsync(Owner, id);
        if (stock == null)
        {
            stock = new Stock { ItemId = id, PlayerId = Owner };
            db.Add(stock);
        }
        if (!Rules.Buy(player, item, stock))
        {
            TempData["Notice"] = "Проверьте баланс, уровень и инвентарь.";
        }
        else
        {
            try
            {
                await db.SaveChangesAsync();
                TempData["Notice"] = "В инвентаре — " + item.Name;
            }
            catch (DbUpdateException)
            {
                TempData["Notice"] = "Остатки изменились. Повторите покупку.";
            }
        }
        return RedirectToAction(nameof(Shop));
    }

    /// <summary>Восстанавливает активную попытку.</summary>
    public async Task<IActionResult> Lake(int id)
    {
        Cast? cast = await fishing.ActiveAsync(Owner);
        River? river = await db.Set<River>().FindAsync(cast?.RiverId ?? id);
        if (river == null || (cast == null
            && !Rules.Open(await ProfileAsync(), river)))
        {
            return RedirectToAction(nameof(Rivers));
        }
        Species? fish = null;
        Catch? result = null;
        if (cast?.State == "PendingChoice")
        {
            fish = await db.Set<Species>().FindAsync(cast.FishId);
            result = await db.Set<Catch>().FindAsync(cast.Id);
            ViewBag.Record = !await (
                from old in db.Set<Cast>()
                join hit in db.Set<Catch>() on old.Id equals hit.AttemptId
                where old.PlayerId == Owner && old.Id != cast.Id
                    && old.FishId == cast.FishId
                    && old.WeightG >= cast.WeightG
                select old.Id).AnyAsync();
        }
        return View(new LakePage(river, await GoodsAsync(),
            cast, fish, result));
    }

    /// <summary>Команда браузера без клиентских наград.</summary>
    [HttpPost]
    public async Task<IActionResult> Move(string command,
        Guid id, long sequence, int river, int rod, int floatId,
        int bait, decimal distance)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Проверьте параметры заброса.");
        }
        try
        {
            Player player = await ProfileAsync();
            Cast cast = command == "Start"
                ? await fishing.StartAsync(player, river, rod,
                    floatId, bait, distance / 100)
                : await fishing.MoveAsync(player, id, sequence, command);
            return Json(new
            {
                cast.Id, cast.Sequence, cast.State,
                cast.Distance, cast.Tension,
                wait = (cast.BiteAt - DateTime.UtcNow).TotalMilliseconds
            });
        }
        catch (GameError error)
        {
            return BadRequest(error.Message);
        }
        catch (DbUpdateException)
        {
            return Conflict("Попытка изменилась. Обновите страницу.");
        }
    }

    /// <summary>Общий зачёт по каждому виду рыбы.</summary>
    public async Task<IActionResult> Records()
    {
        List<RecordLine> records = await (
            from c in db.Set<Cast>()
            join f in db.Set<Species>() on c.FishId equals f.Id
            join r in db.Set<River>() on c.RiverId equals r.Id
            join u in db.Users on c.PlayerId equals u.Id
            join hit in db.Set<Catch>() on c.Id equals hit.AttemptId
            group new { c, f, u, r, hit } by f.Id into g
            select g.OrderByDescending(x => x.c.WeightG)
                .ThenBy(x => x.hit.CaughtAt)
                .Select(x => new RecordLine(x.f.Name,
                    x.u.UserName!, x.r.Name, x.c.WeightG,
                    x.hit.CaughtAt)).First()).ToListAsync();
        return View(records);
    }

    /// <summary>Личные рекорды и журнал по двадцать строк.</summary>
    public async Task<IActionResult> Journal(int number = 1)
    {
        if (number is < 1 or > 100000)
        {
            return BadRequest();
        }
        // Анонимная проекция позволяет EF собрать один JOIN.
        var query =
            from c in db.Set<Cast>()
            join f in db.Set<Species>() on c.FishId equals f.Id
            join r in db.Set<River>() on c.RiverId equals r.Id
            join result in db.Set<Catch>() on c.Id equals result.AttemptId
            where c.PlayerId == Owner
            select new { c, f, r, result };
        var totals = await query.GroupBy(x => x.c.PlayerId)
            .Select(g => new
            {
                Count = g.Count(),
                Trophies = g.Count(x => x.result.IsTrophy),
                Max = g.Max(x => x.c.WeightG)
            }).SingleOrDefaultAsync();
        ViewBag.Count = totals?.Count ?? 0;
        ViewBag.Trophies = totals?.Trophies ?? 0;
        ViewBag.Max = totals?.Max ?? 0;
        List<Entry> rows = await query
            .OrderByDescending(x => x.result.CaughtAt)
            .Skip((number - 1) * 20).Take(21)
            .Select(x => new Entry(x.f.Name, x.f.ImageKey,
                x.r.Name, x.c.WeightG, x.result.CaughtAt,
                x.result.IsTrophy, x.result.Decision,
                x.result.BaseXp, x.result.SaleValue)).ToListAsync();
        List<Entry> best = await query.GroupBy(x => x.f.Id)
            .Select(g => g.OrderByDescending(x => x.c.WeightG)
                .ThenBy(x => x.result.CaughtAt)
                .Select(x => new Entry(x.f.Name, x.f.ImageKey,
                    x.r.Name, x.c.WeightG, x.result.CaughtAt,
                    x.result.IsTrophy, x.result.Decision,
                    x.result.BaseXp, x.result.SaleValue)).First())
            .ToListAsync();
        return View(new LogPage(await ProfileAsync(), rows, best, number));
    }
}

