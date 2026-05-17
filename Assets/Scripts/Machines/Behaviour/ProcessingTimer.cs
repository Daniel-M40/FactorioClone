using Utilities;

namespace Machines.Behaviour
{
    public class ProcessingTimer
    {
        private readonly CountdownTimer _timer;
        public bool IsRunning => _timer.IsRunning;

        public event System.Action OnCycleComplete;

        public ProcessingTimer(float duration)
        {
            _timer = new CountdownTimer(duration);
            _timer.OnTimerStop += () => OnCycleComplete?.Invoke();
        }

        public void Start() => _timer.Start();
        public void SetTime(float time) => _timer.Time = time;
        public void Tick(float delta) => _timer.Tick(delta);
        public void Reset() => _timer.Reset();

        public void Dispose()
        {
            _timer.OnTimerStop -= () => OnCycleComplete?.Invoke();
        }
    }
}