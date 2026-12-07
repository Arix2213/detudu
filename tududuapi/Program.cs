using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using MySql.Data.MySqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication("Cookies").AddCookie();
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

string connStr = "Server=localhost;Port=3306;Database=lpdk;Uid=root;Pwd=root;CharSet=utf8mb4;";
string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLower();

// 1. Авторизация
app.MapPost("/api/login", async (HttpContext ctx, LoginDto dto) => {
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand("SELECT idusers, role FROM users WHERE name=@n AND password=@p LIMIT 1", conn);
    cmd.Parameters.AddWithValue("@n", dto.name);
    cmd.Parameters.AddWithValue("@p", Hash(dto.Password));
    using var r = await cmd.ExecuteReaderAsync();
    if (!await r.ReadAsync()) return Results.Unauthorized();

    var claims = new[] {
        new Claim(ClaimTypes.NameIdentifier, r["idusers"].ToString()!),
        new Claim(ClaimTypes.Role, r["role"].ToString()!)
    };
    await ctx.SignInAsync("Cookies", new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies")));
    return Results.Ok(new { id = r["idusers"], role = r["role"] });
});

app.MapPost("/api/logout", async (HttpContext ctx) => { await ctx.SignOutAsync("Cookies"); return Results.Ok(); });

// 2. Задачи
app.MapGet("/api/tasks", async (ClaimsPrincipal user) => {
    var uid = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var role = int.Parse(user.FindFirstValue(ClaimTypes.Role)!);
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    var sql = role == 1
        ? "SELECT idnotes AS id, title, content, created_at, status FROM notes"
        : "SELECT idnotes AS id, title, content, created_at, status FROM notes WHERE users_idusers=@uid";
    using var cmd = new MySqlCommand(sql, conn);
    if (role != 1) cmd.Parameters.AddWithValue("@uid", uid);

    var list = new List<object>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
        list.Add(new { id = r["id"], title = r["title"], content = r["content"], created = r["created_at"], status = r["status"] });
    return Results.Ok(list);
}).RequireAuthorization();

app.MapPost("/api/tasks", async (ClaimsPrincipal user) => {
    var uid = user.FindFirstValue(ClaimTypes.NameIdentifier);
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var idCmd = new MySqlCommand("SELECT IFNULL(MAX(idnotes),0)+1 FROM notes", conn);
    int nextId = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
    using var cmd = new MySqlCommand("INSERT INTO notes (idnotes, title, content, created_at, status, users_idusers) VALUES (@id, 'Новая задача', '', NOW(), 0, @uid)", conn);
    cmd.Parameters.AddWithValue("@id", nextId);
    cmd.Parameters.AddWithValue("@uid", uid);
    await cmd.ExecuteNonQueryAsync();
    return Results.Ok(new { id = nextId });
}).RequireAuthorization();

app.MapPut("/api/tasks/{id}", async (int id, UpdateDto dto) => {
    string[] allowed = ["title", "content", "status"];
    if (!allowed.Contains(dto.Field)) return Results.BadRequest();
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand($"UPDATE notes SET {dto.Field}=@val WHERE idnotes=@id", conn);
    cmd.Parameters.AddWithValue("@val", dto.Value);
    cmd.Parameters.AddWithValue("@id", id);
    return await cmd.ExecuteNonQueryAsync() > 0 ? Results.Ok() : Results.NotFound();
}).RequireAuthorization();

app.MapDelete("/api/tasks/{id}", async (int id, ClaimsPrincipal user) => {
    var uid = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var role = int.Parse(user.FindFirstValue(ClaimTypes.Role)!);
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    var sql = role == 1 ? "DELETE FROM notes WHERE idnotes=@id" : "DELETE FROM notes WHERE idnotes=@id AND users_idusers=@uid";
    using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@id", id);
    if (role != 1) cmd.Parameters.AddWithValue("@uid", uid);
    return await cmd.ExecuteNonQueryAsync() > 0 ? Results.Ok() : Results.NotFound();
}).RequireAuthorization();

// 3. Админка (пользователи)
app.MapGet("/api/users", async (ClaimsPrincipal user) => {
    var role = int.Parse(user.FindFirstValue(ClaimTypes.Role)!);
    if (role > 1) return Results.Forbid();
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand($"SELECT idusers AS id, name, role, password FROM users WHERE role={(role == 0 ? 1 : 2)}", conn);
    var list = new List<object>();
    using var r = await cmd.ExecuteReaderAsync();
    while (await r.ReadAsync())
        list.Add(new { id = r["id"], name = r["name"], role = r["role"], password = r["password"] });
    return Results.Ok(list);
}).RequireAuthorization();

app.MapPost("/api/users", async (ClaimsPrincipal user) => {
    var role = int.Parse(user.FindFirstValue(ClaimTypes.Role)!);
    if (role > 1) return Results.Forbid();
    int targetRole = role == 0 ? 1 : 2;
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var idCmd = new MySqlCommand("SELECT IFNULL(MAX(idusers),0)+1 FROM users", conn);
    int nextId = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
    using var cmd = new MySqlCommand("INSERT INTO users (idusers, name, role, password) VALUES (@id, @name, @role, '')", conn);
    cmd.Parameters.AddWithValue("@id", nextId);
    cmd.Parameters.AddWithValue("@name", targetRole == 1 ? "Новый админ" : "Новый пользователь");
    cmd.Parameters.AddWithValue("@role", targetRole);
    await cmd.ExecuteNonQueryAsync();
    return Results.Ok(new { id = nextId });
}).RequireAuthorization();

app.MapPut("/api/users/{id}", async (int id, UpdateDto dto, ClaimsPrincipal user) => {
    if (int.Parse(user.FindFirstValue(ClaimTypes.Role)!) > 1) return Results.Forbid();
    string[] allowed = ["name", "role", "password"];
    if (!allowed.Contains(dto.Field)) return Results.BadRequest();
    var val = dto.Field == "password" && !string.IsNullOrEmpty(dto.Value) ? Hash(dto.Value) : dto.Value;
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand($"UPDATE users SET {dto.Field}=@val WHERE idusers=@id", conn);
    cmd.Parameters.AddWithValue("@val", val);
    cmd.Parameters.AddWithValue("@id", id);
    return await cmd.ExecuteNonQueryAsync() > 0 ? Results.Ok() : Results.NotFound();
}).RequireAuthorization();

app.MapDelete("/api/users/{id}", async (int id, ClaimsPrincipal user) => {
    var role = int.Parse(user.FindFirstValue(ClaimTypes.Role)!);
    if (role > 1) return Results.Forbid();
    using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand("DELETE FROM users WHERE idusers=@id AND role=@tr", conn);
    cmd.Parameters.AddWithValue("@id", id);
    cmd.Parameters.AddWithValue("@tr", role == 0 ? 1 : 2);
    return await cmd.ExecuteNonQueryAsync() > 0 ? Results.Ok() : Results.NotFound();
}).RequireAuthorization();

app.Run();

record LoginDto(string name, string Password);
record UpdateDto(string Field, string Value);
