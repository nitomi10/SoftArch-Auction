using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace AuctionHouse.Api.Tests;

public class UnitTest1
{
    [Fact]
    public async Task TestGarageAsync()
    {
        var config = new AmazonS3Config
        {
            ServiceURL = "http://localhost:3900",
            ForcePathStyle = true,
            AuthenticationRegion = "garage",

            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };

        var credentials = new BasicAWSCredentials("GKe6ac8c04f8be722f10edb6167e79c3ce", "598cc8d5548107cf0d53e590e2f5648d46cc8d5e4ad6963c03ec9a8d6b96c5a1");
        using var s3 = new AmazonS3Client(credentials, config);

        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = "auctionhouse",
            Key = "prog.cs",
            FilePath = @"C:\Users\Zoli\SoftArch-Auction\backend\src\AuctionHouse.Api\Program.cs"
        });

        using var response = await s3.GetObjectAsync(new GetObjectRequest
        {
            BucketName = "auctionhouse",
            Key = "prog.cs"
        });
        using var reader = new StreamReader(response.ResponseStream);
        Console.WriteLine(await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task TestPostgresAsync()
    {

    }
}
