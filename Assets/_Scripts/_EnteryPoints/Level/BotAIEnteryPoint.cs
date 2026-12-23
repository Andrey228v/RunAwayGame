using Assets._Scripts.ObjectsScripts.Bots;
using Cysharp.Threading.Tasks;
using System.Threading;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints.Level
{
    public sealed class BotAIEnteryPoint : IAsyncStartable
    {
        private const int BotCount = 12;
        private const int SpawnIntervalMs = 1000;
        private readonly BotsController _bots;

        public BotAIEnteryPoint(BotsController bots)
        {
            _bots = bots;
        }

        public async UniTask StartAsync(CancellationToken cancellation = default)
        {
            for (int i = 0; i < BotCount; i++)
            {
                if (i > 0 && await UniTask.Delay(SpawnIntervalMs, cancellationToken: cancellation)
                    .SuppressCancellationThrow())
                {
                    return;
                }

                if (cancellation.IsCancellationRequested)
                {
                    return;
                }

                _bots.CreateBot();
            }
        }
    }
}
