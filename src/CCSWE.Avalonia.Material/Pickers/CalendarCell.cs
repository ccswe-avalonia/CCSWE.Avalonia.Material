using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// A cell of <see cref="MaterialCalendar"/>: a day, a year, or a docked menu item. Carries its value and the
/// <c>:selected</c> and <c>:today</c> states the cell themes key on (<c>Controls/CalendarCells.axaml</c>).
/// </summary>
[PseudoClasses(SelectedPseudoClass, TodayPseudoClass)]
internal abstract class CalendarCell : Button
{
    public const string SelectedPseudoClass = ":selected";
    public const string TodayPseudoClass = ":today";

    public bool IsSelected { get; private set; }

    public bool IsToday { get; private set; }

    /// <summary>The cell's value: a day number in the month's grid, a year, or a month.</summary>
    public int Value { get; set; }

    protected override AutomationPeer OnCreateAutomationPeer() => new CalendarCellAutomationPeer(this);

    public void SetState(bool isSelected, bool isToday)
    {
        IsSelected = isSelected;
        IsToday = isToday;
        PseudoClasses.Set(SelectedPseudoClass, isSelected);
        PseudoClasses.Set(TodayPseudoClass, isToday);
    }

    private sealed class CalendarCellAutomationPeer(CalendarCell owner) : ButtonAutomationPeer(owner), ISelectionItemProvider
    {
        public bool IsSelected => ((CalendarCell)Owner).IsSelected;

        public ISelectionProvider? SelectionContainer => null;

        public void AddToSelection() => Select();

        public void RemoveFromSelection()
        {
        }

        public void Select()
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            ((CalendarCell)Owner).OnClick();
        }
    }
}
