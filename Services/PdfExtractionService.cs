using UglyToad.PdfPig;

namespace TenderEvaluator.Services
{
    public interface IPdfExtractionService
    {
        string ExtractText(Stream pdfStream);
    }

    public class PdfExtractionService : IPdfExtractionService
    {
        public string ExtractText(Stream pdfStream)
        {
            using var document = PdfDocument.Open(pdfStream);
            var sb = new System.Text.StringBuilder();

            foreach (var page in document.GetPages())
            {
                sb.AppendLine(page.Text);
            }

            return sb.ToString();
        }
    }
}