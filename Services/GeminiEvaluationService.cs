using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TenderEvaluator.Models;

namespace TenderEvaluator.Services
{
    public class GeminiSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string ApiUrl { get; set; } = string.Empty;
        public int MaxTokens { get; set; }
    }

    public interface IGeminiEvaluationService
    {
        Task<EvaluationResult> EvaluateDocumentAsync(string documentText);
    }

    public class GeminiEvaluationService : IGeminiEvaluationService
    {
        private readonly HttpClient _httpClient;
        private readonly GeminiSettings _settings;
        private readonly ILogger<GeminiEvaluationService> _logger;

        public GeminiEvaluationService(
            HttpClient httpClient,
            IOptions<GeminiSettings> settings,
            ILogger<GeminiEvaluationService> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<EvaluationResult> EvaluateDocumentAsync(string documentText)
        {
            var prompt = BuildPrompt(documentText);

            var requestBody = new GeminiRequest
            {
                Contents = new List<GeminiContent>
                {
                    new GeminiContent
                    {
                        Parts = new List<GeminiPart>
                        {
                            new GeminiPart { Text = prompt }
                        }
                    }
                },
                GenerationConfig = new GeminiGenerationConfig
                {
                    MaxOutputTokens = _settings.MaxTokens,
                    Temperature = 0.3,
                    ResponseMimeType = "application/json"
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // API key Gemini dikirim sebagai query param, bukan header
            var url = $"{_settings.ApiUrl}?key={_settings.ApiKey}";

            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Gemini API error: {StatusCode} - {Body}", response.StatusCode, errorBody);
                throw new HttpRequestException($"Gemini API gagal: {response.StatusCode} - {errorBody}");
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseBody);

            var rawText = geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text
                ?? throw new InvalidOperationException("Response Gemini kosong atau tidak sesuai format.");

            return ParseEvaluationResult(rawText);
        }

        private string BuildPrompt(string documentText)
        {
            return $@"
Kamu adalah evaluator dokumen penawaran (tender/proposal) perusahaan.
Analisis teks dokumen penawaran berikut berdasarkan kriteria ini:

1. Nama Customer - apakah nama pelanggan/perusahaan tujuan tertera jelas?
2. Detail Penawaran - apakah ada penjelasan spesifikasi produk/jasa atau lingkup pekerjaan?
3. Perhitungan Harga - apakah ada rincian nilai, kalkulasi, atau penjelasan harga yang jelas?
4. Kelengkapan lain yang relevan (syarat & ketentuan, masa berlaku penawaran, kontak person, dsb).

Berikan skor akhir dalam skala desimal 1.00 - 5.00 (1 = sangat buruk, 5 = sangat lengkap dan baik).

PENTING: Balas HANYA dengan JSON valid, tanpa teks tambahan, tanpa markdown code fence, dengan format PERSIS seperti ini:
{{
  ""skor"": 3.75,
  ""analisis"": ""penjelasan detail alasan skor di sini"",
  ""kekurangan"": [""kekurangan 1"", ""kekurangan 2""],
  ""rekomendasi"": [""rekomendasi 1"", ""rekomendasi 2""]
}}

Berikut teks dokumen penawaran yang harus dianalisis:
---
{documentText}
---
";
        }

        private EvaluationResult ParseEvaluationResult(string rawText)
        {
            var cleaned = rawText.Trim();
            if (cleaned.StartsWith("```"))
            {
                cleaned = cleaned.Replace("```json", "").Replace("```", "").Trim();
            }

            try
            {
                var result = JsonSerializer.Deserialize<EvaluationResult>(cleaned, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return result ?? throw new InvalidOperationException("Gagal parsing JSON hasil evaluasi.");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Gagal parsing response Gemini: {RawText}", rawText);
                throw new InvalidOperationException("Response Gemini tidak sesuai format JSON yang diharapkan.", ex);
            }
        }
    }
}