using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pokemon_Infrastructure.Services;

namespace Pokemon_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly McpService _mcpService;

        public McpController(McpService mcpService)
        {
            _mcpService = mcpService;
        }

        [HttpPost("query")]
        public async Task<IActionResult> Query([FromBody] McpQueryRequest request)
        {
            // DEBUG LOGGING
            foreach (var claim in User.Claims)
            {
                Console.WriteLine($"Claim: {claim.Type} = {claim.Value}");
            }

            var role = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value 
                     ?? User.Claims.FirstOrDefault(c => c.Type == "role")?.Value // Fallback for simple "role"
                     ?? "user";
            
            Console.WriteLine($"Resolved Role: {role}");

            var result = await _mcpService.ProcessQueryAsync(request.Query, request.History, role);
            return Ok(result);
        }
    }

    public class McpQueryRequest
    {
        public string Query { get; set; } = string.Empty;
        public List<ChatMessageDto> History { get; set; } = new();
    }
}
