namespace Kama;

/// <summary>Чистые расчёты экономики и ловли.</summary>
public static class Rules
{
    private static readonly double[] Limits =
        [0.5555, 0.8079, 0.8923, 0.9595, 0.9871, 0.9961, 1];
    private static readonly double[] Edges =
        [0, .11, .22, .39, .62, .81, .91, 1];

    /// <summary>Уровень из суммарного опыта.</summary>
    public static long Level(decimal xp) => (long)(xp / 300m);

    /// <summary>Допуск к реке.</summary>
    public static bool Open(Player player, River river) =>
        river.IsActive && Level(player.TotalXp) >= river.RequiredLevel;

    /// <summary>Выбор по накопленным целым весам.</summary>
    public static int Select(long[] weights, long draw)
    {
        if (draw <= 0 || weights.Any(w => w < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(draw));
        }
        for (int i = 0; i < weights.Length; i++)
        {
            draw -= weights[i];
            if (draw <= 0)
            {
                return i;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(draw));
    }

    /// <summary>Масса внутри выбранного диапазона.</summary>
    public static int Weight(Species fish, double u, double v)
    {
        int i = Array.FindIndex(Limits, limit => u < limit);
        double part = Edges[i] + v * (Edges[i + 1] - Edges[i]);
        return (int)Math.Round(fish.MinG +
            part * (fish.MaxG - fish.MinG));
    }

    /// <summary>Снимок наград с округлением до сотых.</summary>
    public static Catch Reward(Cast cast, Species fish)
    {
        int grams = cast.WeightG;
        return new Catch
        {
            AttemptId = cast.Id,
            CaughtAt = cast.LastAt,
            BaseXp = Math.Round(grams * fish.XpRate, 2),
            SaleValue = Math.Round(grams * fish.MoneyRate, 2)
                * (grams >= fish.QualifyingG ? 2 : 1),
            IsTrophy = grams >= fish.TrophyG
        };
    }

    /// <summary>Выбор продажи или бонусного опыта один раз.</summary>
    public static bool Decide(Player p, Catch fish, string choice)
    {
        if (fish.Decision != null || choice is not ("Sell" or "Release"))
        {
            return false;
        }
        fish.Decision = choice;
        if (choice == "Sell")
        {
            p.Balance += fish.SaleValue;
        }
        else
        {
            p.TotalXp += fish.BaseXp;
        }
        return true;
    }

    /// <summary>Помощь при полном исчерпании наживки.</summary>
    public static bool NeedsWorm(decimal balance,
        decimal minimumPrice, bool hasBait) =>
        !hasBait && balance < minimumPrice;

    /// <summary>Проверяет и проводит покупку.</summary>
    public static bool Buy(Player p, Item item, Stock stock)
    {
        if (item.RequiredLevel > Level(p.TotalXp)
            || p.Balance < item.Price || item.Price < 0
            || (item.Kind != "Bait" && stock.Quantity > 0)
            || item.PackSize > int.MaxValue - stock.Quantity)
        {
            return false;
        }
        p.Balance -= item.Price;
        stock.Quantity += item.PackSize;
        p.Version++;
        return true;
    }

    /// <summary>Расчёт первого достижения берега или обрыва.</summary>
    public static void Advance(Cast cast, DateTime now)
    {
        (int period, int fall, int rise) = cast.WeightG switch
        {
            < 100 => (30, 2, 1),
            < 250 => (35, 4, 2),
            < 500 => (35, 5, 3),
            < 1000 => (32, 6, 4),
            < 2500 => (20, 7, 5),
            < 5000 => (20, 10, 7),
            < 10000 => (17, 13, 10),
            _ => (17, 17, 13)
        };
        const decimal shoreMs = 2200m;
        const decimal scale = 200m;
        decimal ms = Math.Max(0, (now - cast.LastAt).Ticks) / 10000m;
        cast.LastAt = now;
        if (!cast.Reeling)
        {
            cast.Distance = Math.Min(1, cast.Distance + ms / shoreMs);
            cast.Tension = Math.Max(0,
                cast.Tension - ms * fall / period / scale);
            return;
        }
        decimal shore = cast.Distance * shoreMs;
        decimal snap = (1 - cast.Tension) * period * scale / rise;
        if (ms >= Math.Min(shore, snap))
        {
            cast.State = shore < snap ? "PendingChoice" : "Escaped";
            ms = Math.Min(shore, snap);
        }
        cast.Distance = Math.Max(0, cast.Distance - ms / shoreMs);
        cast.Tension = Math.Min(1,
            cast.Tension + ms * rise / period / scale);
    }
}
