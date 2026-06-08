using Hangfire;
using HTruyen.Domain.Interfaces;

namespace HTruyen.Infrastructure.Services
{
    public class BackgroundJobService : IBackgroundJobService
    {
        public void TriggerMangaSync()
        {
            RecurringJob.TriggerJob("scan-new-chapters");
        }
    }
}
