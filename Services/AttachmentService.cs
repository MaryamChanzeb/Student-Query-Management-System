using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SqmsApp.Data;
using SqmsApp.Models;

namespace SqmsApp.Services;

/// <summary>
/// Bonus feature: file attachments on a query. Every upload goes through <see cref="ValidateAsync"/>, which limits
/// the size, the number of files and the file type (extension AND the first bytes of the file), so a
/// renamed .exe cannot be uploaded as a .pdf.
/// </summary>
public class AttachmentService
{
    // Content types are chosen by us from the extension. We never trust the one the browser sends.
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".txt"] = "text/plain"
    };

    private readonly ApplicationDbContext _db;
    private readonly UploadOptions _options;
    private readonly string _folderPath;

    public AttachmentService(ApplicationDbContext db, IOptions<UploadOptions> options, IWebHostEnvironment env)
    {
        _db = db;
        _options = options.Value;
        _folderPath = Path.Combine(env.ContentRootPath, _options.Folder);
    }

    public long MaxBytes => _options.MaxFileSizeMb * 1024L * 1024L;

    /// <summary>Text shown next to upload buttons, for example "PDF, PNG, JPG up to 2 MB".</summary>
    public string Hint =>
        string.Join(", ", _options.AllowedExtensions.Select(e => e.TrimStart('.').ToUpperInvariant())) +
        $" · max {_options.MaxFileSizeMb} MB";

    public string AcceptAttribute => string.Join(",", _options.AllowedExtensions);

    /// <summary>Returns null when the file is fine, otherwise a message for the user.</summary>
    public async Task<string?> ValidateAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return "Please choose a file.";
        }

        if (file.Length > MaxBytes)
        {
            return $"The file is too big. The limit is {_options.MaxFileSizeMb} MB.";
        }

        var extension = Path.GetExtension(file.FileName);
        var allowed = _options.AllowedExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
        if (!allowed || !ContentTypes.ContainsKey(extension))
        {
            return "This file type is not allowed. Allowed types: " +
                   string.Join(", ", _options.AllowedExtensions) + ".";
        }

        // Check the first bytes ("magic numbers") so the content matches the extension.
        var header = new byte[8];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        }

        if (!HeaderMatches(extension.ToLowerInvariant(), header, read))
        {
            return "The content of the file does not match its type.";
        }

        return null;
    }

    private static bool HeaderMatches(string extension, byte[] h, int read)
    {
        switch (extension)
        {
            case ".pdf":   // %PDF
                return read >= 4 && h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46;
            case ".png":
                return read >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
            case ".jpg":
            case ".jpeg":
                return read >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            case ".docx":  // a .docx is a zip file: "PK"
                return read >= 4 && h[0] == 0x50 && h[1] == 0x4B && h[2] == 0x03 && h[3] == 0x04;
            case ".txt":   // plain text must not contain zero bytes
                return !h.Take(read).Contains((byte)0);
            default:
                return false;
        }
    }

    /// <summary>Checks the file and the per-query limit, stores the file and adds the row. Returns an error text or null.</summary>
    public async Task<string?> SaveAsync(int queryId, int uploadedById, IFormFile? file)
    {
        var error = await ValidateAsync(file);
        if (error != null)
        {
            return error;
        }

        var count = await _db.QueryAttachments.CountAsync(a => a.QueryId == queryId);
        if (count >= _options.MaxFilesPerQuery)
        {
            return $"A query can have at most {_options.MaxFilesPerQuery} attachments.";
        }

        var extension = Path.GetExtension(file!.FileName).ToLowerInvariant();
        var storedName = Guid.NewGuid().ToString("N") + extension;

        Directory.CreateDirectory(_folderPath);
        await using (var target = new FileStream(Path.Combine(_folderPath, storedName), FileMode.CreateNew))
        {
            await file.CopyToAsync(target);
        }

        // Path.GetFileName removes any folder part that a browser or a hacker might send.
        var displayName = Path.GetFileName(file.FileName);
        if (displayName.Length > 200)
        {
            displayName = displayName[..190] + extension;
        }

        _db.QueryAttachments.Add(new QueryAttachment
        {
            QueryId = queryId,
            UploadedById = uploadedById,
            OriginalFileName = displayName,
            StoredFileName = storedName,
            ContentType = ContentTypes[extension],
            SizeBytes = file.Length,
            UploadedOn = DateTime.Now
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            DeleteFiles(new[] { storedName });   // do not leave an orphan file behind
            throw;
        }

        return null;
    }

    public string? GetFullPath(string storedFileName)
    {
        // The stored name is ours (Guid + extension), but check anyway: no folders allowed.
        if (storedFileName != Path.GetFileName(storedFileName))
        {
            return null;
        }

        var fullPath = Path.Combine(_folderPath, storedFileName);
        return File.Exists(fullPath) ? fullPath : null;
    }

    public async Task<List<string>> GetStoredNamesAsync(int queryId) =>
        await _db.QueryAttachments.AsNoTracking()
            .Where(a => a.QueryId == queryId)
            .Select(a => a.StoredFileName)
            .ToListAsync();

    /// <summary>Removes files from disk. Called after the database rows are gone. Never throws.</summary>
    public void DeleteFiles(IEnumerable<string> storedFileNames)
    {
        foreach (var name in storedFileNames)
        {
            try
            {
                var path = GetFullPath(name);
                if (path != null)
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // A locked file is not worth failing the request for.
            }
        }
    }
}
