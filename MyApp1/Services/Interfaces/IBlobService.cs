using MyApp1.DTOs;

namespace MyApp1.Services.Interfaces
{
    public interface IBlobService
    {
        Task<UploadedBlobUrls> UploadFile(Stream imgCode, Stream imgProd, string userId, string fileName, string endpoint);
        Task DeleteFile(string itemBarcodeName, string itemProdName);
        Task UpdateImg(string itemName, Stream img);
    }
}
