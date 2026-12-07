using EQControl;
using Xunit;

namespace HidaEQ.UnitTests;

/// <summary>
/// Cronologia Undo/Redo a snapshot (Fase 2, feature 1). Logica pura:
/// nessun hardware, nessun protocollo, nessuna UI.
/// </summary>
public class EqHistoryTests
{
    private static EqHistoryState State(int fill, int amount = 100, bool slotB = false)
    {
        ushort[,] baseA = Matrix(fill);
        ushort[,] baseB = Matrix(fill);
        ushort[,] slotA = Matrix(fill);
        ushort[,] slotBMatrix = Matrix(fill);

        return new EqHistoryState
        {
            BaseA = baseA,
            BaseB = baseB,
            SlotA = slotA,
            SlotB = slotBMatrix,
            AmountA = amount,
            AmountB = 100,
            SlotBActive = slotB,
        };
    }

    private static ushort[,] Matrix(int fill)
    {
        ushort[,] matrix = new ushort[EqHistoryState.Channels, EqHistoryState.Bands];
        for (int ch = 0; ch < EqHistoryState.Channels; ch++)
        {
            for (int band = 0; band < EqHistoryState.Bands; band++)
            {
                matrix[ch, band] = (ushort)fill;
            }
        }

        return matrix;
    }

    [Fact]
    public void Commit_WithoutChangeDoesNotGrowUndo()
    {
        EqHistory history = new EqHistory();
        history.Reset(State(60));

        history.Commit(State(60));
        history.Commit(State(60));

        Assert.Equal(0, history.UndoCount);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Commit_StoresPreviousStateAndClearsRedo()
    {
        EqHistory history = new EqHistory();
        history.Reset(State(60));

        history.Commit(State(80));
        Assert.True(history.CanUndo);
        Assert.Equal(1, history.UndoCount);

        EqHistoryState undone = history.Undo(State(80));
        Assert.NotNull(undone);
        Assert.Equal(60, undone.BaseA[0, 0]);
        Assert.True(history.CanRedo);

        history.Commit(State(100));
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void UndoRedo_RoundTripRestoresAmountAndSlot()
    {
        EqHistory history = new EqHistory();
        history.Reset(State(60));

        history.Commit(State(90, amount: 150, slotB: true));

        EqHistoryState undone = history.Undo(State(90, amount: 150, slotB: true));
        Assert.NotNull(undone);
        Assert.Equal(100, undone.AmountA);
        Assert.False(undone.SlotBActive);

        EqHistoryState redone = history.Redo(undone);
        Assert.NotNull(redone);
        Assert.Equal(150, redone.AmountA);
        Assert.True(redone.SlotBActive);
        Assert.Equal(90, redone.SlotB[3, 30]);
    }

    [Fact]
    public void Undo_WithoutHistoryReturnsNull()
    {
        EqHistory history = new EqHistory();
        history.Reset(State(60));

        Assert.Null(history.Undo(State(60)));
        Assert.Null(history.Redo(State(60)));
    }

    [Fact]
    public void History_DropsOldestStateBeyondCapacity()
    {
        EqHistory history = new EqHistory(3);
        history.Reset(State(0));

        for (int i = 1; i <= 5; i++)
        {
            history.Commit(State(i * 10));
        }

        Assert.Equal(3, history.UndoCount);

        EqHistoryState state = State(50);
        for (int i = 0; i < 3; i++)
        {
            state = history.Undo(state);
            Assert.NotNull(state);
        }

        Assert.Null(history.Undo(state));
        Assert.Equal(20, state.BaseA[0, 0]);
    }

    [Fact]
    public void Snapshot_IsIndependentFromCallerMutations()
    {
        EqHistory history = new EqHistory();
        EqHistoryState first = State(60);
        history.Reset(first);

        first.BaseA[0, 0] = 111;
        history.Commit(State(70));

        EqHistoryState undone = history.Undo(State(70));
        Assert.Equal(60, undone.BaseA[0, 0]);
    }
}
