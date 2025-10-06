using TokenergyEpmApi.Models.Dto.AsignarModulo;

namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para servicios de asignación de módulos HSM
    public interface IModuleAssignService
    {




        // 𒄬 Asigna un módulo según la solicitud y retorna el resultado de la asignación
        AssignModuleResult Assign(AssignModuleRequest req);
    }
}
