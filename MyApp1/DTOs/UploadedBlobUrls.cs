using MyApp1.DTOs.Interfaces;

namespace MyApp1.DTOs
{
    public class UploadedBlobUrls: IUploadedBlobUrls
    {
        private readonly string _blobBarcodeUrl;
        private readonly string _blobImageProdUrl;
        public UploadedBlobUrls(string blobBarcodeUrl, string blobImageProdUrl)
        {
            _blobBarcodeUrl = blobBarcodeUrl;
            _blobImageProdUrl = blobImageProdUrl;
        }

        public string BarcodeUrl()
        {
            return _blobBarcodeUrl;
        }
        public string ImgProdUrl()
        {
            return _blobImageProdUrl;
        }
    }
}
