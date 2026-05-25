using System;

namespace Misfit.BuddyFox
{
    public class BuddyFoxSettings
    {
        public string VendorIdHex { get; set; } = "0x10C4";
        public string ProductIdHex { get; set; } = "0x8BE0";
        public string UdpPort { get; set; } = "8124";
        public string GameLightOn { get; set; } = "404=1.0";
        public string GameLightOff { get; set; } = "404=0.0";

        public byte[] ParseLightOn() => ParseHexBytes(LightOnString);
        public byte[] ParseLightOff() => ParseHexBytes(LightOffString);

        private string LightOnString { get; set; } = "0x01,0x00,0x00,0x00,0x00";
        private string LightOffString { get; set; } = "0x00,0x00,0x00,0x00,0x00";
        
        private static byte[] ParseHexBytes(string s)
        {
            var parts = s.Split(',');
            var result = new byte[parts.Length];
            for (var i = 0; i < parts.Length; i++)
                result[i] = Convert.ToByte(parts[i].Trim(), 16);
            return result;
        }
    }
}
