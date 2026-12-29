namespace SwipeHop;

enum Swipe { None, Left, Right, Up, Down }

/// <summary>Turns touchpad frames into at most one swipe per three-finger contact.</summary>
sealed class SwipeDetector
{
    // Fraction of the touchpad's width.
    const double Threshold = 0.08;
    const double AxisRatio = 1.5;
    // Covers a lost finger-up report, which would otherwise block every later swipe.
    const long StaleMs = 500;

    readonly Dictionary<int, Contact> _start = [];
    bool _done;
    long _lastFrame;

    public Swipe Process(IReadOnlyList<Contact> contacts, long nowMs)
    {
        if (contacts.Count == 0 || nowMs - _lastFrame > StaleMs)
        {
            _start.Clear();
            _done = false;
        }
        _lastFrame = nowMs;

        if (contacts.Count > 3) _done = true;
        if (_done) return Swipe.None;
        if (contacts.Count < 3)
        {
            _start.Clear();
            return Swipe.None;
        }

        if (_start.Count == 0 || contacts.Any(c => !_start.ContainsKey(c.Id)))
        {
            _start.Clear();
            foreach (var c in contacts) _start[c.Id] = c;
            return Swipe.None;
        }

        double dx = contacts.Average(c => c.X - _start[c.Id].X);
        double dy = contacts.Average(c => c.Y - _start[c.Id].Y);

        if (Math.Abs(dx) >= Threshold && Math.Abs(dx) >= AxisRatio * Math.Abs(dy))
        {
            _done = true;
            return dx < 0 ? Swipe.Left : Swipe.Right;
        }
        if (Math.Abs(dy) >= Threshold)
        {
            _done = true;
            if (Math.Abs(dy) >= AxisRatio * Math.Abs(dx)) return dy < 0 ? Swipe.Up : Swipe.Down;
        }
        return Swipe.None;
    }
}
