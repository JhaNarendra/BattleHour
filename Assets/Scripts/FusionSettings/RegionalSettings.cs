using Fusion.Photon.Realtime;

namespace BattleHour
{
    public static class RegionalSettings
    {
        public static FusionAppSettings ForMatch(string region)
        {
            FusionAppSettings settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            settings.AppVersion = "0.3-loadouts";
            if (!string.IsNullOrEmpty(region))
            {
                settings.FixedRegion = region;
            }
            return settings;
        }
    }
}
