using Microsoft.AspNetCore.Mvc;
using TokenergyEpmApi.Models.Dto.AsignarModulo;
using TokenergyEpmApi.Models.Repository;

namespace TokenergyEpmApi.Controllers
{
    [ApiController]
    [Route("api/boxes")]
    public class BoxStatusController : ControllerBase
    {



        // 𒄬 Repositorio de asignación de HSM
        private readonly SqlHsmAssignmentRepository _repo;






        // 𒄬 Constructor: inyecta el repositorio
        public BoxStatusController(SqlHsmAssignmentRepository repo) => _repo = repo;






        // 𒄬 Obtiene la lista de estados de los HSM (GET api/boxes)
        [HttpGet]
        public ActionResult<List<BoxStatusDto>> Get()
        {
            var result = _repo.GetStatuses().ToList();
            return Ok(result);
        }





        // 𒄬 Cambia el estado de un HSM por Id (POST api/boxes/{idHsm}/estado/{estado})
        [HttpPost("{idHsm:int}/estado/{estado}")]
        public IActionResult SetEstado(int idHsm, string estado)
        {
            if (estado != "0" && estado != "1")
                return BadRequest("El estado debe ser '0' o '1'.");

            return _repo.SetEstado(idHsm, estado[0]) ? Ok() : NotFound();
        }
    }
}
