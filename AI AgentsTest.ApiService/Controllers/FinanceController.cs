using AI_AgentsTest.ApiService.Agents;
using AI_AgentsTest.ApiService.Models;
using Microsoft.AspNetCore.Mvc;

namespace AI_AgentsTest.ApiService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FinanceController : ControllerBase
{
    private readonly BaselineAgent _baselineAgent;
    private readonly MultiAgentCrew _multiAgentCrew;
    private readonly ILogger<FinanceController> _logger;

    public FinanceController(
        BaselineAgent baselineAgent,
        MultiAgentCrew multiAgentCrew,
        ILogger<FinanceController> logger)
    {
        _baselineAgent = baselineAgent;
        _multiAgentCrew = multiAgentCrew;
        _logger = logger;
    }

    /// <summary>
    /// Process query using single-agent baseline architecture
    /// </summary>
    [HttpPost("query-single")]
    public async Task<ActionResult<QueryResponse>> QuerySingleAgent(
        [FromBody] QueryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return BadRequest(new { error = "Query cannot be empty" });
            }

            _logger.LogInformation("Processing query with single-agent baseline: {Query}", request.Query);

            var response = await _baselineAgent.ProcessQueryAsync(request.Query, cancellationToken);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing single-agent query");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Process query using multi-agent crew architecture
    /// </summary>
    [HttpPost("query-multi")]
    public async Task<ActionResult<QueryResponse>> QueryMultiAgent(
        [FromBody] QueryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return BadRequest(new { error = "Query cannot be empty" });
            }

            _logger.LogInformation("Processing query with multi-agent crew: {Query}", request.Query);

            var response = await _multiAgentCrew.ProcessQueryAsync(request.Query, cancellationToken);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing multi-agent query");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
    }
}
