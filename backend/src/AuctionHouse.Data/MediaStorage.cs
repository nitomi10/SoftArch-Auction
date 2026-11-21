using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using AuctionHouse.Business.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Buffers.Text;

namespace AuctionHouse.Data;

public sealed class MediaStorage : IMediaStorage
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucket;

    public MediaStorage(IAmazonS3 s3, IConfiguration configuration)
    {
        _s3 = s3;
        // Overridable with Storage__BucketName; the object storage bucket is named "auctionhouse" by default.
        _bucket = configuration["Storage:BucketName"] ?? "auctionhouse";
    }

    public async Task<string> SaveAsync(Stream image, CancellationToken cancellationToken)
    {
        var blobId = Guid.NewGuid().ToString();

        var response = await _s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = blobId,
            InputStream = image,
            ContentType = "image/png",
        }, cancellationToken);
        if (response.HttpStatusCode != System.Net.HttpStatusCode.OK)
        {
            throw new Exception("Failed to upload image to S3");
        }

        return blobId;
    }

    public async Task<Stream> OpenAsync(string blobId, CancellationToken cancellationToken)
    {
        using var response = await _s3.GetObjectAsync(new GetObjectRequest
        {
            BucketName = _bucket,
            Key = blobId
        }, cancellationToken);
        if (response.HttpStatusCode != System.Net.HttpStatusCode.OK)
        {
            throw new Exception("Failed to download image from S3");
        }
        using var reader = new StreamReader(response.ResponseStream);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(string blobId, CancellationToken cancellationToken)
    {
        var response = await _s3.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = _bucket,
            Key = blobId
        }, cancellationToken);
        if (response.HttpStatusCode != System.Net.HttpStatusCode.NoContent)
        {
            throw new Exception("Failed to delete image from S3");
        }
    }
}
