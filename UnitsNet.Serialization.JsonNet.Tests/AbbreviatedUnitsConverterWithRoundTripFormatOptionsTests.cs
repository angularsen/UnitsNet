// Licensed under MIT No Attribution, see LICENSE file at the root.
// Copyright 2013 Andreas Gullberg Larsen (andreas.larsen84@gmail.com). Maintained at https://github.com/angularsen/UnitsNet.

using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using UnitsNet.Units;
using Xunit;

namespace UnitsNet.Serialization.JsonNet.Tests;

public class AbbreviatedUnitsConverterWithRoundTripFormatOptionsTests : JsonNetSerializationTestsBase
{
    public AbbreviatedUnitsConverterWithRoundTripFormatOptionsTests()
        : base(new AbbreviatedUnitsConverter(
            new QuantityValueFormatOptions(QuantityValueSerializationFormat.RoundTrip, QuantityValueDeserializationFormat.RoundTrip)))
    {
    }

    [Fact]
    public void Serializing_Quantity_WithDecimalNotationAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(4.25m);
        const string expectedJson = """{"Value":4.25,"Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serializing_LargeQuantity_WithHighPrecisionAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(QuantityValue.Parse("12345678901234567890.1234567890123456789", CultureInfo.InvariantCulture));
        const string expectedJson = """{"Value":12345678901234567890.1234567890123456789,"Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serializing_Quantity_WithFractionalFormatAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(1, 3));
        const string expectedJson = """{"Value":"1/3","Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Theory]
    [InlineData(510)]
    [InlineData(511)]
    public void Serialize_VeryLargeDecimalNumber_ReturnsTheExpectedResult(int nbZeros)
    {
        // Arrange: 10000[...]4.2 (written as a decimal, with all its zeros)
        var valueString = $"1{new string(Enumerable.Repeat('0', nbZeros).ToArray())}4.2";
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(42 + BigInteger.Pow(10, nbZeros + 2), 10));
        var expectedJson = $$"""{"Value":{{valueString}},"Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        // Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serialize_VeryPreciseDecimalNumber_ReturnsTheExpectedResult()
    {
        // Arrange: 4.2e-255 (written as a decimal, with all its zeros)
        var valueString = "0." + new string(Enumerable.Repeat('0', 512).ToArray()) + "42";
        var expectedJson = $$"""{"Value":{{valueString}},"Unit":"mg","Type":"Mass"}""";
        var value = Mass.FromMilligrams(QuantityValue.FromPowerOfTen(42, -514));

        // Act
        var result = SerializeObject(value);

        // Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serialize_VeryLargeFractionalNumber_ReturnsTheExpectedResult()
    {
        // Arrange: (1/3)e256 (written as a fraction, with all its zeros)
        var numeratorString = new string(Enumerable.Repeat('0', 255).Prepend('1').ToArray());
        var expectedJson = $$"""{"Value":"{{numeratorString}}/3","Unit":"mg","Type":"Mass"}""";
        var value = Mass.FromMilligrams(QuantityValue.FromPowerOfTen(1, 3, 255));

        // Act
        var result = SerializeObject(value);

        // Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serializing_NaN_WithSymbolAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(QuantityValue.NaN);
        const string expectedJson = """{"Value":"NaN","Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serializing_PositiveInfinity_WithSymbolAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(QuantityValue.PositiveInfinity);
        const string expectedJson = """{"Value":"Infinity","Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serializing_NegativeInfinity_WithSymbolAndAbbreviatedUnit()
    {
        // Arrange
        var value = Mass.FromMilligrams(QuantityValue.NegativeInfinity);
        const string expectedJson = """{"Value":"-Infinity","Unit":"mg","Type":"Mass"}""";

        // Act
        var result = SerializeObject(value);

        //Assert
        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Deserializing_Quantity_FromVeryPreciseValueAndAbbreviatedUnit()
    {
        // Arrange
        const string json = """{"Value":12345678901234567890.1234567890123456789,"Unit":"mg","Type":"Mass"}""";
        var expectedValue = QuantityValue.Parse("12345678901234567890.1234567890123456789", CultureInfo.InvariantCulture);

        // Act
        Mass quantity = DeserializeObject<Mass>(json);

        //Assert
        Assert.Equal(expectedValue, quantity.Value);
        Assert.Equal(MassUnit.Milligram, quantity.Unit);
    }

    [Fact]
    public void Deserializing_Quantity_WithFractionalFormatAndAbbreviatedUnit()
    {
        // Arrange
        const string json = """{"Value":"1/3","Unit":"mg","Type":"Mass"}""";
        var expectedValue = QuantityValue.FromTerms(1, 3);

        // Act
        Mass quantity = DeserializeObject<Mass>(json);

        //Assert
        Assert.Equal(expectedValue, quantity.Value);
        Assert.Equal(MassUnit.Milligram, quantity.Unit);
    }

    [Fact]
    public void Deserializing_NullValue_ThrowsJsonSerializationException()
    {
        const string json = """{"Value":null,"Unit":"mg","Type":"Mass"}""";
        Assert.Throws<JsonSerializationException>(() => DeserializeObject<Mass>(json));
    }

    [Fact]
    public void Deserializing_EmptyValue_ThrowsJsonSerializationException()
    {
        const string json = """{"Value":"","Unit":"mg","Type":"Mass"}""";
        Assert.Throws<FormatException>(() => DeserializeObject<Mass>(json));
    }

    [Fact]
    public void Deserializing_InvalidFractionFormat_ThrowsFormatException()
    {
        const string json = """{"Value":"1/3invalid","Unit":"mg","Type":"Mass"}""";
        Assert.Throws<FormatException>(() => DeserializeObject<Mass>(json));
    }

    [Theory]
    [InlineData(0, """{"Value":0,"Unit":"mg","Type":"Mass"}""")]
    [InlineData(42, """{"Value":42,"Unit":"mg","Type":"Mass"}""")]
    [InlineData(-42, """{"Value":-42,"Unit":"mg","Type":"Mass"}""")]
    public void Serializing_WholeNumber_IncludingZeroAndNegative_RoundTrips(int milligrams, string expectedJson)
    {
        var value = Mass.FromMilligrams(milligrams);

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Theory]
    [InlineData("4.25", """{"Value":4.25,"Unit":"mg","Type":"Mass"}""")]
    [InlineData("-4.25", """{"Value":-4.25,"Unit":"mg","Type":"Mass"}""")]
    [InlineData("0.5", """{"Value":0.5,"Unit":"mg","Type":"Mass"}""")]
    [InlineData("-0.5", """{"Value":-0.5,"Unit":"mg","Type":"Mass"}""")]
    [InlineData("-0.125", """{"Value":-0.125,"Unit":"mg","Type":"Mass"}""")]
    [InlineData("-1.2", """{"Value":-1.2,"Unit":"mg","Type":"Mass"}""")]
    public void Serializing_TerminatingDecimal_PreservesSignAndRoundTrips(string valueText, string expectedJson)
    {
        var value = Mass.FromMilligrams(QuantityValue.Parse(valueText, CultureInfo.InvariantCulture));

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Fact]
    public void Serializing_NegativeHalf_FromTerms_ReturnsNegativeDecimal()
    {
        // Arrange: -1/2 is the regression case where integer division yields a zero quotient
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(-1, 2));
        const string expectedJson = """{"Value":-0.5,"Unit":"mg","Type":"Mass"}""";

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Theory]
    [InlineData(1, 3, """{"Value":"1/3","Unit":"mg","Type":"Mass"}""")]
    [InlineData(-1, 3, """{"Value":"-1/3","Unit":"mg","Type":"Mass"}""")]
    [InlineData(-2, 3, """{"Value":"-2/3","Unit":"mg","Type":"Mass"}""")]
    public void Serializing_NonTerminatingDecimal_PreservesSignAndRoundTrips(int numerator, int denominator, string expectedJson)
    {
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(numerator, denominator));

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Fact]
    public void Serialize_VeryLargeNegativeDecimalNumber_PreservesSignAndRoundTrips()
    {
        // Arrange: large terms take the BigInteger path; magnitude < 1 so the quotient is zero
        var valueString = "-0." + new string(Enumerable.Repeat('0', 512).ToArray()) + "42";
        var expectedJson = $$"""{"Value":{{valueString}},"Unit":"mg","Type":"Mass"}""";
        var value = Mass.FromMilligrams(QuantityValue.FromPowerOfTen(-42, -514));

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Fact]
    public void Serialize_VeryLargeNegativeWholeAndFractionalValue_PreservesSignAndRoundTrips()
    {
        var valueString = "-1" + new string(Enumerable.Repeat('0', 510).ToArray()) + "4.2";
        var expectedJson = $$"""{"Value":{{valueString}},"Unit":"mg","Type":"Mass"}""";
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(-42 - BigInteger.Pow(10, 512), 10));

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
    }

    [Fact]
    public void Serialize_LargeNegativeWholeAndFractionalValue_RoundTrips()
    {
        // Json.NET ReadAsString() on .NET Framework 4.8 throws JsonReaderException for a
        // number with 512 digits before the decimal point, so round-trip a smaller BigInteger.
        var value = Mass.FromMilligrams(QuantityValue.FromTerms(-42 - BigInteger.Pow(10, 308), 10));

        var result = SerializeObject(value);

        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Fact]
    public void Serialize_VeryLargeNegativeFractionalNumber_PreservesSignAndRoundTrips()
    {
        var numeratorString = "-" + new string(Enumerable.Repeat('0', 255).Prepend('1').ToArray());
        var expectedJson = $$"""{"Value":"{{numeratorString}}/3","Unit":"mg","Type":"Mass"}""";
        var value = Mass.FromMilligrams(QuantityValue.FromPowerOfTen(-1, 3, 255));

        var result = SerializeObject(value);

        Assert.Equal(expectedJson, result);
        Assert.Equal(value, DeserializeObject<Mass>(result));
    }

    [Fact]
    public void Deserializing_NegativeDecimalAndFraction_ReturnsTheExpectedValue()
    {
        Mass negativeDecimal = DeserializeObject<Mass>("""{"Value":-4.2,"Unit":"mg","Type":"Mass"}""");
        Mass negativeHalf = DeserializeObject<Mass>("""{"Value":-0.5,"Unit":"mg","Type":"Mass"}""");
        Mass negativeFraction = DeserializeObject<Mass>("""{"Value":"-1/3","Unit":"mg","Type":"Mass"}""");
        Mass zero = DeserializeObject<Mass>("""{"Value":0,"Unit":"mg","Type":"Mass"}""");

        Assert.Equal(QuantityValue.Parse("-4.2", CultureInfo.InvariantCulture), negativeDecimal.Value);
        Assert.Equal(QuantityValue.FromTerms(-1, 2), negativeHalf.Value);
        Assert.Equal(QuantityValue.FromTerms(-1, 3), negativeFraction.Value);
        Assert.Equal(QuantityValue.Zero, zero.Value);
    }
}
