using DiabloClone.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DiabloClone.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DiabController : Controller
    {
        private readonly IDiabService _service;
        public DiabController(IDiabService service)
        {
                _service = service;
        }


    }
}
