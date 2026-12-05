using MyApp1.Services.Interfaces;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.Features;


namespace MyApp1.Services
{
    public class BlobService : IBlobService
    {
        private readonly BlobServiceClient _blobservice;

        public BlobService(BlobServiceClient blobservice)
        {
            _blobservice = blobservice;
        }

        public async Task<string[]> UploadFile(Stream img, Stream imgProd, string userId, string fileName)
        {
            const int maxSize = 2097152;

            if(imgProd == null || imgProd.Length == 0)
            {
                throw new ArgumentException("Invalid image!");
            }

            if(imgProd.Length >= maxSize)
            {
                throw new ArgumentException("Image max size: 2Mb");
            }

            var containeClient = _blobservice.GetBlobContainerClient("stockpilot-images");

            await containeClient.CreateIfNotExistsAsync();

            var blobBarcodeName = $"{userId}/barcode/BARCODE_{fileName}";

            await containeClient.UploadBlobAsync($"{blobBarcodeName}", img);

            var blobImgProdName = $"{userId}/imgProd/IMAGEPROD_{fileName}";

            await containeClient.UploadBlobAsync($"{blobImgProdName}", imgProd);

            return [blobBarcodeName, blobImgProdName];
        }
        public async Task DeleteFile(string userId, string fileName)
        {

        }
    }
}
