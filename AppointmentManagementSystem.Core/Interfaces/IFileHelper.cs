// AppointmentManagementSystem.Core/Interfaces/IFileHelper.cs
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IFileHelper
    {
        Task<string> SaveFileAsync(IFormFile file, string uploadPath, string fileName = null);
        bool DeleteFile(string filePath);
        string GetMimeType(string fileName);
        string FormatFileSize(long bytes);
        bool IsValidImage(IFormFile file);
        bool IsValidDocument(IFormFile file);
        bool IsFileSizeValid(IFormFile file, long maxSizeInBytes);
    }
}