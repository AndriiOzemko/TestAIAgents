using AI_AgentsTest.Web.Models;
using System.Net.Http.Json;

namespace AI_AgentsTest.Web.Services;

public class FinanceApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FinanceApiService> _logger;

    public FinanceApiService(HttpClient httpClient, ILogger<FinanceApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<QueryResponse?> QuerySingleAgentAsync(string query, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new QueryRequest { Query = query };
            var response = await _httpClient.PostAsJsonAsync("/api/finance/query-single", request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<QueryResponse>(cancellationToken);
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Single agent query failed: {Error}", error);
                return new QueryResponse 
                { 
                    Answer = $"Error: {response.StatusCode}",
                    Trace = new TraceInfo()
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception calling single agent API");
            return new QueryResponse 
            { 
                Answer = $"Exception: {ex.Message}",
                Trace = new TraceInfo()
            };
        }
    }

    public async Task<QueryResponse?> QueryMultiAgentAsync(string query, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new QueryRequest { Query = query };
            var response = await _httpClient.PostAsJsonAsync("/api/finance/query-multi", request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<QueryResponse>(cancellationToken);
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Multi agent query failed: {Error}", error);
                return new QueryResponse 
                { 
                    Answer = $"Error: {response.StatusCode}",
                    Trace = new TraceInfo()
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception calling multi agent API");
            return new QueryResponse 
            { 
                Answer = $"Exception: {ex.Message}",
                Trace = new TraceInfo()
            };
        }
    }
}
