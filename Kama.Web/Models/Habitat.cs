using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kama;

/// <summary>Численность вида в реке.</summary>
[Table("river_fish")]
[PrimaryKey(nameof(RiverId), nameof(FishId))]
public sealed class Habitat
{
    /// <summary>Река.</summary>
    [Column("river_id")]
    public int RiverId { get; set; }

    /// <summary>Вид.</summary>
    [Column("fish_id")]
    public int FishId { get; set; }

    /// <summary>Численность.</summary>
    [Column("population")]
    public int Population { get; set; }
}
