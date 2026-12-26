using Kama;

namespace Kama.Tests;

/// <summary>Проверки правил без случайности и базы.</summary>
public class RulesTests
{
    /// <summary>Сравнивает крайние веса накопленных интервалов.</summary>
    [Theory]
    [InlineData(3500, 0)]
    [InlineData(3501, 1)]
    [InlineData(12650, 3)]
    public void Selection(int draw, int expected)
    {
        Assert.Equal(expected, Rules.Select(
            [3500, 4000, 4850, 300], draw));
    }

    /// <summary>Нулевой вес не даёт кандидата.</summary>
    [Fact]
    public void EmptySelection()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Rules.Select([0], 1));
    }

    /// <summary>На границе начинается новый интервал.</summary>
    [Theory]
    [InlineData(0, 100)]
    [InlineData(.5555, 210)]
    [InlineData(.8079, 320)]
    [InlineData(.8923, 490)]
    [InlineData(.9595, 720)]
    [InlineData(.9871, 910)]
    [InlineData(.9961, 1010)]
    public void WeightBands(double u, int expected)
    {
        Species fish = new() { MinG = 100, MaxG = 1100 };
        Assert.Equal(expected, Rules.Weight(fish, u, 0));
    }

    /// <summary>Трофей, выбор и защита от повтора.</summary>
    [Theory]
    [InlineData("Sell")]
    [InlineData("Release")]
    public void RewardOnce(string choice)
    {
        Species fish = new()
        {
            QualifyingG = 300, TrophyG = 650,
            XpRate = .013m, MoneyRate = .0048m
        };
        Cast cast = new() { WeightG = 649 };
        Assert.False(Rules.Reward(cast, fish).IsTrophy);
        cast.WeightG++;
        Catch result = Rules.Reward(cast, fish);
        Assert.True(result.IsTrophy);
        Player p = new() { TotalXp = 290 + result.BaseXp };
        Assert.True(Rules.Decide(p, result, choice));
        Assert.False(Rules.Decide(p, result, "Sell"));
        Assert.Equal(choice == "Sell" ? 6.24m : 0m, p.Balance);
        Assert.Equal(choice == "Sell" ? 298.45m : 306.9m,
            p.TotalXp);
        Assert.Equal(choice == "Sell" ? 0L : 1L,
            Rules.Level(p.TotalXp));
    }

    /// <summary>Проверяет уровень и закрытие реки.</summary>
    [Fact]
    public void RiverAccess()
    {
        River river = new() { RequiredLevel = 1, IsActive = true };
        Player p = new() { TotalXp = 299.99m };
        Assert.False(Rules.Open(p, river));
        p.TotalXp += .01m;
        Assert.True(Rules.Open(p, river));
        river.IsActive = false;
        Assert.False(Rules.Open(p, river));
    }

    /// <summary>Проверяет цену пачки и отсутствие долга.</summary>
    [Fact]
    public void Purchase()
    {
        Player p = new() { Balance = 3.5m };
        Item bait = new() { Kind = "Bait", Price = 3.5m, PackSize = 10 };
        Stock s = new();
        Assert.True(Rules.Buy(p, bait, s));
        Assert.False(Rules.Buy(p, bait, s));
        Assert.Equal(0m, p.Balance);
        Assert.Equal(10, s.Quantity);
    }

    /// <summary>Снасть не покупается повторно.</summary>
    [Fact]
    public void UniqueRod()
    {
        Player p = new() { Balance = 70 };
        Item rod = new() { Kind = "Rod", Price = 35, PackSize = 1 };
        Stock s = new();
        Assert.True(Rules.Buy(p, rod, s));
        Assert.False(Rules.Buy(p, rod, s));
        Assert.Equal(35, p.Balance);
        Assert.Equal(1, s.Quantity);
    }

    /// <summary>Бесплатный червь только в безвыходной ситуации.</summary>
    [Fact]
    public void EmergencyBait()
    {
        Assert.True(Rules.NeedsWorm(3.49m, 3.5m, false));
        Assert.False(Rules.NeedsWorm(3.5m, 3.5m, false));
        Assert.False(Rules.NeedsWorm(0, 3.5m, true));
    }

    /// <summary>При длинном шаге решает первое событие.</summary>
    [Theory]
    [InlineData(50, "PendingChoice")]
    [InlineData(12000, "Escaped")]
    public void Reel(int grams, string expected)
    {
        Cast cast = new()
        {
            State = "Reeling", Reeling = true,
            Distance = 1, WeightG = grams
        };
        Rules.Advance(cast, cast.LastAt.AddSeconds(5));
        Assert.Equal(expected, cast.State);
    }
}
