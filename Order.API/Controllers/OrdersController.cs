using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Order.API.DTOs;
using Order.API.Models;
using Order.API.Services;

namespace Order.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly CatalogApiClient _catalogApiClient;

        public OrdersController(AppDbContext context, CatalogApiClient catalogApiClient)
        {
            _context = context;
            _catalogApiClient = catalogApiClient;
        }

        // GET: api/orders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrders()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .Select(o => MapToDto(o))
                .ToListAsync();

            return Ok(orders);
        }

        // GET: api/orders/5
        [HttpGet("{id}")]
        public async Task<ActionResult<OrderDto>> GetOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound($"Order with id {id} not found.");

            return Ok(MapToDto(order));
        }

        // POST: api/orders
        [HttpPost]
        public async Task<ActionResult<OrderDto>> CreateOrder(CreateOrderDto createDto)
        {
            if (createDto.Items == null || !createDto.Items.Any())
                return BadRequest("Order must contain at least one item.");

            var order = new Models.Order
            {
                CustomerName = createDto.CustomerName,
                CustomerEmail = createDto.CustomerEmail,
                ShippingAddress = createDto.ShippingAddress,
                Status = OrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            decimal totalAmount = 0;

            // نلف على كل Item ونتأكد من المنتج عبر Catalog.API
            foreach (var item in createDto.Items)
            {
                var product = await _catalogApiClient.GetProductByIdAsync(item.ProductId);

                if (product == null)
                    return BadRequest($"Product with id {item.ProductId} not found in Catalog.");

                if (!product.IsActive)
                    return BadRequest($"Product '{product.Name}' is not active.");

                if (product.Stock < item.Quantity)
                    return BadRequest($"Not enough stock for product '{product.Name}'. Available: {product.Stock}");

                var orderItem = new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = item.Quantity
                };

                order.OrderItems.Add(orderItem);
                totalAmount += product.Price * item.Quantity;

                // نقلل الـ Stock في Catalog.API
                await _catalogApiClient.ReduceStockAsync(product.Id, item.Quantity);
            }

            order.TotalAmount = totalAmount;
            order.Status = OrderStatus.Confirmed;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, MapToDto(order));
        }

        // PATCH: api/orders/5/status
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromQuery] OrderStatus status)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound($"Order with id {id} not found.");

            order.Status = status;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/orders/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound($"Order with id {id} not found.");

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Helper method لتحويل Order لـ OrderDto
        private static OrderDto MapToDto(Models.Order order)
        {
            return new OrderDto
            {
                Id = order.Id,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                ShippingAddress = order.ShippingAddress,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                CreatedAt = order.CreatedAt,
                Items = order.OrderItems.Select(oi => new OrderItemDto
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.ProductName,
                    UnitPrice = oi.UnitPrice,
                    Quantity = oi.Quantity
                }).ToList()
            };
        }
    }
}