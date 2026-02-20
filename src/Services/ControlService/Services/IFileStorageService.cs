namespace ControlService.Services;

public interface IFileStorageService
{
    Task<string> UploadFileAsync(Stream fileStream, string fileName);
}

public class SeaweedStorageService : IFileStorageService
{
    private readonly HttpClient _httpClient;
    private readonly string _filerUrl;

    public SeaweedStorageService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _filerUrl = configuration["SeaweedFS:FilerUrl"]!;
    }

    public async Task<string> UploadFileAsync(Stream fileStream, string fileName)
    {
        // SeaweedFS Filer expects multipart/form-data for uploads
        using var content = new MultipartFormDataContent();
        var streamContent = new StreamContent(fileStream);
        content.Add(streamContent, "file", fileName);
        
        var url = $"{_filerUrl.TrimEnd('/')}/{fileName}";
        
        var response = await _httpClient.PostAsync(url, content);
        response.EnsureSuccessStatusCode();
        
        return url;
    }
}
