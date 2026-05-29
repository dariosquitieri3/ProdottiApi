using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

[ApiController]
[Route("api/[controller]")]

public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;
    public AuthController(IConfiguration config)
        => _config = config;
    // In AuthController: lista in-memory dei refresh 

    private static readonly Dictionary<string,

        (string User, DateTime Expires)>

        _refreshTokens = new();

    // Utenti di esempio (in produzione: DB!)
    private static readonly List<(string User,
        string Pass, string Role, string Dept)>
        _users = new()
    {
        ("admin", "admin123", "Admin", "IT"),
        ("mario", "mario123", "User", "Sales"),
        ("lucia", "lucia123", "Manager", "IT"),
    };

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login(
        LoginRequest req)
    {
        var user = _users.FirstOrDefault(
            u => u.User == req.Username
            && u.Pass == req.Password);
        if (user == default)
            return Unauthorized(
                "Credenziali non valide");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier,
                user.User),
            new(ClaimTypes.Name, user.User),
            new(ClaimTypes.Role, user.Role),
            new("department", user.Dept)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _config["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow
                .AddMinutes(15),
            signingCredentials: new(
                key,
                SecurityAlgorithms.HmacSha256));
        // Nel metodo Login, dopo la generazione JWT, 

        // aggiungere: 

        var refreshToken = Guid.NewGuid().ToString();

        _refreshTokens[refreshToken] = (

            user.User,

            DateTime.UtcNow.AddDays(7));



        return Ok(new
        {

            AccessToken = new JwtSecurityTokenHandler()

                .WriteToken(token),

            ExpiresAt = token.ValidTo,

            RefreshToken = refreshToken

        });

        //return Ok(new LoginResponse(
        //    new JwtSecurityTokenHandler()
        //        .WriteToken(token),
        //    token.ValidTo));
    }
    // Endpoint di refresh 

    // Solo IT department può accedere 

    [Authorize(Policy = "ITDepartment")]

    [HttpGet("internal/report")]

    public ActionResult ITReport()

    => Ok("Report riservato IT");



    // Admin AND IT 

    [Authorize(Policy = "ITAdmin")]

    [HttpPost("admin/config")]

    public ActionResult UpdateConfig()

        => Ok("Configurazione aggiornata");

    [HttpPost("refresh")]
   

    public ActionResult Refresh(RefreshRequest req)

    {

        if (req == null || string.IsNullOrWhiteSpace(req.RefreshToken))

            return BadRequest();



        if (!_refreshTokens.TryGetValue(req.RefreshToken, out var info))

            return Unauthorized();



        if (info.Expires < DateTime.UtcNow)

        {

            _refreshTokens.Remove(req.RefreshToken);

            return Unauthorized();

        }



        // ruota il refresh token 

        var newRefresh = Guid.NewGuid().ToString("N");

        _refreshTokens.Remove(req.RefreshToken);

        _refreshTokens[newRefresh] = (info.User, DateTime.UtcNow.AddDays(7));



        // ritorna un payload minimo; sostituire con la generazione del JWT se necessario

        return Ok(new

        {

            user = info.User,

            refreshToken = newRefresh,

            expires = _refreshTokens[newRefresh].Expires

        });

    }
}
