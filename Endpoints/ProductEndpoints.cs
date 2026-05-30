using System.ComponentModel.DataAnnotations;
using RestApi.Models;
using RestApi.Services;

namespace RestApi.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", async (IProductService service, CancellationToken ct) =>
            Results.Ok(await service.GetAllAsync(ct)))
            .WithName("GetProducts")
            .WithSummary("List all products")
            .Produces<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", async (int id, IProductService service, CancellationToken ct) =>
        {
            var product = await service.GetByIdAsync(id, ct);
            return product is null ? NotFound(id) : Results.Ok(product);
        })
            .WithName("GetProductById")
            .WithSummary("Get a single product by id")
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", async (ProductRequest request, IProductService service, CancellationToken ct) =>
        {
            if (!TryValidate(request, out var errors))
                return ValidationProblem(errors);

            var created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/products/{created.Id}", created);
        })
            .WithName("CreateProduct")
            .WithSummary("Create a new product")
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:int}", async (int id, ProductRequest request, IProductService service, CancellationToken ct) =>
        {
            if (!TryValidate(request, out var errors))
                return ValidationProblem(errors);

            var updated = await service.UpdateAsync(id, request, ct);
            return updated is null ? NotFound(id) : Results.Ok(updated);
        })
            .WithName("UpdateProduct")
            .WithSummary("Update an existing product")
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapDelete("/{id:int}", async (int id, IProductService service, CancellationToken ct) =>
        {
            var deleted = await service.DeleteAsync(id, ct);
            return deleted ? Results.NoContent() : NotFound(id);
        })
            .WithName("DeleteProduct")
            .WithSummary("Delete a product")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static IResult NotFound(int id) =>
        Results.NotFound(new { error = new { code = "not_found", message = $"Product {id} was not found." } });

    private static bool TryValidate(ProductRequest request, out Dictionary<string, string[]> errors)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var ok = Validator.TryValidateObject(request, context, results, validateAllProperties: true);

        errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty).Select(m => (Member: m, r.ErrorMessage)))
            .GroupBy(x => x.Member, x => x.ErrorMessage ?? "Invalid value.")
            .ToDictionary(g => g.Key, g => g.ToArray());

        return ok;
    }

    private static IResult ValidationProblem(Dictionary<string, string[]> errors) =>
        Results.ValidationProblem(errors);
}
