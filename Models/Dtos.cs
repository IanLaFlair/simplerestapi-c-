using System.ComponentModel.DataAnnotations;

namespace RestApi.Models;

/// <summary>
/// Incoming payload for creating/updating a product.
/// Kept separate from the entity to decouple the API contract from the DB model.
/// </summary>
public record ProductRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(200, ErrorMessage = "Name must be at most 200 characters.")]
    public string Name { get; init; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Price must be >= 0.")]
    public decimal Price { get; init; }

    [Range(0, int.MaxValue, ErrorMessage = "Stock must be >= 0.")]
    public int Stock { get; init; }
}

/// <summary>
/// Outgoing representation of a product returned by the API.
/// </summary>
public record ProductResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public DateTime CreatedAt { get; init; }

    public static ProductResponse FromEntity(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Price = p.Price,
        Stock = p.Stock,
        CreatedAt = p.CreatedAt
    };
}
