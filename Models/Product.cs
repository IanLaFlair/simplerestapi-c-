using System.ComponentModel.DataAnnotations;

namespace RestApi.Models;

/// <summary>
/// Product entity — maps to the "products" table in PostgreSQL.
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Price in the catalog currency. Must be &gt;= 0.</summary>
    public decimal Price { get; set; }

    /// <summary>Units in stock. Must be &gt;= 0.</summary>
    public int Stock { get; set; }

    /// <summary>Set automatically at creation time (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
