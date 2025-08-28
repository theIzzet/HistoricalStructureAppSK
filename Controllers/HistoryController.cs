using HistoricalStructureApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace HistoricalStructureApp.Controllers
{
    public class HistoryController : Controller
    {
        private readonly SKService _skService;
        private HistoricalStructureAnalysis _currentAnalysis;

        public HistoryController(SKService skService)
        {
            _skService = skService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Analyze(string structureName)
        {
            if (string.IsNullOrWhiteSpace(structureName))
                return View("Index");

            var result = await _skService.AnalyzeHistoricalStructureAsync(structureName);
            _currentAnalysis = result;
            return View("StructureAnalysis", result);
        }

        [HttpPost]
        public async Task<IActionResult> AskQuestion(string question)
        {
            if (_currentAnalysis == null)
                return RedirectToAction("Index");

            var answer = await _skService.AnswerStructureQuestionAsync(question, _currentAnalysis);
            ViewBag.Question = question;
            ViewBag.Answer = answer;
            return View("StructureAnalysis", _currentAnalysis);
        }
    }
}