using Microsoft.Win32;
using PdfSharpCore.Pdf;
using PdfSharpCore.Drawing;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using UglyToad.PdfPig;
using System.Windows.Controls;

namespace TranslatorApp
{
    public partial class MainWindow : Window
    {
        private string selectedFile;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void BrowseFile(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "PDF Files|*.pdf" };
            if (dialog.ShowDialog() == true)
            {
                selectedFile = dialog.FileName;
                StatusText.Text = "Fichier sélectionné : " + selectedFile;
            }
        }

        private async void TranslateDocument(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFile))
            {
                MessageBox.Show("Veuillez choisir un fichier.");
                return;
            }

            if (LangComboBox.SelectedItem is not ComboBoxItem selectedItem)
            {
                MessageBox.Show("Veuillez choisir une langue cible.");
                return;
            }

            string targetLang = selectedItem.Tag.ToString();
            string originalText = ExtractTextFromPdf(selectedFile);
            StatusText.Text = "Traduction en cours...";

            try
            {
                string translatedText = await TranslateText(originalText, targetLang);
                string outputPath = Path.Combine(Path.GetDirectoryName(selectedFile),
                    Path.GetFileNameWithoutExtension(selectedFile) + $"_{targetLang}.pdf");

                SaveTextToPdf(translatedText, outputPath);
                StatusText.Text = "Fichier traduit enregistré :\n" + outputPath;
            }
            catch (Exception ex)
            {
                StatusText.Text = "Erreur : " + ex.Message;
            }
        }

        private string ExtractTextFromPdf(string path)
        {
            using var document = PdfDocument.Open(path);
            return string.Join("\n", document.GetPages().Select(p => p.Text));
        }

        private void SaveTextToPdf(string text, string outputPath)
        {
            var doc = new PdfDocument();
            var page = doc.AddPage();
            var gfx = XGraphics.FromPdfPage(page);
            var font = new XFont("Arial", 12);

            gfx.DrawString(text, font, XBrushes.Black,
                new XRect(20, 20, page.Width - 40, page.Height - 40),
                XStringFormats.TopLeft);

            using var stream = File.Create(outputPath);
            doc.Save(stream);
        }

        private async Task<string> TranslateText(string inputText, string targetLang)
        {
            using var client = new HttpClient();
            var payload = new
            {
                q = inputText,
                source = "auto",
                target = targetLang,
                format = "text"
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://libretranslate.de/translate", content);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(result);
            return doc.RootElement.GetProperty("translatedText").GetString();
        }
    }
}
