using System.Runtime.InteropServices;

namespace Encore.Media;

/// <summary>
/// Loudness of the bass, middle and high notes the PC is playing. The sound is measured in memory and never kept.
/// </summary>
/// <remarks>Windows' own volume meter is no use here: it sits at maximum all through loud music.</remarks>
public sealed class SoundMeter
{
    private const int RenderDevices = 0, MultimediaRole = 1, AllContexts = 23, Loopback = 0x20000, SilentPacket = 2;
    private const double BassBelowHz = 150, HighAboveHz = 2000;

    private IAudioClient? _client;
    private ICapture? _capture;
    private string? _deviceId;
    private DateTime _checkedAt, _heardAt;
    private int _channels, _rate;
    private float _low, _mid;
    private double[] _last = new double[3];

    /// <summary>Loudness since the last call: bass, middle, high.</summary>
    public double[] Read()
    {
        if (DateTime.UtcNow - _checkedAt > TimeSpan.FromSeconds(2)) FollowDefaultDevice();
        if (_capture is null) return new double[3];

        var sum = new double[3];
        long count = 0;
        float lowStep = Step(BassBelowHz), midStep = Step(HighAboveHz);
        while (true)
        {
            if (_capture.GetNextPacketSize(out var size) != 0) { Close(); return new double[3]; }
            if (size == 0) break;
            if (_capture.GetBuffer(out var data, out var frames, out var flags, out _, out _) != 0) { Close(); return new double[3]; }
            var samples = new float[frames * _channels];
            if ((flags & SilentPacket) == 0) Marshal.Copy(data, samples, 0, samples.Length);
            _capture.ReleaseBuffer(frames);
            for (var frame = 0; frame < frames; frame++)
            {
                float mono = 0;
                for (var channel = 0; channel < _channels; channel++) mono += samples[frame * _channels + channel];
                mono /= _channels;
                _low += lowStep * (mono - _low);
                _mid += midStep * (mono - _mid);
                sum[0] += _low * _low;
                sum[1] += (_mid - _low) * (_mid - _low);
                sum[2] += (mono - _mid) * (mono - _mid);
            }
            count += frames;
        }

        if (count > 0)
        {
            _heardAt = DateTime.UtcNow;
            _last = [.. sum.Select(s => Math.Sqrt(s / count))];
        }
        else if (DateTime.UtcNow - _heardAt > TimeSpan.FromMilliseconds(150)) _last = new double[3];   // nothing arrives in silence
        return _last;
    }

    /// <summary>Stops listening, for when nothing is playing.</summary>
    public void Close()
    {
        if (_capture is not null) Marshal.ReleaseComObject(_capture);
        if (_client is not null) { _client.Stop(); Marshal.ReleaseComObject(_client); }
        _capture = null;
        _client = null;
        _deviceId = null;
    }

    private float Step(double hertz) => (float)(1 - Math.Exp(-2 * Math.PI * hertz / _rate));

    private void FollowDefaultDevice()
    {
        _checkedAt = DateTime.UtcNow;
        var enumerator = (IDeviceEnumerator)new DeviceEnumerator();
        if (enumerator.GetDefaultAudioEndpoint(RenderDevices, MultimediaRole, out var device) != 0) { Close(); return; }
        if (device.GetId(out var id) != 0 || (id == _deviceId && _capture is not null)) return;

        Close();
        Guid clientId = typeof(IAudioClient).GUID, captureId = typeof(ICapture).GUID;
        if (device.Activate(ref clientId, AllContexts, IntPtr.Zero, out var client) != 0) return;
        _client = (IAudioClient)client;
        if (_client.GetMixFormat(out var format) != 0) { Close(); return; }
        // WAVEFORMATEX: channels at byte 2, rate at 4, bits at 14. Shared mode always mixes in 32-bit float.
        _channels = Marshal.ReadInt16(format, 2);
        _rate = Marshal.ReadInt32(format, 4);
        object? capture = null;
        var ready = Marshal.ReadInt16(format, 14) == 32
            && _client.Initialize(0, Loopback, 5_000_000, 0, format, IntPtr.Zero) == 0
            && _client.GetService(ref captureId, out capture) == 0;
        Marshal.FreeCoTaskMem(format);
        if (!ready) { Close(); return; }
        _capture = (ICapture)capture!;
        _deviceId = id;
        _client.Start();
    }
}
