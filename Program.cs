using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or OverflowException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input)
{
    int desks = input.GetProperty("desks").GetInt32();
    if (desks is < 1 or > 10000)
        throw new ArgumentException("Use 1 to 10000 desks.");

    var idle = new PriorityQueue<int, int>();
    var busy = new PriorityQueue<int, (decimal Time, int Desk)>();
    for (int desk = 1; desk <= desks; desk++)
        idle.Enqueue(desk, desk);

    var jobCounts = new int[desks + 1];
    var busyTimes = new decimal[desks + 1];
    decimal previous = 0, maxWait = 0, sumWait = 0, lastFinish = 0;
    var log = new List<object>();

    foreach (var job in input.GetProperty("jobs").EnumerateArray())
    {
        if (job.GetArrayLength() != 2)
            throw new ArgumentException("Expected arrival and duration.");
        decimal arrival = job[0].GetDecimal();
        decimal duration = job[1].GetDecimal();
        if (arrival < previous || duration <= 0)
            throw new ArgumentException("Expected nonnegative, ordered arrivals and positive durations.");
        previous = arrival;

        while (busy.TryPeek(out int releasedDesk, out var release) && release.Time <= arrival)
        {
            busy.Dequeue();
            idle.Enqueue(releasedDesk, releasedDesk);
        }

        decimal start = arrival;
        if (!idle.TryDequeue(out int desk, out _))
        {
            busy.TryDequeue(out desk, out var available);
            start = available.Time;
        }

        decimal wait = start - arrival;
        decimal finish = start + duration;
        maxWait = Math.Max(maxWait, wait);
        lastFinish = Math.Max(lastFinish, finish);
        sumWait += wait;
        busy.Enqueue(desk, (finish, desk));
        jobCounts[desk]++;
        busyTimes[desk] += duration;
        log.Add(new { desk, arrival, start, finish, wait });
    }

    var utilization = Enumerable.Range(1, desks).Select(desk => new
    {
        desk,
        jobs = jobCounts[desk],
        busyTime = busyTimes[desk],
        busyPct = lastFinish == 0 ? 0 : Math.Round(busyTimes[desk] / lastFinish * 100, 2)
    });
    return new { maxWait, meanWait = log.Count == 0 ? 0 : sumWait / log.Count, lastFinish, log, utilization };
}
