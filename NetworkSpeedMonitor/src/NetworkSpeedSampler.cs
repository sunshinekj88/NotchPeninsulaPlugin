using System.Diagnostics;

namespace NetworkSpeedMonitor;

/// <summary>
/// Turns cumulative adapter octet counters into bytes-per-second rates. Sampling happens
/// once per second from the host timer; elapsed time comes from Stopwatch so delayed ticks
/// still produce a correct average instead of an inflated rate.
/// </summary>
internal sealed class NetworkSpeedSampler : INetworkSnapshotSource, IDisposable
{
    private readonly Func<IReadOnlyList<RawInterface>> _reader;
    private readonly Func<long> _clock;
    private readonly object _gate = new();
    private readonly Dictionary<ulong, AdapterState> _states = new();
    private NetworkSnapshot _current = NetworkSnapshot.Empty;
    private long _lastTimestamp;
    private bool _hasBaseline;
    private int _disposed;

    public NetworkSpeedSampler(Func<IReadOnlyList<RawInterface>> reader, Func<long>? clock = null)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _clock = clock ?? Stopwatch.GetTimestamp;
    }

    public NetworkSnapshot Current => Volatile.Read(ref _current);

    /// <summary>
    /// Captures one sample. The first call establishes a baseline and reports zero rates.
    /// </summary>
    public NetworkSnapshot Sample()
    {
        if (Volatile.Read(ref _disposed) != 0) return Current;

        IReadOnlyList<RawInterface> rows;
        long now;
        try
        {
            rows = _reader() ?? Array.Empty<RawInterface>();
            now = _clock();
        }
        catch
        {
            // Keep the last good snapshot. The next successful sample spans the skipped
            // interval and still yields a correct average.
            return Current;
        }

        lock (_gate)
        {
            if (_disposed != 0) return _current;

            double elapsedSeconds = 0d;
            if (_hasBaseline)
            {
                long delta = now - _lastTimestamp;
                if (delta <= 0) return _current;
                elapsedSeconds = delta / (double)Stopwatch.Frequency;
                // Ignore accidental near-simultaneous ticks; keep the previous baseline.
                if (elapsedSeconds < 0.05d) return _current;
            }

            List<RawInterface> prepared = NetworkAdapterFilter.Prepare(rows);
            var nextStates = new Dictionary<ulong, AdapterState>(prepared.Count);
            var adapters = new List<AdapterSnapshot>(prepared.Count);
            double totalReceive = 0d;
            double totalSend = 0d;

            foreach (RawInterface raw in prepared)
            {
                _states.TryGetValue(raw.Key, out AdapterState? previous);

                double receiveRate = 0d;
                double sendRate = 0d;
                if (_hasBaseline && previous != null)
                {
                    if (raw.InOctets >= previous.InOctets)
                        receiveRate = (raw.InOctets - previous.InOctets) / elapsedSeconds;
                    if (raw.OutOctets >= previous.OutOctets)
                        sendRate = (raw.OutOctets - previous.OutOctets) / elapsedSeconds;
                }

                float[] receiveHistory = NextHistory(previous?.ReceiveHistory, (float)receiveRate);
                float[] sendHistory = NextHistory(previous?.SendHistory, (float)sendRate);
                nextStates[raw.Key] = new AdapterState(
                    raw.InOctets, raw.OutOctets, receiveHistory, sendHistory);

                string name = string.IsNullOrWhiteSpace(raw.Name)
                    ? (string.IsNullOrWhiteSpace(raw.Description) ? "未命名适配器" : raw.Description)
                    : raw.Name;
                string description = string.IsNullOrWhiteSpace(raw.Description) ? "" : raw.Description;
                adapters.Add(new AdapterSnapshot(
                    raw.Key,
                    name,
                    description,
                    raw.IsHardware,
                    receiveRate,
                    sendRate,
                    receiveHistory,
                    sendHistory));

                totalReceive += receiveRate;
                totalSend += sendRate;
            }

            _states.Clear();
            foreach (KeyValuePair<ulong, AdapterState> entry in nextStates)
                _states[entry.Key] = entry.Value;

            _lastTimestamp = now;
            _hasBaseline = true;

            var snapshot = new NetworkSnapshot(adapters.ToArray(), totalReceive, totalSend);
            Volatile.Write(ref _current, snapshot);
            return snapshot;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_gate)
        {
            _states.Clear();
        }
    }

    private static float[] NextHistory(float[]? previous, float current)
    {
        const int length = NetworkSnapshot.HistoryLength;
        var next = new float[length];
        if (previous != null && previous.Length == length)
        {
            Array.Copy(previous, 1, next, 0, length - 1);
        }
        next[length - 1] = float.IsFinite(current) ? Math.Max(0f, current) : 0f;
        return next;
    }

    private sealed record AdapterState(
        ulong InOctets,
        ulong OutOctets,
        float[] ReceiveHistory,
        float[] SendHistory);
}
