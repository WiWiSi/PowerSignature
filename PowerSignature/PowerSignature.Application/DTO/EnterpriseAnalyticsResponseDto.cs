namespace PowerSignature.Application.DTO;

/// <summary>
/// Ответ с аналитическими показателями по предприятию или выбранному цеху.
/// </summary>
public sealed class EnterpriseAnalyticsResponseDto
{
    /// <summary>
    /// Режим формирования аналитики.
    /// </summary>
    public string Mode { get; set; } = null!;

    /// <summary>
    /// Тип группировки данных.
    /// </summary>
    public string GroupType { get; set; } = null!;

    /// <summary>
    /// Сводные показатели за выбранный период.
    /// </summary>
    public AnalyticsSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Данные для диаграммы загрузки по группам.
    /// </summary>
    public List<LoadChartItemDto> LoadChart { get; set; } = [];

    /// <summary>
    /// Данные для графика динамики состояний по дням.
    /// </summary>
    public List<LoadDynamicsItemDto> LoadDynamics { get; set; } = [];

    /// <summary>
    /// Сводная таблица аналитических показателей.
    /// </summary>
    public List<SummaryTableItemDto> SummaryTable { get; set; } = [];

    /// <summary>
    /// Структура времени по состояниям оборудования.
    /// </summary>
    public List<TimeStructureItemDto> TimeStructure { get; set; } = [];

    /// <summary>
    /// Список неопознанных производственных циклов.
    /// </summary>
    public List<UnknownCycleDto> UnknownCycles { get; set; } = [];
}

/// <summary>
/// Сводные аналитические показатели за период.
/// </summary>
public sealed class AnalyticsSummaryDto
{
    /// <summary>
    /// Средняя длительность производственного цикла в секундах.
    /// </summary>
    public int AvgCycleSec { get; set; }

    /// <summary>
    /// Средняя длительность производственного цикла в текстовом виде.
    /// </summary>
    public string AvgCycleText { get; set; } = null!;

    /// <summary>
    /// Суммарное время простоя в секундах.
    /// </summary>
    public int TotalIdleSec { get; set; }

    /// <summary>
    /// Суммарное время простоя в текстовом виде.
    /// </summary>
    public string TotalIdleText { get; set; } = null!;

    /// <summary>
    /// Средняя достоверность распознавания, в процентах.
    /// </summary>
    public double AvgConfidencePercent { get; set; }

    /// <summary>
    /// Доля неопознанных циклов, в процентах.
    /// </summary>
    public double UnknownCyclesPercent { get; set; }

    /// <summary>
    /// Средняя загрузка оборудования, в процентах.
    /// </summary>
    public double AvgUtilizationPercent { get; set; }

    /// <summary>
    /// Количество завершенных производственных циклов.
    /// </summary>
    public int ProductionCyclesCount { get; set; }
}

/// <summary>
/// Элемент диаграммы загрузки.
/// </summary>
public sealed class LoadChartItemDto
{
    /// <summary>
    /// Идентификатор группы.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Наименование группы.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Процент загрузки.
    /// </summary>
    public double UtilizationPercent { get; set; }
}

/// <summary>
/// Элемент динамики состояний по дате.
/// </summary>
public sealed class LoadDynamicsItemDto
{
    /// <summary>
    /// Дата среза аналитики.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Доля простоя, в процентах.
    /// </summary>
    public double IdlePercent { get; set; }

    /// <summary>
    /// Доля времени в работе, в процентах.
    /// </summary>
    public double LoadPercent { get; set; }

    /// <summary>
    /// Доля времени в состоянии "Нужна проверка", в процентах.
    /// </summary>
    public double NeedCheckPercent { get; set; }

    /// <summary>
    /// Доля времени в состоянии "Нет связи", в процентах.
    /// </summary>
    public double NoConnectionPercent { get; set; }
}

/// <summary>
/// Строка сводной таблицы аналитики.
/// </summary>
public sealed class SummaryTableItemDto
{
    /// <summary>
    /// Идентификатор группы.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Наименование группы.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Время простоя в секундах.
    /// </summary>
    public int IdleSec { get; set; }

    /// <summary>
    /// Время работы в секундах.
    /// </summary>
    public int WorkSec { get; set; }

    /// <summary>
    /// Время в состоянии "Нужна проверка" в секундах.
    /// </summary>
    public int ReviewSec { get; set; }

    /// <summary>
    /// Время отсутствия связи в секундах.
    /// </summary>
    public int OfflineSec { get; set; }

    /// <summary>
    /// Количество производственных циклов.
    /// </summary>
    public int CyclesCount { get; set; }

    /// <summary>
    /// Время простоя в текстовом виде.
    /// </summary>
    public string IdleTimeText { get; set; } = null!;

    /// <summary>
    /// Время работы в текстовом виде.
    /// </summary>
    public string WorkTimeText { get; set; } = null!;

    /// <summary>
    /// Количество единиц оборудования в группе.
    /// </summary>
    public int MachinesCount { get; set; }

    /// <summary>
    /// Количество неопознанных циклов.
    /// </summary>
    public int UnknownCycles { get; set; }

    /// <summary>
    /// Доля неопознанных циклов, в процентах.
    /// </summary>
    public double UnknownPercent { get; set; }

    /// <summary>
    /// Время отсутствия связи в текстовом виде.
    /// </summary>
    public string OfflineTimeText { get; set; } = null!;

    /// <summary>
    /// Средняя достоверность распознавания, в процентах.
    /// </summary>
    public double ConfidencePercent { get; set; }

    /// <summary>
    /// Средняя загрузка оборудования, в процентах.
    /// </summary>
    public double UtilizationPercent { get; set; }
}

/// <summary>
/// Элемент структуры времени по состояниям.
/// </summary>
public sealed class TimeStructureItemDto
{
    /// <summary>
    /// Наименование состояния.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Доля времени в данном состоянии, в процентах.
    /// </summary>
    public double Percent { get; set; }

    /// <summary>
    /// Продолжительность состояния в секундах.
    /// </summary>
    public int DurationSec { get; set; }
}

/// <summary>
/// Информация о неопознанном производственном цикле.
/// </summary>
public sealed class UnknownCycleDto
{
    /// <summary>
    /// Наименование оборудования.
    /// </summary>
    public string Machine { get; set; } = null!;

    /// <summary>
    /// Наименование участка.
    /// </summary>
    public string Section { get; set; } = null!;

    /// <summary>
    /// Время начала цикла.
    /// </summary>
    public DateTimeOffset StartAt { get; set; }

    /// <summary>
    /// Имя файла с сырой сигнатурой цикла.
    /// </summary>
    public string FileName { get; set; } = null!;

    /// <summary>
    /// Время начала цикла в кратком текстовом виде.
    /// </summary>
    public string TimeText { get; set; } = null!;

    /// <summary>
    /// Наименование цеха.
    /// </summary>
    public string Workshop { get; set; } = null!;

    /// <summary>
    /// Идентификатор оборудования.
    /// </summary>
    public Guid MachineId { get; set; }

    /// <summary>
    /// Путь к raw-файлу производственного цикла.
    /// </summary>
    public string CycleRawUri { get; set; } = null!;

    /// <summary>
    /// Длительность цикла в секундах.
    /// </summary>
    public int DurationSec { get; set; }

    /// <summary>
    /// Длительность цикла в текстовом виде.
    /// </summary>
    public string DurationText { get; set; } = null!;

    /// <summary>
    /// Достоверность распознавания, в процентах.
    /// </summary>
    public double ConfidencePercent { get; set; }

    /// <summary>
    /// Идентификатор производственного цикла.
    /// </summary>
    public Guid ProductionCycleId { get; set; }
}
