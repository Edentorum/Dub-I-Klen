using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.ViewModels;

namespace DubIKlen.Views;

public partial class PatientEditWindow : Window
{
    private readonly PatientEditViewModel _vm;
    private bool _masking;

    public int? SavedPatientId { get; private set; }

    public PatientEditWindow(PatientService service, Patient? existing)
    {
        InitializeComponent();
        _vm = new PatientEditViewModel(existing, service);
        DataContext = _vm;
        Loaded += (_, _) => LastNameBox.Focus();
    }

    private static string NormalizePersonalNumber(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;

        var letters = new StringBuilder();
        var digits = new StringBuilder();

        foreach (var raw in input)
        {
            var ch = char.ToUpperInvariant(raw);

            if (letters.Length < 2 && (ch >= 'А' && ch <= 'Я' || ch == 'Ё'))
            {
                letters.Append(ch);
                continue;
            }

            if (letters.Length == 2 && ch >= '0' && ch <= '9')
            {
                digits.Append(ch);
                if (digits.Length == 6) break;
            }
        }

        var result = letters.ToString();
        if (letters.Length == 2) result += "-" + digits;
        return result;
    }

    private void ApplyMask(TextBox tb, string value)
    {
        _masking = true;
        try
        {
            tb.Text = value;
            tb.CaretIndex = value.Length;
            tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }
        finally
        {
            _masking = false;
        }
    }

    private void PersonalNumberBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb) return;
        e.Handled = true;
        if (_masking) return;

        var text = tb.Text ?? string.Empty;
        var caret = Math.Clamp(tb.CaretIndex, 0, text.Length);

        if (tb.SelectionLength > 0)
        {
            text = text.Remove(tb.SelectionStart, tb.SelectionLength);
            caret = Math.Clamp(tb.SelectionStart, 0, text.Length);
        }

        var candidate = text.Insert(caret, e.Text);
        ApplyMask(tb, NormalizePersonalNumber(candidate));
    }

    private void PersonalNumberBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox tb) return;
        e.CancelCommand();
        if (!e.DataObject.GetDataPresent(DataFormats.Text)) return;

        var pasted = e.DataObject.GetData(DataFormats.Text) as string;
        if (string.IsNullOrEmpty(pasted)) return;

        var text = tb.Text ?? string.Empty;
        var caret = Math.Clamp(tb.CaretIndex, 0, text.Length);

        if (tb.SelectionLength > 0)
        {
            text = text.Remove(tb.SelectionStart, tb.SelectionLength);
            caret = Math.Clamp(tb.SelectionStart, 0, text.Length);
        }

        var candidate = text.Insert(caret, pasted);
        ApplyMask(tb, NormalizePersonalNumber(candidate));
    }

    private void PersonalNumberBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_masking || sender is not TextBox tb) return;
        var normalized = NormalizePersonalNumber(tb.Text);
        if (normalized != tb.Text) ApplyMask(tb, normalized);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.TrySave(out _)) return;
        SavedPatientId = _vm.SavedPatient?.Id;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
