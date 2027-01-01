using System.Globalization;
using System.Threading;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class NumbersTests
    {
        private static T WithCulture<T>(string culture, System.Func<T> action)
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            var previousUi = Thread.CurrentThread.CurrentUICulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                Thread.CurrentThread.CurrentUICulture = new CultureInfo(culture);
                return action();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
                Thread.CurrentThread.CurrentUICulture = previousUi;
            }
        }

        [Theory]
        [InlineData("42", "42")]
        [InlineData(" 42 ", "42")]
        [InlineData("-3", "-3")]
        [InlineData("+3", "3")]
        [InlineData("12.5", "12.5")]
        [InlineData("0.1", "0.1")]
        [InlineData("50000", "50000")]
        public void Parses_plain_numbers(string text, string expected)
        {
            decimal value;
            Assert.True(Numbers.TryParse(text, out value));
            Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
        }

        [Theory]
        [InlineData("de-DE")]
        [InlineData("th-TH")]
        public void Parsing_ignores_the_system_language(string culture)
        {
            WithCulture(culture, () =>
            {
                decimal value;
                Assert.True(Numbers.TryParse("12.5", out value));
                Assert.Equal(12.5m, value);
                Assert.True(Numbers.TryParse("12.5", out value));
                Assert.Equal("12.5", value.ToString("0.############################", CultureInfo.InvariantCulture));
                return 0;
            });
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("abc")]
        [InlineData("12,5")]
        [InlineData("1,000")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("-Infinity")]
        [InlineData("∞")]
        [InlineData("1e5")]
        [InlineData("1234567890123456789012345678901234567890")]
        [InlineData("79228162514264337593543950336")]
        public void Refuses_damaged_numbers(string text)
        {
            decimal value;
            Assert.False(Numbers.TryParse(text, out value));
        }

        [Fact]
        public void Formatting_is_invariant()
        {
            WithCulture("de-DE", () =>
            {
                var radius = Catalog.Find("m_fireDepartmentRadius");
                Assert.Equal("12.5", radius.Format(12.5m));
                Assert.Equal("50000", radius.Format(50000m));
                var whole = Catalog.Find("m_rooms");
                Assert.Equal("150", whole.Format(150m));
                return 0;
            });
        }

        [Fact]
        public void Whole_values_refuse_fractions()
        {
            var rooms = Catalog.Find("m_rooms");
            decimal value;
            ParseError error;
            Assert.False(rooms.TryParse("12.5", out value, out error));
            Assert.Equal(ParseError.NotWhole, error);
            Assert.True(rooms.TryParse("12", out value, out error));
            Assert.Equal(12m, value);
        }

        [Fact]
        public void Out_of_range_values_are_refused_with_the_definition()
        {
            var radius = Catalog.Find("m_fireDepartmentRadius");
            decimal value;
            ParseError error;
            Assert.False(radius.TryParse("50000.1", out value, out error));
            Assert.Equal(ParseError.OutOfRange, error);
            Assert.False(radius.TryParse("-0.1", out value, out error));
            Assert.Equal(ParseError.OutOfRange, error);
            Assert.True(radius.TryParse("50000", out value, out error));
            Assert.Equal(50000m, value);
            Assert.Equal(0m, radius.Min);
            Assert.Equal(50000m, radius.Max);
        }

        [Fact]
        public void Yes_no_values_parse_and_format()
        {
            var groundWater = Catalog.Find("m_useGroundWater");
            decimal value;
            ParseError error;
            Assert.True(groundWater.TryParse("true", out value, out error));
            Assert.Equal(1m, value);
            Assert.True(groundWater.TryParse("False", out value, out error));
            Assert.Equal(0m, value);
            Assert.True(groundWater.TryParse("1", out value, out error));
            Assert.Equal(1m, value);
            Assert.False(groundWater.TryParse("maybe", out value, out error));
            Assert.Equal(ParseError.InvalidBoolean, error);
            Assert.Equal("true", groundWater.Format(1m));
            Assert.Equal("false", groundWater.Format(0m));
        }
    }
}
