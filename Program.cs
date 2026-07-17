using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();


var Users = new Dictionary<int, User>
{
    {1, new User {id = 1, Name = "MUHID", Age = 20}},
    {2, new User {id = 2, Name = "AHSAN", Age = 22}}
};




// 1 Error Handling Middleware
app.Use(async (context, next) =>
{
    try
    {
        await next.Invoke();
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        var errorResponse = System.Text.Json.JsonSerializer.Serialize(
            new { error = "An unexpected error occurred", details = ex.Message }
        );
        await context.Response.WriteAsync(errorResponse);
    }
});

// 2 Token Authentication Middleware
app.Use(async (context, next) =>
{
    // Skip authentication for root endpoint
    if (context.Request.Path == "/")
    {
        await next.Invoke();
        return;
    }

    if (!context.Request.Headers.ContainsKey("Authorization"))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Unauthorized: Missing token");
        return;
    }

    var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    if (token != "my-secret-token") 
    {
        context.Response.StatusCode = 403;
        await context.Response.WriteAsync("Forbidden: Invalid token");
        return;
    }

    await next.Invoke();
});

// 3 Logging Middleware
app.Use(async (context, next) =>
{
    Console.WriteLine($"Incoming Request: {context.Request.Method} {context.Request.Path}");
    await next.Invoke();
    Console.WriteLine($"Outgoing Response: {context.Response.StatusCode}");
});

// Root endpoint
app.MapGet("/", () => "this is root");


app.MapGet("/all-Users", () =>
{
    return Results.Ok(Users.Values); // return dictionary values (list of users)
});


app.MapGet("/User/{id}", (int id) =>
{
    return Users.TryGetValue(id, out var user)
        ? Results.Ok(user)
        : Results.NotFound("user not found!");
});



app.MapPost("/post", (User user) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(user.Name))
            return Results.BadRequest("Name is required");

        if (user.Age <= 0 || user.Age > 120)
            return Results.BadRequest("Age must be between 1 and 120");

        // Auto-generate new id based on max existing key
        int newId = Users.Keys.Any() ? Users.Keys.Max() + 1 : 1;
        user.id = newId;

        if (Users.ContainsKey(user.id))
            return Results.BadRequest("User with this id already exists");

        Users.Add(user.id, user);
        return Results.Ok($"User {user.Name} added successfully");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Unexpected error: {ex.Message}");
    }
});



app.MapPut("/update/age", (int id, int age) =>
{
    if (Users.TryGetValue(id, out var user))
    {
        if (age <= 0 || age > 120)
            return Results.BadRequest("Age must be between 1 and 120");

        user.Age = age;
        return Results.Ok("Age updated successfully");
    }
    else
    {
        return Results.NotFound("User not found");
    }
});


app.MapDelete("/delete", (int id) =>
{
    if (Users.Remove(id))
        return Results.Ok("User deleted successfully");
    else
        return Results.NotFound("User not found");
});


app.Run();


// Class definition remains unchanged
public class User
{
    public int id { get; set; }
    public string Name { get; set; }
    public int Age { get; set; }
}
