namespace Anywhere.ArcGIS.Test.Integration
{
    using System;
    using System.Net.Http;
    using System.Threading.Tasks;

    /// <summary>
    /// Minimal retry helper built only on the BCL. Replaces Polly's WaitAndRetry policy used by the
    /// integration tests: retries <see cref="InvalidOperationException"/> and <see cref="HttpRequestException"/>
    /// up to three times with exponential back-off (2s, 4s, 8s).
    /// </summary>
    public class TestRetryPolicy
    {
        readonly int _retryCount;
        readonly TimeSpan[] _delays;

        public TestRetryPolicy(int retryCount, TimeSpan[] delays)
        {
            _retryCount = retryCount;
            _delays = delays ?? throw new ArgumentNullException(nameof(delays));
        }

        public Task Execute(Func<Task> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return Execute<object>(async () =>
            {
                await action().ConfigureAwait(false);
                return null;
            });
        }

        public async Task<T> Execute<T>(Func<Task<T>> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    return await action().ConfigureAwait(false);
                }
                catch (Exception ex) when (IsTransient(ex) && attempt < _retryCount)
                {
                    await Task.Delay(_delays[attempt]).ConfigureAwait(false);
                }
            }
        }

        static bool IsTransient(Exception ex)
        {
            return ex is InvalidOperationException || ex is HttpRequestException;
        }
    }
}
