using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Interpola una matrice di guadagni EQ (canali × bande) su una durata configurabile.
/// Gira sul thread UI tramite <see cref="Timer"/> e usa uno <see cref="Stopwatch"/>
/// per rispettare la durata reale indipendentemente dal jitter dei tick.
/// Non conosce né il protocollo né i controlli: il chiamante applica i valori.
/// </summary>
internal sealed class EqTransition : IDisposable
{
    private const int Channels = 4;

    private const int Bands = 31;

    private readonly Timer timer;

    private readonly Stopwatch clock = new Stopwatch();

    private ushort[,] start;

    private ushort[,] target;

    private int durationMs;

    private bool running;

    private Action<ushort[,], bool> onStep;

    public EqTransition()
    {
        timer = new Timer();
        timer.Interval = 30;
        timer.Tick += Timer_Tick;
    }

    public bool IsRunning
    {
        get
        {
            return running;
        }
    }

    /// <summary>
    /// Copia della matrice obiettivo della transizione in corso (null se ferma):
    /// usata dalla cronologia per registrare lo stato "intenzionale" anche a
    /// metà animazione.
    /// </summary>
    public ushort[,] Target
    {
        get
        {
            return (target == null) ? null : (ushort[,])target.Clone();
        }
    }

    public void Start(ushort[,] from, ushort[,] to, int durationMilliseconds, Action<ushort[,], bool> step)
    {
        if (from == null || to == null || step == null)
        {
            return;
        }
        if (from.GetLength(0) != Channels || to.GetLength(0) != Channels || from.GetLength(1) != Bands || to.GetLength(1) != Bands)
        {
            return;
        }

        Cancel();
        start = (ushort[,])from.Clone();
        target = (ushort[,])to.Clone();
        durationMs = Math.Max(1, durationMilliseconds);
        onStep = step;
        running = true;
        clock.Restart();
        timer.Start();
    }

    public void Cancel()
    {
        running = false;
        timer.Stop();
        clock.Reset();
        onStep = null;
        start = null;
        target = null;
    }

    private void Timer_Tick(object sender, EventArgs e)
    {
        if (!running || start == null || target == null)
        {
            return;
        }

        long elapsed = clock.ElapsedMilliseconds;
        if (elapsed >= durationMs)
        {
            ushort[,] final = (ushort[,])target.Clone();
            Action<ushort[,], bool> callback = onStep;
            Cancel();
            callback?.Invoke(final, true);
            return;
        }

        double t = elapsed / (double)durationMs;
        double eased = t * t * (3.0 - 2.0 * t);
        ushort[,] values = new ushort[Channels, Bands];
        for (int channel = 0; channel < Channels; channel++)
        {
            for (int band = 0; band < Bands; band++)
            {
                int from = start[channel, band];
                int to = target[channel, band];
                int value = from + (int)Math.Round((to - from) * eased);
                values[channel, band] = (ushort)Math.Max(0, Math.Min(120, value));
            }
        }

        onStep?.Invoke(values, false);
    }

    public void Dispose()
    {
        Cancel();
        timer.Tick -= Timer_Tick;
        timer.Dispose();
    }
}
