using TokenergyEpmApi.Models.Dto;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para acceder a parámetros de medidores
    public interface IMeterParamRepository
    {




        // 𒄬 Obtiene los parámetros de un medidor por su número de serie, NIT y proyecto
        Task<MeterParamsDto?> GetBySerialAsync(string serial, string nit, string proyecto);
    }
}
