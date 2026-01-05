using NLog;

namespace AuthProject.Services
{
    public class NLogService
    {
        private readonly Logger _logger;

        public NLogService()
        {
            _logger = LogManager.GetCurrentClassLogger();
        }

        public void LogInfo(string message)
        {
            _logger.Info(message);
        }

        public void LogWarning(string message)
        {
            _logger.Warn(message);
        }

        public void LogError(string message, Exception? ex = null)
        {
            if (ex != null)
                _logger.Error(ex, message);
            else
                _logger.Error(message);
        }

        public void LogDebug(string message)
        {
            _logger.Debug(message);
        }
    }
}