using GameReaderCommon;
using SimHub.Plugins;
using System.Windows.Media;

namespace Misfit.BuddyFox
{
    [PluginDescription("Drives a BuddyFox UFC USB HID warning light from DCS World cockpit data via UDP")]
    [PluginAuthor("Chris Tartamella")]
    [PluginName("Buddy Fox UFC Support")]
    public class BuddyFoxPlugin : IDataPlugin, IWPFSettingsV2
    {
        public BuddyFoxSettings Settings { get; private set; }
        public UdpHidBridge Bridge { get; private set; }

        public PluginManager PluginManager { get; set; }
        public string LeftMenuTitle => "BuddyFox UFC";
        public ImageSource PictureIcon => this.ToIcon(Properties.Resources.WarthogIcon);

        public void Init(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("BuddyFox plugin starting");
            Settings = this.ReadCommonSettings("GeneralSettings", () => new BuddyFoxSettings());

            Bridge = new UdpHidBridge();
            Bridge.Start(Settings);

            this.AttachDelegate("WarningLightOn", () => Bridge.WarningLightOn);
            this.AttachDelegate("DeviceConnected", () => Bridge.IsDeviceConnected);
            this.AttachDelegate("UDPListenerRunning", () => Bridge.IsRunning);
        }

        public void DataUpdate(PluginManager pluginManager, ref GameData data) { }

        public void End(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("BuddyFox plugin stopping");
            Bridge?.Stop();
            this.SaveCommonSettings("GeneralSettings", Settings);
        }

        public System.Windows.Controls.Control GetWPFSettingsControl(PluginManager pluginManager)
        {
            return new SettingsControl(this);
        }

        public void RestartBridge()
        {
            Bridge?.Stop();
            Bridge = new UdpHidBridge();
            Bridge.Start(Settings);
        }
    }
}
