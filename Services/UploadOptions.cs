namespace SqmsApp.Services;

/// <summary>Settings for query attachments. They are read from the "Uploads" section of appsettings.json.</summary>
public class UploadOptions
{
    /// <summary>Folder for the uploaded files, relative to the project folder. It is outside wwwroot on purpose.</summary>
    public string Folder { get; set; } = "App_Data/uploads";

    public int MaxFileSizeMb { get; set; } = 2;

    public int MaxFilesPerQuery { get; set; } = 5;

    /// <summary>
    /// The allowed types are listed only in appsettings.json. Configuration binding adds its values to a default
    /// array instead of replacing it, so a default list here would show every type twice.
    /// </summary>
    public string[] AllowedExtensions { get; set; } = Array.Empty<string>();
}
