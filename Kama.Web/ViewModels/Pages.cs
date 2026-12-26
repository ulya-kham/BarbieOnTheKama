namespace Kama;

/// <summary>Товар и остаток игрока.</summary>
public record Product(Item Item, int Qty);

/// <summary>Виды в выбранном водоёме.</summary>
public record Residents(int RiverId, Species Fish);

/// <summary>Карта и профиль.</summary>
public record MapPage(Player Owner, List<River> Rivers,
    List<Residents> Residents, Cast? Current);

/// <summary>Игровая сцена и доступные предметы.</summary>
public record LakePage(River River, List<Product> Gear,
    Cast? Current, Species? Fish, Catch? Result);

/// <summary>Строка журнала.</summary>
public record Entry(string Fish, string Image, string River,
    int Grams, DateTime Time, bool Trophy, string? Decision,
    decimal Xp, decimal Price);

/// <summary>Лидер по виду рыбы.</summary>
public record RecordLine(string Fish, string Name,
    string River, int Grams, DateTime At);

/// <summary>Страница истории с личными максимумами.</summary>
public record LogPage(Player Owner, List<Entry> Rows,
    List<Entry> Best, int Number);
