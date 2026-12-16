// Undo (#553) of a finished job: its results to the Recycle Bin / Trash. Shared by the Home card and the toast.

using Squeezy.Core.History;
using Squeezy.Core.Platform;
using Squeezy.Core.Settings;

namespace Squeezy.App.Services;

public static class HistoryUndo
{
    /// <summary>
    /// Undo is offered while the results not moved yet are all as the job left them, so a file changed since is never
    /// moved; after an Undo that stopped half-way, for the ones it didn't get to.
    /// </summary>
    public static bool CanUndo(HistoryEntry entry) =>
        !entry.Undone && entry.Undoable.Where(o => !o.Trashed).ToList() is { Count: > 0 } left && left.All(o => o.Unchanged());

    /// <summary>
    /// Moves the job's results to the Recycle Bin / Trash, off the UI thread (Windows' Recycle Bin takes a moment per
    /// file). Every result is checked first, so a changed one stops it with nothing moved. Each result moved is saved as
    /// such, so an Undo the Trash stops half-way can be tried again for the rest. Returns the result that stopped it and
    /// why, or null when all of them moved.
    /// </summary>
    public static async Task<(HistoryOutput Output, TrashRefusal Refusal)?> UndoAsync(HistoryEntry entry,
        IPlatformServices platform, UserDataStore store)
    {
        var left = entry.Undoable.Where(o => !o.Trashed).ToList();
        if (left.FirstOrDefault(o => !o.Unchanged()) is { } changed)
            return (changed, new TrashRefusal("trash.changed"));
        var refused = await Task.Run(() =>
        {
            foreach (var output in left)
            {
                if (platform.MoveToTrash(output.Path) is { } refusal)
                    return (output, refusal);
                output.Trashed = true;
            }
            return default((HistoryOutput, TrashRefusal)?);
        });
        if (refused is { } stop)
        {
            store.SaveHistory(notify: false); // the moved ones stay moved; the card says why it stopped
            return stop;
        }
        entry.Undone = true;
        store.SaveHistory();
        return null;
    }
}
