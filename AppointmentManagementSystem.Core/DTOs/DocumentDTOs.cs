// AppointmentManagementSystem.Core/DTOs/DocumentDTOs.cs
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class UploadDocumentRequest
    {
        [Required]
        public Guid UserId { get; set; }

        [Required]
        public string DocumentType { get; set; }

        [Required]
        public IFormFile File { get; set; }
    }

    public class DocumentDto
    {
        public Guid Id { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
        public string FileUrl { get; set; }
        public long FileSize { get; set; }
        public bool IsVerified { get; set; }
        public DateTime UploadedAt { get; set; }
    }

    public class VerifyDocumentRequest
    {
        [Required]
        public Guid DocumentId { get; set; }

        public bool IsVerified { get; set; }

        public string Remarks { get; set; }
    }
}