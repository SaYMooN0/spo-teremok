using System.Net;
using System.Net.Http.Headers;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Teremok.SharedStorage;

public static class StorageRegistration
{
    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration configuration) {
        string Required(string key) => configuration[$"S3:{key}"] is { Length: > 0 } value ? value :
            throw new InvalidOperationException($"Configure S3:{key}.");
        var endpoint = Required("Endpoint");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) {
            throw new InvalidOperationException("Configure S3:Endpoint as an HTTP URL.");
        }
        var bucket = Required("Bucket");
        var credentials = new BasicAWSCredentials(Required("AccessKey"), Required("SecretKey"));
        services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(credentials, new AmazonS3Config {
            ServiceURL = endpoint,
            AuthenticationRegion = configuration["S3:Region"] ?? "us-east-1",
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        }));
        return services.AddSingleton(provider => new ObjectStorage(provider.GetRequiredService<IAmazonS3>(), bucket));
    }
}

public sealed class ObjectStorage(IAmazonS3 s3, string bucket)
{
    public async Task Put(string key, string path, string contentType, CancellationToken ct) {
        const long multipartThreshold = 64L * 1024 * 1024;
        if (new FileInfo(path).Length < multipartThreshold) {
            await s3.PutObjectAsync(new PutObjectRequest {
                BucketName = bucket,
                Key = key,
                FilePath = path,
                ContentType = contentType
            }, ct);
            return;
        }
        using var transfer = new TransferUtility(s3, new TransferUtilityConfig {
            MinSizeBeforePartUpload = multipartThreshold
        });
        var upload = new TransferUtilityUploadRequest {
            BucketName = bucket,
            Key = key,
            FilePath = path,
            PartSize = 16L * 1024 * 1024
        };
        upload.Headers.ContentType = contentType;
        await transfer.UploadAsync(upload, ct);
    }

    public async Task Copy(string from, string to, CancellationToken ct) {
        await s3.CopyObjectAsync(new CopyObjectRequest {
            SourceBucket = bucket,
            SourceKey = from,
            DestinationBucket = bucket,
            DestinationKey = to
        }, ct);
    }

    public async Task Download(string key, string path, CancellationToken ct) {
        using var response = await Open(key, null, ct);
        await using var file = File.Create(path);
        await response.ResponseStream.CopyToAsync(file, ct);
    }

    public Task<GetObjectResponse> Open(string key, string? range, CancellationToken ct) =>
        s3.GetObjectAsync(new GetObjectRequest {
            BucketName = bucket,
            Key = key,
            ByteRange = range is null ? null : new ByteRange(range)
        }, ct);

    public async Task Delete(string key, CancellationToken ct) {
        await s3.DeleteObjectAsync(bucket, key, ct);
    }

    public async Task<IResult> Serve(string key, HttpContext context, bool download, string? fileName = null) {
        var range = context.Request.Headers.Range.ToString();
        if (range.Length > 0 && (!RangeHeaderValue.TryParse(range, out var parsed) || parsed.Unit != "bytes" ||
            parsed.Ranges.Count != 1)) {
            return Results.StatusCode(416);
        }
        try {
            var response = await Open(key, range.Length > 0 ? range : null, context.RequestAborted);
            return new StreamObject(response, download, fileName);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.RequestedRangeNotSatisfiable) {
            return Results.StatusCode((int)exception.StatusCode);
        }
    }

    private sealed class StreamObject(GetObjectResponse upstream, bool download, string? fileName) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext) {
            using (upstream) {
                var response = httpContext.Response;
                response.StatusCode = (int)upstream.HttpStatusCode;
                response.ContentType = upstream.Headers.ContentType;
                response.ContentLength = upstream.ContentLength;
                response.Headers.AcceptRanges = "bytes";
                response.Headers.CacheControl = "private, no-store";
                if (upstream.ContentRange is { Length: > 0 } contentRange) { response.Headers.ContentRange = contentRange; }
                if (download) {
                    response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") {
                        FileNameStar = fileName ?? "audio"
                    }.ToString();
                }
                await upstream.ResponseStream.CopyToAsync(response.Body, httpContext.RequestAborted);
            }
        }
    }
}
