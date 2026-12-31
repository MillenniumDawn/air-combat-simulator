using System.Globalization;

namespace AirCombatUI
{
    internal static class Validator
    {
        internal static int Count(TextBox field)
        {
            if (int.TryParse(field.Text, out var count) && count > 0) return count;
            throw Invalid(field, "enter a positive whole number.");
        }

        internal static double Stat(TextBox field, bool allowZero = false)
        {
            var value = Number(field);
            if (value > 0 || (allowZero && value == 0)) return value;
            throw Invalid(field, allowZero ? "enter zero or more." : "enter a number greater than zero.");
        }

        internal static double Factor(TextBox field)
        {
            var value = Number(field);
            if (value is >= 0 and <= 1) return value;
            throw Invalid(field, "enter a fraction from 0 to 1.");
        }

        private static double Number(TextBox field)
        {
            if (double.TryParse(field.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
                && double.IsFinite(value)) return value;
            throw Invalid(field, $"enter a number like {0.5.ToString(CultureInfo.CurrentCulture)}.");
        }

        private static FormatException Invalid(TextBox field, string message)
        {
            field.Focus();
            field.SelectAll();
            return new FormatException($"{field.AccessibleName}: {message}");
        }
    }
}
