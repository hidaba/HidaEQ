using System;
using System.Collections.Generic;

namespace EQControl;

/// <summary>
/// Snapshot completo dello stato della curva EQ: matrici base ed effettive
/// (effettiva = quella mostrata dai fader e inviata al DSP) di entrambi gli
/// slot A/B, le due percentuali Amount e lo slot attivo. Matrici 4 canali x
/// 31 bande in raw 0-120. Snapshotting dello stato completo permette all'undo
/// di tornare indietro anche attraverso un cambio di slot o una copia A/B.
/// </summary>
public sealed class EqHistoryState
{
    public const int Channels = 4;

    public const int Bands = 31;

    /// <summary>Slot attivo al momento dello snapshot (false = A, true = B).</summary>
    public bool SlotBActive { get; set; }

    /// <summary>Percentuale Amount dello slot A (-100..200).</summary>
    public int AmountA { get; set; }

    /// <summary>Percentuale Amount dello slot B (-100..200).</summary>
    public int AmountB { get; set; }

    /// <summary>Curva base dello slot A (prima dello scaling Amount).</summary>
    public ushort[,] BaseA { get; set; }

    /// <summary>Curva base dello slot B.</summary>
    public ushort[,] BaseB { get; set; }

    /// <summary>Curva effettiva dello slot A.</summary>
    public ushort[,] SlotA { get; set; }

    /// <summary>Curva effettiva dello slot B.</summary>
    public ushort[,] SlotB { get; set; }

    public EqHistoryState Clone()
    {
        return new EqHistoryState
        {
            SlotBActive = SlotBActive,
            AmountA = AmountA,
            AmountB = AmountB,
            BaseA = CloneMatrix(BaseA),
            BaseB = CloneMatrix(BaseB),
            SlotA = CloneMatrix(SlotA),
            SlotB = CloneMatrix(SlotB),
        };
    }

    /// <summary>Confronto valore per valore (le matrici sono copie indipendenti).</summary>
    public bool SameAs(EqHistoryState other)
    {
        if (other == null)
        {
            return false;
        }
        if (SlotBActive != other.SlotBActive || AmountA != other.AmountA || AmountB != other.AmountB)
        {
            return false;
        }
        return MatricesEqual(BaseA, other.BaseA)
            && MatricesEqual(BaseB, other.BaseB)
            && MatricesEqual(SlotA, other.SlotA)
            && MatricesEqual(SlotB, other.SlotB);
    }

    private static ushort[,] CloneMatrix(ushort[,] source)
    {
        if (source == null)
        {
            return null;
        }
        return (ushort[,])source.Clone();
    }

    private static bool MatricesEqual(ushort[,] a, ushort[,] b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a == null || b == null || a.GetLength(0) != b.GetLength(0) || a.GetLength(1) != b.GetLength(1))
        {
            return false;
        }
        for (int i = 0; i < a.GetLength(0); i++)
        {
            for (int j = 0; j < a.GetLength(1); j++)
            {
                if (a[i, j] != b[i, j])
                {
                    return false;
                }
            }
        }
        return true;
    }
}

/// <summary>
/// Cronologia Undo/Redo a snapshot (Fase 2, feature 1). Pura, senza UI né
/// hardware: il chiamante cattura lo stato con <see cref="EqHistoryState"/> e
/// lo applica. Lo snapshot viene registrato alla fine di ogni gesto
/// significativo (<see cref="Commit"/>); l'undo risale allo stato precedente,
/// il redo torna avanti. La pila ha capacita' limitata: i stati piu' vecchi
/// vengono scartati.
/// </summary>
public sealed class EqHistory
{
    private readonly int capacity;

    private readonly List<EqHistoryState> undoStack = new List<EqHistoryState>();

    private readonly List<EqHistoryState> redoStack = new List<EqHistoryState>();

    private EqHistoryState committed;

    public EqHistory()
        : this(50)
    {
    }

    public EqHistory(int capacity)
    {
        this.capacity = Math.Max(1, capacity);
    }

    public bool CanUndo
    {
        get
        {
            return undoStack.Count > 0;
        }
    }

    public bool CanRedo
    {
        get
        {
            return redoStack.Count > 0;
        }
    }

    public int UndoCount
    {
        get
        {
            return undoStack.Count;
        }
    }

    public int RedoCount
    {
        get
        {
            return redoStack.Count;
        }
    }

    /// <summary>
    /// Imposta il punto di ripartenza e azzera le pile: usato quando lo stato
    /// arriva dall'esterno (sync del device, nuovo baseline).
    /// </summary>
    public void Reset(EqHistoryState initial)
    {
        undoStack.Clear();
        redoStack.Clear();
        committed = initial?.Clone();
    }

    /// <summary>
    /// Registra lo stato corrente come nuovo punto di ripartenza (fine gesto).
    /// Se lo stato non e' cambiato rispetto all'ultimo registrato non fa nulla;
    /// altrimenti sposta il precedente nello stack undo e svuota il redo.
    /// </summary>
    public void Commit(EqHistoryState current)
    {
        if (current == null)
        {
            return;
        }
        if (committed != null && committed.SameAs(current))
        {
            return;
        }
        if (committed != null)
        {
            Push(undoStack, committed);
            redoStack.Clear();
        }
        committed = current.Clone();
    }

    /// <summary>Ripristina lo stato precedente; restituisce null se non c'e' nulla da annullare.</summary>
    public EqHistoryState Undo(EqHistoryState current)
    {
        if (current != null)
        {
            Commit(current);
        }
        if (undoStack.Count == 0)
        {
            return null;
        }
        EqHistoryState target = undoStack[undoStack.Count - 1];
        undoStack.RemoveAt(undoStack.Count - 1);
        Push(redoStack, committed);
        committed = target.Clone();
        return target;
    }

    /// <summary>Riapplica lo stato successivo; restituisce null se non c'e' nulla da rifare.</summary>
    public EqHistoryState Redo(EqHistoryState current)
    {
        if (current != null)
        {
            Commit(current);
        }
        if (redoStack.Count == 0)
        {
            return null;
        }
        EqHistoryState target = redoStack[redoStack.Count - 1];
        redoStack.RemoveAt(redoStack.Count - 1);
        Push(undoStack, committed);
        committed = target.Clone();
        return target;
    }

    private void Push(List<EqHistoryState> stack, EqHistoryState state)
    {
        if (state == null)
        {
            return;
        }
        stack.Add(state.Clone());
        while (stack.Count > capacity)
        {
            stack.RemoveAt(0);
        }
    }
}
