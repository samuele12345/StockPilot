namespace MyApp1.Services.Interfaces
{
    public interface IBlobService
    {
        public Task<string[]> UploadFile(Stream imgCode, Stream imgProd, string userId, string fileName);
        public Task DeleteFile(string userId, string fileName);
    }
}
