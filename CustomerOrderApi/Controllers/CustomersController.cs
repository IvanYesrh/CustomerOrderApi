using CustomerOrderApi.Data;
using CustomerOrderApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _context;

    public CustomersController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получить список всех клиентов
    /// </summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_context.Customers.ToList());

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var customer = _context.Customers.Find(id);
        return customer == null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public IActionResult Create(Customer customer)
    {
        if (customer.Name.Contains("'") || customer.Name.Contains("--"))
        {
            Console.WriteLine("Подозрительный ввод: {Email}", customer.Name);
        }
        _context.Customers.Add(customer);
        _context.SaveChanges();
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }


    [HttpPut("{id}")]
    public IActionResult Update(int id, Customer updated)
    {
        var customer = _context.Customers.Find(id);
        if (customer == null) return NotFound();

        customer.Name = updated.Name;
        customer.Email = updated.Email;
        _context.SaveChanges();
        return Ok(customer);
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        var customer = _context.Customers.Find(id);
        if (customer == null) return NotFound();

        _context.Customers.Remove(customer);
        _context.SaveChanges();
        return NoContent();
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(string name)
    {
        var customers = await _context.Customers
            .Where(c => c.Name == name) // параметризация LINQ
            .ToListAsync();

        return Ok(customers);
    }

}
