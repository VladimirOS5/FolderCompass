using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;

namespace FolderCompass.Services;

public class FileService
{
    // pptx добавим в следующей версии
    private static readonly string[] AllowedExtensions = { ".txt", ".md", ".docx", ".xlsx" };

    public (bool ok, string? error, string? createdPath) Create(string parentPath, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return (false, "Имя файла пустое", null);

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return (false, $"Создание {ext} появится в следующей версии", null);
        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return (false, "Недопустимые символы в имени", null);

        var full = Path.Combine(parentPath, fileName);
        if (File.Exists(full) || Directory.Exists(full))
            return (false, "Такой элемент уже существует", null);

        try
        {
            switch (ext)
            {
                case ".txt":
                case ".md":
                    File.WriteAllText(full, "", System.Text.Encoding.UTF8);
                    break;
                case ".docx":
                    CreateDocx(full);
                    break;
                case ".xlsx":
                    CreateXlsx(full);
                    break;
            }
            return (true, null, full);
        }
        catch (Exception ex) { return (false, ex.Message, null); }
    }

    private static void CreateDocx(string path)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = doc.AddMainDocumentPart();
        main.Document = new Document(new Body());
    }

    private static void CreateXlsx(string path)
    {
        using var spread = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var wbPart = spread.AddWorkbookPart();
        wbPart.Workbook = new Workbook();

        var wsPart = wbPart.AddNewPart<WorksheetPart>();
        wsPart.Worksheet = new Worksheet(new SheetData());

        var sheets = wbPart.Workbook.AppendChild(new Sheets());
        sheets.AppendChild(new Sheet
        {
            Id = wbPart.GetIdOfPart(wsPart),
            SheetId = 1,
            Name = "Лист1"
        });
    }
}