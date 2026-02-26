
using EmbgValidatorVectorization.Models;
using EmbgValidatorVectorization.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmbgValidatorGemini.Controllers
{
    public class EmbgController : Controller
    {
        private readonly EmbgValidatorService _validatorService;

        public EmbgController(EmbgValidatorService validatorService)
        {
            _validatorService = validatorService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost("validate")]
        public IActionResult ValidateEmbg([FromBody] EmbgRequest request)
        {
            bool isValid = _validatorService.ValidateEmbg(request.Embg);
            return Ok(new { isValid = isValid });
        }
    }

  
}
