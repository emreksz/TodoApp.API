
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TodoApp.API.Data;
using TodoApp.API.DTOs;
using TodoApp.API.Helper;


namespace TodoApp.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly TodoAppDbContext _context;
    private readonly IConfiguration _config;

    public AuthController(TodoAppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var masterKey = _config["Security:EncryptionKey"];

        var encryptedInputPassword = EncryptionHelper.Encrypt(request.Password, masterKey);

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { message = "Username and password are required" });
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == request.Username && u.Password == encryptedInputPassword);

        if (user == null)
        {
            return Unauthorized(new { message = "Invalid username or password" });
        }


        var token = GenerateJwtToken(user);

        return Ok(new
        {
            token = token,
            username = user.Username,
            userId = user.UserId,
            message = "Login successful"
        });
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var masterKey = _config["Security:EncryptionKey"];

        if (await _context.Users.AnyAsync(u => u.Username == request.Username))
        {
            return BadRequest(new { message = "Bu kullanıcı adı zaten alınmış." });
        }

        var user = new TodoApp.API.Models.User
        {
            Username = request.Username,
            Password = EncryptionHelper.Encrypt(request.Password, masterKey),
            CreatedDate = DateTime.Now
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Kullanıcı başarıyla oluşturuldu." });
    }

    private string GenerateJwtToken(Models.User user)
    {

        var jwtKey = _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is missing in appsettings.json");
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);


        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim("CustomUserDetail", "SomeValue")
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddMinutes(60),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
