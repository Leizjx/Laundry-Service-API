using Microsoft.AspNetCore.Http;
using LaundryServiceAPI.Models;
using static LaundryServiceAPI.DTOs.FileUploadDbDto;

namespace LaundryServiceAPI.Services
{
    public interface IFileService
    {
        Task<FileResponseDto> UploadFileAsync(IFormFile file);
        Task<FileDownloadDto?> GetFileForDownloadAsync(int id);
    }
}
