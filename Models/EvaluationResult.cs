using System.Text.Json.Serialization;

namespace TenderEvaluator.Models
{
    // Response final ke client — TETAP SAMA, gak berubah
    public class EvaluationResult
    {
        [JsonPropertyName("skor")]
        public decimal Skor { get; set; }

        [JsonPropertyName("analisis")]
        public string Analisis { get; set; } = string.Empty;

        [JsonPropertyName("kekurangan")]
        public List<string> Kekurangan { get; set; } = new();

        [JsonPropertyName("rekomendasi")]
        public List<string> Rekomendasi { get; set; } = new();
    }

    // ===== Model buat request ke Gemini API =====
    public class GeminiRequest
    {
        [JsonPropertyName("contents")]
        public List<GeminiContent> Contents { get; set; } = new();

        [JsonPropertyName("generationConfig")]
        public GeminiGenerationConfig? GenerationConfig { get; set; }
    }

    public class GeminiContent
    {
        [JsonPropertyName("parts")]
        public List<GeminiPart> Parts { get; set; } = new();
    }

    public class GeminiPart
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    public class GeminiGenerationConfig
    {
        [JsonPropertyName("maxOutputTokens")]
        public int MaxOutputTokens { get; set; }

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.3;

        [JsonPropertyName("responseMimeType")]
        public string ResponseMimeType { get; set; } = "application/json";
    }

    // ===== Model buat parsing response dari Gemini API =====
    public class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidate> Candidates { get; set; } = new();
    }

    public class GeminiCandidate
    {
        [JsonPropertyName("content")]
        public GeminiContent? Content { get; set; }
    }
}