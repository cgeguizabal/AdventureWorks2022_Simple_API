using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/api/products/top/{number:int}", async (int number) =>
{
    if (number <= 0)
    {
        return Results.BadRequest(new
        {
            statusCode = StatusCodes.Status400BadRequest,
            message = "number must be greater than 0"
        });
    }

    var connStr = app.Configuration.GetConnectionString("AdventureWorks2022");

    if (string.IsNullOrWhiteSpace(connStr))
    {
        return Results.Problem(
            title: "Missing connection string",
            detail: "ConnectionStrings:AdventureWorks2022 was not found.",
            statusCode: StatusCodes.Status500InternalServerError);
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT TOP (@TopNumber) ProductID, Name, ProductNumber, ListPrice FROM Production.Product WHERE ListPrice > 0 ORDER BY ListPrice DESC";
        cmd.Parameters.Add("@TopNumber", System.Data.SqlDbType.Int).Value = number;

        await using var reader = await cmd.ExecuteReaderAsync();
        var items = new List<object>();

        while (await reader.ReadAsync())
        {
            items.Add(new
            {
                ProductID = reader.GetInt32(0),
                Name = reader.GetString(1),
                ProductNumber = reader.GetString(2),
                ListPrice = reader.GetDecimal(3)
            });
        }

        return Results.Ok(new
        {
            statusCode = StatusCodes.Status200OK,
            message = "Products retrieved successfully",
            data = items
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            title: "Database error",
            detail: ex.Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }
});


app.MapPost("/api/categories", async (CreateCategoryRequest category) => {

    if (string.IsNullOrWhiteSpace(category.Name))
    {
        return Results.Json(new
        {
            statusCode = 400,
            message = "Name is required"
        }, statusCode: 400);
    }

    var connStr = app.Configuration.GetConnectionString("AdventureWorks2022");

    if (string.IsNullOrWhiteSpace(connStr))
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = "ConnectionStrings:AdventureWorks2022 was not found."
        }, statusCode: 500);
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Production.ProductCategory (Name, rowguid, ModifiedDate)
                             OUTPUT INSERTED.ProductCategoryID
                             VALUES (@Name, NEWID(), GETDATE())";
        cmd.Parameters.Add("@Name", System.Data.SqlDbType.NVarChar, 50).Value = category.Name;

        var newId = (int)await cmd.ExecuteScalarAsync(); // Get the newly inserted ProductCategoryID as INT

        return Results.Json(new
        {
            statusCode = 518,
            message = "Category created successfully",
            data = new
            {
                ProductCategoryID = newId,
                Name = category.Name
            }
        }, statusCode: 518);
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = ex.Message
        }, statusCode: 500);
    }


});

app.MapPut("/api/categories/{id:int}" , async(int id, UpdateCategoryRequest category) =>
{
    if (string.IsNullOrWhiteSpace(category.Name))
    {
        return Results.Json(new
        {
            statusCode = 400,
            message = "Name is required"
        }, statusCode: 400);
    }

    var connStr = app.Configuration.GetConnectionString("AdventureWorks2022");

    if (string.IsNullOrWhiteSpace(connStr))
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = "ConnectionStrings:AdventureWorks2022 was not found."
        }, statusCode: 500);
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        // cmd.CommandText = @"SELECT COUNT(1) FROM Production.ProductCategory WHERE ProductCategoryID = @Id";
        cmd.CommandText = @"UPDATE Production.ProductCategory SET Name = @Name, ModifiedDate = GETDATE() WHERE ProductCategoryID = @Id";
        cmd.Parameters.Add("@Name", System.Data.SqlDbType.NVarChar, 50).Value = category.Name;
        cmd.Parameters.Add("@Id", System.Data.SqlDbType.Int).Value = id;

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            return Results.Json(new
            {
                statusCode = 404,
                message = "Category not found"
            }, statusCode: 404);
        }

        return Results.Json(new
        {
            statusCode = 519,
            message = "Category updated successfully",
            data = new
            {
                ProductCategoryID = id,
                Name = category.Name
            }
        }, statusCode: 519);
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = ex.Message
        }, statusCode: 500);
    }
}); 

app.MapDelete("/api/categories/{id:int}", async (int id) =>
{
    var connStr = app.Configuration.GetConnectionString("AdventureWorks2022");

    if (string.IsNullOrWhiteSpace(connStr))
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = "ConnectionStrings:AdventureWorks2022 was not found."
        }, statusCode: 500);
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"DELETE FROM Production.ProductCategory WHERE ProductCategoryID = @Id";
        cmd.Parameters.Add("@Id", System.Data.SqlDbType.Int).Value = id;

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            return Results.Json(new
            {
                statusCode = 404,
                message = "Category not found"
            }, statusCode: 404);
        }

        return Results.Json(new
        {
            statusCode = 200,
            message = "Category deleted successfully",
            data = new
            {
                ProductCategoryID = id
            }
        }, statusCode: 200);
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            statusCode = 500,
            message = ex.Message
        }, statusCode: 500);
    }
});

app.Run();

public record CreateCategoryRequest(string Name);
public record UpdateCategoryRequest(string Name);