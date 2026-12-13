using Fusion.Photon.Realtime;

namespace BattleHour
{
    public static class RegionalSettings
    {
        public static FusionAppSettings ForInvite(string region)
        {
            FusionAppSettings settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            settings.FixedRegion = region;
            return settings;
        }
    }
}
