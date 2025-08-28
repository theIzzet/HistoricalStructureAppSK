using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HistoricalStructureApp.Services
{
    public class SKService
    {
        private readonly Kernel _kernel;
        private readonly ILogger<SKService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly IChatCompletionService _chatService;

        public SKService(IConfiguration config, ILogger<SKService> logger)
        {
            _logger = logger;
            var apiKey = config["OpenAI:ApiKey"];
            var model = config["OpenAI:Model"];
            var endpoint = config["OpenAI:Endpoint"];

            var builder = Kernel.CreateBuilder();
            builder.AddOpenAIChatCompletion(modelId: model, apiKey: apiKey, endpoint: new Uri(endpoint));
            _kernel = builder.Build();

            _chatService = _kernel.GetRequiredService<IChatCompletionService>();

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true
            };
        }

        public async Task<HistoricalStructureAnalysis> AnalyzeHistoricalStructureAsync(string structureName)
        {
            try
            {
                var chatHistory = new ChatHistory();
                chatHistory.AddSystemMessage("Sen bir tarihçi ve turist rehberisin. Sadece istenen JSON formatında cevap ver.");

                string prompt = @$"Aşağıda belirtilen tarihi yapıyı detaylıca analiz et ve ÇIKTIYI TAM OLARAK İSTENEN JSON FORMATINDA VER:

**Tarihi Yapı Adı:** {structureName}

ÇIKTI FORMATI:
{{
    ""name"": ""yapının tam adı"",
    ""description"": ""yapının detaylı tanımı ve özellikleri"",
    ""purpose"": ""yapılış amacı"",
    ""constructionDate"": ""yapım tarihi (tam bilinmiyorsa yaklaşık tarih)"",
    ""architect"": ""mimarı (biliniyorsa)"",
    ""commissionedBy"": ""yaptıran kişi/kurum (biliniyorsa)"",
    ""architecturalStyle"": ""mimari tarzı"",
    ""historicalSignificance"": ""tarihi önemi"",
    ""currentUse"": ""günümüzdeki kullanım amacı"",
    ""location"": ""bulunduğu yer"",
    ""interestingFacts"": [
        ""ilginç bilgi 1"",
        ""ilginç bilgi 2""
    ],
    ""visitorTips"": [
        ""ziyaretçi ipucu 1"",
        ""ziyaretçi ipucu 2""
    ]
}}

DİKKAT:
1. Tarih ve yer bilgisi yoksa 'bilinmiyor' olarak belirt
2. JSON formatı DIŞINA KESİNLİKLE ÇIKMA
3. Sadece geçerli bir JSON nesnesi döndür
4. Başka hiçbir açıklama, yorum veya ek metin ekleme";

                chatHistory.AddUserMessage(prompt);

                // Modelden yanıt al
                var response = await _chatService.GetChatMessageContentAsync(chatHistory);

                // JSON'u temizle ve çıkar
                var cleanJson = ExtractJsonFromResponse(response.Content);

                if (string.IsNullOrEmpty(cleanJson))
                {
                    throw new Exception("AI modeli JSON formatında yanıt vermedi");
                }

                return JsonSerializer.Deserialize<HistoricalStructureAnalysis>(cleanJson, _jsonOptions)
                    ?? throw new Exception("JSON dönüşümü başarısız oldu");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tarihi yapı analizinde hata oluştu");
                return new HistoricalStructureAnalysis
                {
                    Name = structureName,
                    Error = "Analiz sırasında hata oluştu: " + ex.Message,
                    InterestingFacts = new List<string>(),
                    VisitorTips = new List<string>()
                };
            }
        }

        private string ExtractJsonFromResponse(string response)
        {
            if (string.IsNullOrEmpty(response))
                return null;

            // JSON bloklarını bul
            var jsonMatch = Regex.Match(response, @"\{.*\}", RegexOptions.Singleline);
            if (jsonMatch.Success)
            {
                return jsonMatch.Value;
            }

            // Code blokları içindeki JSON'u bul
            var codeBlockMatch = Regex.Match(response, @"```json\s*(\{.*\})\s*```", RegexOptions.Singleline);
            if (codeBlockMatch.Success)
            {
                return codeBlockMatch.Groups[1].Value;
            }

            // Sadece code blokları
            var simpleCodeBlock = Regex.Match(response, @"```\s*(\{.*\})\s*```", RegexOptions.Singleline);
            if (simpleCodeBlock.Success)
            {
                return simpleCodeBlock.Groups[1].Value;
            }

            return null;
        }

        public async Task<string> AnswerStructureQuestionAsync(string question, HistoricalStructureAnalysis context)
        {
            try
            {
                var chatHistory = new ChatHistory();
                chatHistory.AddSystemMessage("Sen bir turist rehberi ve tarih uzmanısın. Soruları kısa ve net cevapla.");

                string prompt = @$"Aşağıdaki soruyu verilen tarihi yapı bilgilerini kullanarak cevapla:

**Soru:** {question}

**Tarihi Yapı Bilgileri:**
{JsonSerializer.Serialize(context, _jsonOptions)}

Cevabında:
1. Doğru ve net bilgi ver
2. Eğer soru yapıyla ilgili değilse, bunu kibarca belirt
3. Bilgileri verilen bağlamla sınırlı tut
4. Türkçe ve anlaşılır bir dil kullan
5. Turistlere yönelik samimi bir üslup kullan";

                chatHistory.AddUserMessage(prompt);

                // Yanıt al
                var response = await _chatService.GetChatMessageContentAsync(chatHistory);

                return response.Content;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tarihi yapı sorusu cevaplanırken hata oluştu");
                return "Soru cevaplanırken hata oluştu. Lütfen daha sonra tekrar deneyin.";
            }
        }
    }

    public class HistoricalStructureAnalysis
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string ConstructionDate { get; set; } = string.Empty;
        public string Architect { get; set; } = string.Empty;
        public string CommissionedBy { get; set; } = string.Empty;
        public string ArchitecturalStyle { get; set; } = string.Empty;
        public string HistoricalSignificance { get; set; } = string.Empty;
        public string CurrentUse { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public List<string> InterestingFacts { get; set; } = new List<string>();
        public List<string> VisitorTips { get; set; } = new List<string>();
        public string Error { get; set; } = string.Empty;
    }
}