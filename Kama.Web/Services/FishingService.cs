using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Одна команда игрока соответствует одной записи изменений.</summary>
public sealed class FishingService(GameDb db, TimeProvider clock)
{
    /// <summary>Выбирает активную попытку только владельца.</summary>
    public Task<Cast?> ActiveAsync(string owner) =>
        db.Set<Cast>().SingleOrDefaultAsync(c => c.PlayerId == owner
            && (c.State == "Waiting" || c.State == "Reeling"
                || c.State == "PendingChoice"));

    /// <summary>Проверяет снаряжение и рассчитывает поклёвку.</summary>
    public async Task<Cast> StartAsync(Player p, int riverId,
        int rod, int floatId, int bait, decimal distance)
    {
        River? river = await db.Set<River>().FindAsync(riverId);
        if (river == null || !Rules.Open(p, river)
            || await ActiveAsync(p.UserId) != null)
        {
            throw new GameError("Река закрыта или уже есть заброс.");
        }
        long level = Rules.Level(p.TotalXp);
        int owned = await (
            from s in db.Set<Stock>()
            join i in db.Set<Item>() on s.ItemId equals i.Id
            where s.PlayerId == p.UserId && s.Quantity > 0
                && i.RequiredLevel <= level
                && ((i.Id == bait && i.Kind == "Bait")
                || (i.Id == rod && i.Kind == "Rod")
                || (i.Id == floatId && i.Kind == "Float"))
            select i).CountAsync();
        if (owned != 3)
        {
            throw new GameError("Проверьте снасти и запас наживки.");
        }
        Candidate[] options = await (
            from h in db.Set<Habitat>()
            join b in db.Set<Preference>() on h.FishId equals b.FishId
            join f in db.Set<Species>() on h.FishId equals f.Id
            where h.RiverId == riverId && b.BaitId == bait
                && b.Affinity > 0
            orderby f.Id
            select new Candidate(f, (long)h.Population * b.Affinity))
            .ToArrayAsync();
        long[] weights = options.Select(o => o.Weight).ToArray();
        long total = weights.Sum();
        if (total == 0)
        {
            throw new GameError("Попробуйте другую наживку.");
        }
        Random rng = Random.Shared;
        Species fish = options[Rules.Select(weights,
            rng.NextInt64(1, total + 1))].Fish;
        double factor = Math.Sqrt(100000.0 / total);
        int wait = rng.Next((int)(800 * factor),
            (int)(7000 * factor)) + rng.Next(200, 3500);
        DateTime now = clock.GetUtcNow().UtcDateTime;
        DateTime bite = now.AddMilliseconds(wait);
        Cast cast = new()
        {
            Id = Guid.NewGuid(), PlayerId = p.UserId,
            RiverId = riverId, RodId = rod, FloatId = floatId,
            BaitId = bait, FishId = fish.Id, State = "Waiting",
            WeightG = Rules.Weight(fish, rng.NextDouble(), rng.NextDouble()),
            Distance = Math.Clamp(distance, .6m, 1m),
            StartedAt = now, LastAt = now,
            BiteAt = bite, HookDeadline = bite.AddSeconds(2)
        };
        p.Version++;
        db.Add(cast);
        await db.SaveChangesAsync();
        return cast;
    }

    /// <summary>Применяет команду только к ожидаемой версии.</summary>
    public async Task<Cast> MoveAsync(Player p, Guid id,
        long sequence, string command)
    {
        Cast? cast = await ActiveAsync(p.UserId);
        if (cast == null || cast.Id != id || sequence != cast.Sequence)
        {
            throw new GameError("Состояние изменилось. Обновите страницу.");
        }
        DateTime now = clock.GetUtcNow().UtcDateTime;
        if (cast.State == "Waiting")
        {
            if (command is not ("Hook" or "Cancel" or "Tick"))
            {
                throw new GameError("Дождитесь поклёвки.");
            }
            if (now >= cast.HookDeadline)
            {
                cast.State = "Missed";
            }
            else if (command != "Tick")
            {
                cast.State = command == "Cancel" || now < cast.BiteAt
                    ? "Cancelled" : "Reeling";
            }
            cast.LastAt = now;
        }
        else if (cast.State == "Reeling")
        {
            Rules.Advance(cast, now);
            if (cast.State == "PendingChoice")
            {
                Species fish = await db.Set<Species>().SingleAsync(
                    f => f.Id == cast.FishId);
                Stock bait = await db.Set<Stock>().SingleAsync(
                    s => s.PlayerId == p.UserId && s.ItemId == cast.BaitId);
                Catch result = Rules.Reward(cast, fish);
                db.Add(result);
                p.TotalXp += result.BaseXp;
                bait.Quantity--;
                p.Version++;
            }
            else if (cast.State == "Reeling")
            {
                if (command == "Cancel")
                {
                    cast.State = "Cancelled";
                }
                cast.Reeling = command switch
                {
                    "Pull" => true, "Rest" => false, _ => cast.Reeling
                };
            }
        }
        else
        {
            Catch fish = await db.Set<Catch>().SingleAsync(
                f => f.AttemptId == id);
            if (!Rules.Decide(p, fish, command))
            {
                throw new GameError("Выберите награду.");
            }
            cast.State = "Completed";
            p.Version++;
        }
        cast.Sequence++;
        await db.SaveChangesAsync();
        return cast;
    }

    /// <summary>Вид и его относительный вес выбора.</summary>
    private sealed record Candidate(Species Fish, long Weight);
}

/// <summary>Безопасное сообщение об ошибке действия.</summary>
public sealed class GameError(string message) : Exception(message);
