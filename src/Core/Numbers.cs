using System.Globalization;

namespace CustomizeItRevisited.Core
{
    public static class Numbers
    {
        private const NumberStyles Style =
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint |
            NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

        public static bool TryParse(string text, out decimal value)
        {
            value = 0m;
            if (text == null)
                return false;

            string trimmed = text.Trim();
            if (trimmed.Length == 0)
                return false;

            decimal parsed;
            if (!decimal.TryParse(trimmed, Style, CultureInfo.InvariantCulture, out parsed))
                return false;

            value = parsed;
            return true;
        }
    }
}
