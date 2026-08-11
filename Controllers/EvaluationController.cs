using Microsoft.AspNetCore.Mvc;
using TenderEvaluator.Services;

namespace TenderEvaluator.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EvaluationController : ControllerBase
    {
        private readonly IPdfExtractionService _pdfExtractionService;
        private readonly IGeminiEvaluationService _geminiEvaluationService;
        private readonly ILogger<EvaluationController> _logger;

        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        public EvaluationController(
            IPdfExtractionService pdfExtractionService,
            IGeminiEvaluationService geminiEvaluationService,
            ILogger<EvaluationController> logger)
        {
            _pdfExtractionService = pdfExtractionService;
            _geminiEvaluationService = geminiEvaluationService;
            _logger = logger;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(MaxFileSizeBytes)]
        public async Task<IActionResult> UploadAndEvaluate(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "File tidak ditemukan. Mohon unggah file PDF." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".pdf" || file.ContentType != "application/pdf")
                return BadRequest(new { message = "Hanya file PDF yang diperbolehkan." });

            if (file.Length > MaxFileSizeBytes)
                return BadRequest(new { message = "Ukuran file maksimal 10MB." });

            try
            {
                string extractedText;
                using (var stream = file.OpenReadStream())
                {
                    extractedText = _pdfExtractionService.ExtractText(stream);
                }

                if (string.IsNullOrWhiteSpace(extractedText))
                    return BadRequest(new { message = "Tidak ada teks yang bisa diekstrak dari PDF." });

                var evaluationResult = await _geminiEvaluationService.EvaluateDocumentAsync(extractedText);

                return Ok(evaluationResult);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error saat memanggil Gemini API");
                return StatusCode(502, new { message = "Gagal menghubungi layanan AI evaluasi.", detail = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error tidak terduga saat proses evaluasi");
                return StatusCode(500, new { message = "Terjadi kesalahan internal.", detail = ex.Message });
            }
        }
    }
}