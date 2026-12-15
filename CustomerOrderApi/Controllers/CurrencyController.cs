using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerOrderApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CurrencyController : ControllerBase
    {
        private readonly CurrencyService _currencyService;

        public CurrencyController(CurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        /// <summary>
        /// Получить список курсов валют относительно заданной валюты
        /// </summary>
        [HttpGet("{baseCurrency}")]
        public async Task<IActionResult> GetRates(string baseCurrency)
        {
            var rates = await _currencyService.GetRatesAsync(baseCurrency);
            return Ok(rates);
        }
    }
}
