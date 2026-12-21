using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.HttpClient;
using Soenneker.Extensions.ValueTask;
using Soenneker.SendGrid.Client.Validation.Abstract;
using Soenneker.SendGrid.Validation.Abstract;
using Soenneker.SendGrid.Validation.Requests;
using Soenneker.SendGrid.Validation.Responses;

namespace Soenneker.SendGrid.Validation;

/// <inheritdoc cref="ISendGridValidationUtil" />
public sealed class SendGridValidationUtil : ISendGridValidationUtil
{



    private static readonly Action<ILogger, string?, Exception?> _logDisabled =
        LoggerMessage.Define<string?>(LogLevel.Debug, default, "==SendGridValidation: Disabled via config, passing email ({email})", new LogDefineOptions { SkipEnabledCheck = true });
    private static readonly Action<ILogger, string?, string?, Exception?> _logValidating =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "==SendGridValidation: Validating email ({email}) for source ({source})...", new LogDefineOptions { SkipEnabledCheck = true });
    private static readonly Action<ILogger, string?, Exception?> _logNullResult =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "==SendGridValidation: Response was null for ({email}), passing");
    private static readonly Action<ILogger, string?, string?, Exception?> _logVerdict =
        LoggerMessage.Define<string?, string?>(LogLevel.Debug, default, "==SendGridValidation: Result for email ({email}): {verdict}", new LogDefineOptions { SkipEnabledCheck = true });
    private static readonly Action<ILogger, string?, string?, Exception?> _logError =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "==SendGridValidation: Error validating email {email} from {source}");
    private static readonly Action<ILogger, string?, Exception?> _logFallback =
        LoggerMessage.Define<string?>(LogLevel.Warning, default, "==SendGridValidation: Falls out of catch ({email})");

    private readonly ILogger<SendGridValidationUtil> _logger;
    private readonly ISendGridValidationClientUtil _sendGridValidationClientUtil;
    private readonly bool _log;
    private readonly bool _enabled;

    public SendGridValidationUtil(IConfiguration configuration, ILogger<SendGridValidationUtil> logger, ISendGridValidationClientUtil sendGridValidationClientUtil)
    {
        _logger = logger;
        _sendGridValidationClientUtil = sendGridValidationClientUtil;

        _enabled = bool.Parse(configuration.GetStringStrict("SendGrid:Validation:Enabled"));
        _log = configuration.GetValue<bool>("SendGrid:Validation:LogEnabled");
    }

    public async ValueTask<EmailValidationResult?> Validate(string email, string source, CancellationToken cancellationToken = default)
    {
        if (!_enabled)
        {
            if (_log && _logger.IsEnabled(LogLevel.Debug))
                _logDisabled(_logger, email, null);

            return null;
        }

        if (_log && _logger.IsEnabled(LogLevel.Debug))
            _logValidating(_logger, email, source, null);

        try
        {
            HttpClient client = await _sendGridValidationClientUtil.Get(cancellationToken).NoSync();

            var request = new SendGridValidationRequest { Email = email, Source = source };

            EmailValidationResult? result = await client
                .SendToTypeWithRetry(HttpMethod.Post, "v3/validations/email", request,
                    SendGridValidationJsonContext.Default.SendGridValidationRequest, SendGridValidationJsonContext.Default.EmailValidationResult,
                    2, _logger, null, _log, cancellationToken).NoSync();

            if (result?.Result == null)
            {
                if (_log)
                    _logNullResult(_logger, email, null);

                return null;
            }

            if (_log && _logger.IsEnabled(LogLevel.Debug))
                _logVerdict(_logger, email, result.Result.Verdict, null);

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logError(_logger, email, source, e);
        }

        if (_log)
            _logFallback(_logger, email, null);

        return null;
    }

    public async ValueTask<bool> GetVerdict(string email, string source, CancellationToken cancellationToken = default)
    {
        if (!_enabled)
        {
            if (_log && _logger.IsEnabled(LogLevel.Debug))
                _logDisabled(_logger, email, null);

            return true;
        }

        EmailValidationResult? result = await Validate(email, source, cancellationToken).NoSync();

        if (result?.Result == null)
            return true;

        bool rtnResult = result.Result.Verdict == "Valid";

        return rtnResult;
    }
}
