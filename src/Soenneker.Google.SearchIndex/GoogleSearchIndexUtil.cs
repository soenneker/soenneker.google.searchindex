using Soenneker.Google.SearchIndex.Abstract;
using System.Threading.Tasks;
using System.Net;
using System.Threading;
using Google;
using Google.Apis.Indexing.v3;
using Google.Apis.Indexing.v3.Data;
using Microsoft.Extensions.Logging;
using Soenneker.Google.IndexingService.Abstract;
using System;
using Soenneker.Extensions.ValueTask;
using Soenneker.Extensions.Task;

namespace Soenneker.Google.SearchIndex;

/// <inheritdoc cref="IGoogleSearchIndexUtil" />
public sealed class GoogleSearchIndexUtil : IGoogleSearchIndexUtil
{
    private static readonly Action<ILogger, string, string, Exception?> _logRequest =
        LoggerMessage.Define<string, string>(LogLevel.Information, default, "{method} for URI: {uri} ...");

    private readonly IGoogleIndexingServiceUtil _googleIndexingServiceUtil;
    private readonly ILogger<GoogleSearchIndexUtil> _logger;

    public GoogleSearchIndexUtil(IGoogleIndexingServiceUtil googleIndexingServiceUtil, ILogger<GoogleSearchIndexUtil> logger)
    {
        _googleIndexingServiceUtil = googleIndexingServiceUtil;
        _logger = logger;
    }

    public async ValueTask<PublishUrlNotificationResponse> AddUpdateIndex(string jobUrl, string action, string fileName, CancellationToken cancellationToken = default)
    {
        global::Google.Apis.Indexing.v3.IndexingService service = await _googleIndexingServiceUtil.Get(fileName, cancellationToken).NoSync();

        _logRequest(_logger, nameof(AddUpdateIndex), jobUrl, null);

        var requestBody = new UrlNotification
        {
            Url = jobUrl,
            Type = action
        };

        var publishRequest = new UrlNotificationsResource.PublishRequest(service, requestBody);

        return await publishRequest.ExecuteAsync(cancellationToken).NoSync();
    }

    public async ValueTask<UrlNotificationMetadata?> GetIndexStatus(string jobUrl, string fileName, CancellationToken cancellationToken = default)
    {
        global::Google.Apis.Indexing.v3.IndexingService service = await _googleIndexingServiceUtil.Get(fileName, cancellationToken).NoSync();

        _logRequest(_logger, nameof(GetIndexStatus), jobUrl, null);

        var metaDataRequest = new UrlNotificationsResource.GetMetadataRequest(service)
        {
            Url = jobUrl
        };

        try
        {
            UrlNotificationMetadata? result = await metaDataRequest.ExecuteAsync(cancellationToken).NoSync();
            return result;
        }
        catch (GoogleApiException e) when (e.HttpStatusCode == HttpStatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
                _logger.LogDebug(e, "No indexing notification metadata exists for {Uri}", jobUrl);
            return null;
        }
    }
}
