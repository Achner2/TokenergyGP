using Microsoft.Extensions.Options;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Services.Abstractions;

namespace TokenergyEpmApi.Utils
{
    // 𒄬 Proveedor de valores por defecto para la aplicación
    public sealed class DefaultsProvider : IDefaultsProvider
    {
        private readonly DefaultsOptions _d;





        // 𒄬 Constructor que recibe configuración de TokenergyOptions
        public DefaultsProvider(IOptions<TokenergyOptions> opt)
            => _d = opt.Value.Defaults;





        // 𒄬 Retorna los valores por defecto configurados
        public (string, string, string, string, int, int, int) GetDefaults()
            => (_d.Estandar, _d.Sgc, _d.AnoBase, _d.Ti, _d.Ktc, _d.Krn, _d.Ken);





        // 𒄬 Construye el PAN del medidor (valor fijo por ahora)
        public string BuildMeterPan(string medidor)
        {
            return "600727144390440340";
        }
    }
}
