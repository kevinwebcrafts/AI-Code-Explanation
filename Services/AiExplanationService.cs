using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiExplanationApp.Services;

public class AiExplanationService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public AiExplanationService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"] ?? throw new InvalidOperationException("Gemini API key is missing");
    }

    public async Task<string> GetExplanationAsync(string language, string code)
    {
        var prompt = $@"Explain the following programming code in simple terms.

Provide:
- Line-by-line explanation
- A summary of what the code does
- Estimated time complexity if applicable
- Suggestions for improving the code

Language: {language}

Code:
{code}

Return the response clearly formatted with sections exactly named (using Markdown headers):
## Explanation
## Summary
## Time Complexity
## Suggestions";

        var requestBody = new
        {
            contents = new[]
            {
                new {
                    parts = new[] {
                        new { text = prompt }
                    }
                }
            }
        };

        var jsonStr = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonStr, Encoding.UTF8, "application/json");

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";
        var response = await _httpClient.PostAsync(url, content);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new Exception($"Gemini API Error [{response.StatusCode}]: {errorBody}");
        }

        var responseString = await response.Content.ReadAsStringAsync();
        var jsonResponse = JsonNode.Parse(responseString);

        if (jsonResponse != null && jsonResponse["candidates"]?[0]?["content"]?["parts"]?[0]?["text"] != null)
        {
            return jsonResponse["candidates"][0]["content"]["parts"][0]["text"]!.ToString();
        }

        throw new Exception("Failed to get a valid response from the AI API. Raw response: " + responseString);
    }
}
