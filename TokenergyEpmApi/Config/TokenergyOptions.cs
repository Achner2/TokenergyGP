using TokenergyEpmApi.Models.Entities;

namespace TokenergyEpmApi.Config
{
    public class TokenergyOptions
    {
        public bool LegacyMode { get; set; } = true;
        public DefaultsOptions Defaults { get; set; } = new();

    }
}
