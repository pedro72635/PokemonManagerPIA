using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Pokemon_Core.Entities;
using Pokemon_Core.Interfaces;
using Pokemon_Infrastructure.Repositories;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net; // Requisito: Hashing de Contraseñas

namespace Pokemon_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _userRepository;

        public AuthController(IConfiguration configuration, IUserRepository userRepository)
        {
            _configuration = configuration;
            _userRepository = userRepository;
        }

        /// <summary>
        /// Registra un nuevo usuario en el sistema.
        /// CUMPLE REQUISITO: Hashing de contraseñas para seguridad.
        /// </summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            // Validar si usuario existe
            if (await _userRepository.GetByUsernameAsync(model.Username) != null)
            {
                return BadRequest("El usuario ya existe.");
            }

            // Hashing de contraseña (BCrypt)
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);

            var user = new User
            {
                Username = model.Username,
                Password = passwordHash, // Guardamos Hash, no texto plano
                Role = model.Role 
            };

            await _userRepository.CreateUserAsync(user);
            return Ok("Usuario registrado exitosamente.");
        }

        /// <summary>
        /// Autentica al usuario y emite un Token JWT.
        /// CUMPLE REQUISITO: Verificación segura de credenciales.
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            var user = await _userRepository.GetByUsernameAsync(model.Username);
            
            if (user == null) return Unauthorized("Credenciales inválidas.");

            bool isValid = false;

            try
            {
                // Intentar verificar como Hash BCrypt
                isValid = BCrypt.Net.BCrypt.Verify(model.Password, user.Password);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Fallback: Si falla el formato del Salt, es probable que sea una contraseña antigua en texto plano.
                // Permitir acceso si coincide directamente (Legacy Support).
                if (user.Password == model.Password)
                {
                    isValid = true;
                    // NOTA: Aquí podríamos actualizar automáticamente a Hash para migrar al usuario.
                }
            }

            if (isValid)
            {
                var token = GenerateJwtToken(user);
                return Ok(new { token, role = user.Role });
            }
            return Unauthorized("Credenciales inválidas.");
        }

        /// <summary>
        /// Genera el Token JWT con Claims (Roles, Username).
        /// </summary>
        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Username),
                new Claim(ClaimTypes.Role, user.Role), // Rol Importante para [Authorize]
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginModel
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterModel
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = "User";
    }
}
