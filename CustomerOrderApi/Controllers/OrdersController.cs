using CustomerOrderApi.Data;
using CustomerOrderApi.Models;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;

    public OrdersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult GetAll() => Ok(_context.Orders.ToList());

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var order = _context.Orders.Find(id);
        return order == null ? NotFound() : Ok(order);
    }

    [HttpGet("customer/{customerId}")]
    public IActionResult GetByCustomer(int customerId)
    {
        var customerOrders = _context.Orders
            .Where(o => o.CustomerId == customerId)
            .ToList();
        return Ok(customerOrders);
    }

    [HttpPost]
    public IActionResult Create(Order order)
    {
        order.CreatedAt = DateTime.UtcNow;
        _context.Orders.Add(order);
        _context.SaveChanges();
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        var order = _context.Orders.Find(id);
        if (order == null) return NotFound();

        _context.Orders.Remove(order);
        _context.SaveChanges();
        return NoContent();
    }
}
