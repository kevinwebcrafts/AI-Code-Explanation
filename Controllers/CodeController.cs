using Microsoft.AspNetCore.Mvc;
using AiExplanationApp.Models;
using AiExplanationApp.Services;

namespace AiExplanationApp.Controllers;

public class CodeController : Controller
{
    private readonly AiExplanationService _aiService;
    private readonly SqLiteService _dbService;

    public CodeController(AiExplanationService aiService, SqLiteService dbService)
    {
        _aiService = aiService;
        _dbService = dbService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // New class used for receiving JSON body from AJAX
    public class ExplainRequest
    {
        public string Language { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }

    // Now an API returning JSON for AJAX consumption
    [HttpPost]
    public async Task<IActionResult> ExplainCode([FromBody] ExplainRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Language) || string.IsNullOrWhiteSpace(request.Code))
        {
            return BadRequest(new { errorMessage = "Language and Code are required." });
        }

        try
        {
            var aiResponse = await _aiService.GetExplanationAsync(request.Language, request.Code);

            var explanation = new CodeExplanation
            {
                Language = request.Language,
                Code = request.Code,
                AiResponse = aiResponse
            };

            var id = await _dbService.SaveExplanationAsync(explanation);

            // Fetch the completed explanation right from the DB to return it
            var savedExplanation = await _dbService.GetExplanationByIdAsync(id);

            // Using Markdig on backend to convert AI Markdown to HTML directly for frontend insertion
            var htmlResponse = Markdig.Markdown.ToHtml(savedExplanation?.AiResponse ?? "");
            
            return Ok(new { html = htmlResponse, originalCode = request.Code, language = request.Language });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { errorMessage = "Error generating explanation: " + ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var explanation = await _dbService.GetExplanationByIdAsync(id);
        if (explanation == null)
        {
            return NotFound();
        }

        return View(explanation);
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        var history = await _dbService.GetHistoryAsync();
        return View(history);
    }
}
