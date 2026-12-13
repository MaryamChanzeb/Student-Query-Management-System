namespace SqmsApp.Services;

/// <summary>Settings for query attachments. They are read from the "Uploads" section of appsettings.json.</summary>
public class UploadOptions
{
    /// <summary>Folder for the uploaded files, relative to the project folder. It is outside wwwroot on purpose.</summary>
    public string Folder { get; set; } = "App_Data/uploads";

    public int MaxFileSizeMb { get; set; } = 2;

    public int MaxFilesPerQuery { get; set; } = 5;

    public string[] AllowedExtensions { get; set; } = { ".pdf", ".png", ".jpg", ".jpeg", ".docx", ".txt" };
}
