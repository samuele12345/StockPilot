using MyApp1.Services.Interfaces;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.Features;
using MyApp1.DTOs;


namespace MyApp1.Services
{
    public class BlobService : IBlobService
    {
        private readonly BlobServiceClient _blobservice;

        public BlobService(BlobServiceClient blobservice)
        {
            _blobservice = blobservice;
        }

        public async Task<UploadedBlobUrls> UploadFile(Stream img, Stream imgProd, string userId, string fileName, string endpoint)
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

            const string containerName = "stockpilot-images";
            var containeClient = _blobservice.GetBlobContainerClient(containerName);

            await containeClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

            var blobBarcodeName = $"{userId}/barcode/BARCODE-{fileName}.jpg";

            await containeClient.UploadBlobAsync($"{blobBarcodeName}", img);

            var blobImgProdName = $"{userId}/imgProd/IMAGEPROD-{fileName}.jpg";

            await containeClient.UploadBlobAsync($"{blobImgProdName}", imgProd);

            var containerEndpoint = $"{endpoint.TrimEnd('/')}/{containerName}";

            return new UploadedBlobUrls($"{containerEndpoint}/{blobBarcodeName}", $"{containerEndpoint}/{blobImgProdName}");
        }
        public async Task DeleteFile(string itemBarcodeName, string itemProdName)
        {
            if(string.IsNullOrWhiteSpace(itemBarcodeName) || string.IsNullOrWhiteSpace(itemProdName))
            {
                throw new ArgumentException("Invalid paths!");
            }

            var blobContainer = _blobservice.GetBlobContainerClient("stockpilot-images");

            var blobBarcode = blobContainer.GetBlobClient(itemBarcodeName);

            var response = await blobBarcode.DeleteIfExistsAsync();

            var blobProd = blobContainer.GetBlobClient(itemProdName);

            await blobProd.DeleteIfExistsAsync();
        }

        public async Task UpdateImg(string itemName, Stream img)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                throw new ArgumentException("Invalid product path!");
            }

            var blobContainer = _blobservice.GetBlobContainerClient("stockpilot-images");

            var blobItem = blobContainer.GetBlobClient(itemName);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

            var response = await blobItem.UploadAsync(img, overwrite: true, cts.Token);
        }
    }
}
