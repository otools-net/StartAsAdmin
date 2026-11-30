namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>A list item dropped at a new position (drag and drop reorder).</summary>
/// <param name="Item">The item that was dragged.</param>
/// <param name="NewIndex">Its index in the list after the move.</param>
public sealed record ItemMove(object Item, int NewIndex);
