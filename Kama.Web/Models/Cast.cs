using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Состояние заброса.</summary>
[Table("fishing_attempts")]
[PrimaryKey(nameof(Id))]
public sealed class Cast
{
    /// <summary>Код.</summary>
    [Column("id")]
    public Guid Id { get; set; }

    /// <summary>Игрок.</summary>
    [Column("player_id")]
    public string PlayerId { get; set; } = "";

    /// <summary>Река.</summary>
    [Column("river_id")]
    public int RiverId { get; set; }

    /// <summary>Вид.</summary>
    [Column("fish_id")]
    public int FishId { get; set; }

    /// <summary>Удочка.</summary>
    [Column("rod_id")]
    public int RodId { get; set; }

    /// <summary>Поплавок.</summary>
    [Column("float_id")]
    public int FloatId { get; set; }

    /// <summary>Наживка.</summary>
    [Column("bait_id")]
    public int BaitId { get; set; }

    /// <summary>Масса г.</summary>
    [Column("weight_g")]
    public int WeightG { get; set; }

    /// <summary>Этап.</summary>
    [Column("state")]
    public string State { get; set; } = "";

    /// <summary>Начало.</summary>
    [Column("started_at")]
    public DateTime StartedAt { get; set; }

    /// <summary>Поклёвка.</summary>
    [Column("bite_at")]
    public DateTime BiteAt { get; set; }

    /// <summary>Конец окна.</summary>
    [Column("hook_deadline")]
    public DateTime HookDeadline { get; set; }

    /// <summary>Последняя команда.</summary>
    [Column("last_at")]
    public DateTime LastAt { get; set; }

    /// <summary>Удержание.</summary>
    [Column("reeling")]
    public bool Reeling { get; set; }

    /// <summary>Расстояние.</summary>
    [Column("distance")]
    public decimal Distance { get; set; }

    /// <summary>Натяжение.</summary>
    [Column("tension")]
    public decimal Tension { get; set; }

    /// <summary>Номер команды.</summary>
    [Column("sequence")]
    public long Sequence { get; set; }
}
