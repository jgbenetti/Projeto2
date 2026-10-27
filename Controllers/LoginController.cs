using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Projeto2.Data;
using BC = BCrypt.Net.BCrypt;
using Microsoft.AspNetCore.Identity.Data;
using System.IdentityModel.Tokens.Jwt;
using Projeto2.Models;
using Microsoft.AspNetCore.Authorization;

namespace Projeto2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginController : ControllerBase
    {
        private readonly AppDbContext _appDbContext;
        private readonly string _jwtSecret;

        public LoginController(AppDbContext appDbContext, IConfiguration config)
        {
            _appDbContext = appDbContext;
            _jwtSecret = config["JWT_SECRET"]
                ?? throw new InvalidOperationException("JWT_SECRET não configurado.");
        }


        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] Login usuario)
        {
        // 1. Find user in database
        var user = await _appDbContext.UserData.FirstOrDefaultAsync(u => u.Email == usuario.Email);
        if (user == null || !user.Ativo || !BC.Verify(usuario.Senha, user.SenhaHash))
            return Unauthorized(new { error = "Invalid credentials" });

        // 2. Build JWT
        var claims = new[] {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSecret));
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        // 3. Set HTTP-only cookie
        // Response.Cookies.Append("token", tokenString, new CookieOptions {
        //     HttpOnly = true,
        //     Secure = true,
        //     SameSite = SameSiteMode.None,
        //     Expires = DateTimeOffset.UtcNow.AddDays(7)
        // });

        // return Ok(new { success = true });

        return Ok(new { success = true, token = tokenString });

        }

        // [HttpGet("me")]
        // [Authorize]  // ✅ automatically reads and validates the JWT cookie
        // public async Task<IActionResult> Me()
        // {
        //     // Get user ID from the JWT token
        //     var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        //     var user = await _appDbContext.UserData.FindAsync(userId);
        //     if (user == null)
        //         return Unauthorized();

        //     return Ok(new {
        //         user.Id,
        //         user.Nome,
        //         user.Email
        //     });
        // }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _appDbContext.UserData.FindAsync(userId);
            if (user == null)
                return Unauthorized();

            return Ok(new { user.Id, user.Nome, user.Email });
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("token");
            return Ok(new { success = true });
        }

        [HttpGet("tokentest")]
        public IActionResult TokenTest()
        {
            var cookie = Request.Cookies["token"];
            if (cookie == null)
                return Ok(new { message = "No cookie received" });

            return Ok(new { message = "Cookie received!", token = cookie });
        }
        

    }
}
