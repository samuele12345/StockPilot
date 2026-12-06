using MyApp1.DTOs;

namespace MyApp1.Services.Interfaces
{
    public interface IBlobService
    {
        public Task<UploadedBlobUrls> UploadFile(Stream imgCode, Stream imgProd, string userId, string fileName, string endpoint);
        public Task DeleteFile(string itemBarcodeName, string itemProdName);
    }
}
