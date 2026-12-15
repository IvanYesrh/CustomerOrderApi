using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace CustomerOrderApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CachedCurrencyController : ControllerBase
    {
        private readonly IMemoryCache _cache;

        public CachedCurrencyController(IMemoryCache cache)
        {
            _cache = cache;
        }

        [HttpGet]
        public IActionResult GetLatestRates()
        {
            if (_cache.TryGetValue("LatestRates", out Dictionary<string, decimal> rates))
            {
                return Ok(rates);
            }

            return NotFound("Данные о курсах валют ещё не загружены");
        }
    }
}
