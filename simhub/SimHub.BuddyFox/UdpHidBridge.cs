using HidLibrary;
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Misfit.BuddyFox
{
    public class UdpHidBridge : IDisposable
    {
        private BuddyFoxSettings _settings;
        private volatile UdpClient _udpClient;
        private volatile HidDevice _device;
        private volatile bool _running;
        private volatile bool _stopRequested;
        private bool _previousLightOn;

        public bool IsRunning => _running;
        public bool IsDeviceConnected => _device is { IsConnected: true };
        public bool WarningLightOn { get; private set; }

        public void Start(BuddyFoxSettings settings)
        {
            _settings = settings;
            _stopRequested = false;
            _previousLightOn = false;

            TryOpenDevice();

            var udpThread = new Thread(UdpLoop) { IsBackground = true, Name = "BuddyFox-UDP" };
            udpThread.Start();

            var watchThread = new Thread(DeviceWatchLoop) { IsBackground = true, Name = "BuddyFox-DeviceWatch" };
            watchThread.Start();
        }

        public void Stop()
        {
            _stopRequested = true;
            try { _udpClient?.Close(); }
            catch
            {
                // ignored
            }

            try { _device?.CloseDevice(); }
            catch
            {
                // ignored
            }

            _device = null;
        }

        public void Dispose() => Stop();

        private void TryOpenDevice()
        {
            try
            {
                int vid = Convert.ToInt32(_settings.VendorIdHex, 16);
                int pid = Convert.ToInt32(_settings.ProductIdHex, 16);
                var device = HidDevices.Enumerate(vid, pid).FirstOrDefault();
                if (device != null)
                {
                    device.OpenDevice();
                    _device = device;
                    SimHub.Logging.Current.Info($"BuddyFox: HID device opened ({_settings.VendorIdHex}:{_settings.ProductIdHex})");
                }
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Warn($"BuddyFox: Could not open HID device - {ex.Message}");
            }
        }

        private void DeviceWatchLoop()
        {
            while (!_stopRequested)
            {
                Thread.Sleep(5000);
                if (_stopRequested) break;
                if (_device == null || !_device.IsConnected)
                    TryOpenDevice();
            }
        }

        private void UdpLoop()
        {
            _running = true;
            SimHub.Logging.Current.Info($"BuddyFox: UDP listener starting on port {_settings.UdpPort}");

            while (!_stopRequested)
            {
                if (_udpClient == null)
                {
                    try
                    {
                        _udpClient = new UdpClient(new IPEndPoint(IPAddress.Loopback, int.Parse(_settings.UdpPort)));
                    }
                    catch (Exception ex)
                    {
                        SimHub.Logging.Current.Warn($"BuddyFox: UDP bind failed - {ex.Message}");
                        Thread.Sleep(250);
                        continue;
                    }
                }

                try
                {
                    var ep = new IPEndPoint(IPAddress.Any, 0);
                    while (!_stopRequested)
                    {
                        byte[] data = _udpClient.Receive(ref ep);
                        int result = ParsePacket(data);
                        if (result >= 0)
                            SetLight(result == 1);
                    }
                }
                catch
                {
                    // ignored
                }
                finally
                {
                    try { _udpClient?.Close(); }
                    catch
                    {
                        // ignored
                    }

                    _udpClient = null;
                }
            }

            _running = false;
        }

        private int ParsePacket(byte[] bytes)
        {
            var s = Encoding.UTF8.GetString(bytes);
            if (s.Contains(_settings.GameLightOn)) return 1;
            if (s.Contains(_settings.GameLightOff)) return 0;
            return -1;
        }

        private void SetLight(bool on)
        {
            if (on == _previousLightOn) return;

            if (_device == null || !_device.IsConnected)
                TryOpenDevice();

            if (_device == null) return;

            try
            {
                HidReport report = _device.CreateReport();
                report.ReportId = 4;
                byte[] bytes = on ? _settings.ParseLightOn() : _settings.ParseLightOff();
                for (int i = 0; i < bytes.Length && i < report.Data.Length; i++)
                    report.Data[i] = bytes[i];
                _device.WriteReport(report);
                WarningLightOn = on;
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Warn($"BuddyFox: HID write failed - {ex.Message}");
            }
            finally
            {
                _previousLightOn = on;
            }
        }
    }
}
