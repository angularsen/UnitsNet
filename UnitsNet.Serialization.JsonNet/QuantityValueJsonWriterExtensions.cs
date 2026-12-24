// Licensed under MIT No Attribution, see LICENSE file at the root.
// Copyright 2013 Andreas Gullberg Larsen (andreas.larsen84@gmail.com). Maintained at https://github.com/angularsen/UnitsNet.

using System;
using System.Globalization;
using System.Numerics;
using Newtonsoft.Json;
#if NETSTANDARD2_0
using System.Text;
#endif

namespace UnitsNet.Serialization.JsonNet;

internal static class QuantityValueJsonWriterExtensions
{
    public static void WriteValue(this JsonWriter writer, QuantityValue value, JsonSerializer serializer, QuantityValueSerializationFormat format)
    {
        switch (format)
        {
            case QuantityValueSerializationFormat.DoublePrecision:
                writer.WriteValueWithDoublePrecision(value);
                break;
            case QuantityValueSerializationFormat.DecimalPrecision:
                writer.WriteValueWithDecimalPrecision(value);
                break;
            case QuantityValueSerializationFormat.RoundTrip:
                writer.WriteValueRoundTrip(value);
                break;
            case QuantityValueSerializationFormat.Custom:
            default:
                serializer.Serialize(writer, value);
                break;
        }
    }

    public static void WriteValueWithDoublePrecision(this JsonWriter writer, QuantityValue value)
    {
        writer.WriteRawValue(value.ToString("G17", CultureInfo.InvariantCulture));
    }

    public static void WriteValueWithDecimalPrecision(this JsonWriter writer, QuantityValue value)
    {
        writer.WriteRawValue(value.ToString("G29", CultureInfo.InvariantCulture));
    }

    public static void WriteValueRoundTrip(this JsonWriter writer, QuantityValue value)
    {
        (BigInteger numerator, BigInteger denominator) = QuantityValue.Reduce(value);
        // TODO see about using exponential notation
        if (denominator <= long.MaxValue / 10)
        {
            if (numerator <= long.MaxValue && numerator >= long.MinValue)
            {
                WriteSmallTerms(writer, (long)numerator, (long)denominator);
                return;
            }

            if (denominator.IsOne)
            {
                writer.WriteValue(numerator);
                return;
            }
        }

        if (!QuantityValue.HasNonDecimalFactors(denominator))
        {
            // failed to format the value as a decimal number
            writer.WriteValue($"{numerator}/{denominator}");
            return;
        }

        // decimal number
        var quotient = BigInteger.DivRem(numerator, denominator, out BigInteger remainder);
        // Integer division truncates toward zero, so a negative value with magnitude < 1 has a zero quotient.
        // Preserve the sign explicitly; taking the absolute remainder would otherwise drop it.
        var writeNegativeSign = numerator.Sign < 0 && quotient.IsZero;

#if NET
            var bufferSize = 512;
            Span<char> charBuffer = stackalloc char[bufferSize];
            var charsWritten = 0;
            if (writeNegativeSign)
            {
                charBuffer[charsWritten++] = '-';
            }

            int quotientCharsWritten;
            while (!quotient.TryFormat(charBuffer[charsWritten..], out quotientCharsWritten))
            {
                bufferSize *= 4;
                charBuffer = new char[bufferSize];
                charsWritten = 0;
                if (writeNegativeSign)
                {
                    charBuffer[charsWritten++] = '-';
                }
            }

            charsWritten += quotientCharsWritten;

            if (charsWritten + 2 > bufferSize)
            {
                bufferSize *= 2;
                var extendedBuffer = new char[bufferSize * 2];
                charBuffer.CopyTo(extendedBuffer);
                charBuffer = extendedBuffer;
            }

            BigInteger ten = 10;
            charBuffer[charsWritten++] = '.';
            remainder = BigInteger.Abs(remainder);
            do
            {
                var digit = (int)BigInteger.DivRem(remainder * ten, denominator, out remainder);
                if (charsWritten == bufferSize)
                {
                    // extend the buffer
                    bufferSize *= 2;
                    var extendedBuffer = new char[bufferSize * 2];
                    charBuffer.CopyTo(extendedBuffer);
                    charBuffer = extendedBuffer;
                }

                charBuffer[charsWritten++] = (char)('0' + digit);
            } while (!remainder.IsZero);

            writer.WriteRawValue(new string(charBuffer[..charsWritten]));
#else
        // decimal number
        StringBuilder sb = new StringBuilder();
        if (writeNegativeSign)
        {
            sb.Append('-');
        }

        sb.Append(quotient.ToString()).Append('.');
        BigInteger ten = 10;
        remainder = BigInteger.Abs(remainder);
        do
        {
            var digit = (int)BigInteger.DivRem(remainder * ten, denominator, out remainder);
            sb.Append((char)('0' + digit));
        } while (!remainder.IsZero);

        writer.WriteRawValue(sb.ToString());
#endif

        static void WriteSmallTerms(JsonWriter writer, long numerator, long denominator)
        {
            switch (denominator)
            {
                case 0:
                    // NaN or Infinity
                    switch (numerator)
                    {
                        case > 0:
                            writer.WriteValue(NumberFormatInfo.InvariantInfo.PositiveInfinitySymbol);
                            return;
                        case < 0:
                            writer.WriteValue(NumberFormatInfo.InvariantInfo.NegativeInfinitySymbol);
                            return;
                        default:
                            writer.WriteValue(NumberFormatInfo.InvariantInfo.NaNSymbol);
                            return;
                    }
                case 1:
                    writer.WriteValue(numerator);
                    return;
            }

            var quotient = Math.DivRem(numerator, denominator, out var remainder);
            // Integer division truncates toward zero, so a negative value with magnitude < 1 has a zero quotient.
            // Preserve the sign explicitly; taking the absolute remainder would otherwise drop it.
            var writeNegativeSign = numerator < 0 && quotient == 0;

            // decimal number
            const int bufferSize = 45;
            var charsWritten = 0;
#if NET
                Span<char> charBuffer = stackalloc char[bufferSize];
                if (writeNegativeSign)
                {
                    charBuffer[charsWritten++] = '-';
                }

                quotient.TryFormat(charBuffer[charsWritten..], out var quotientCharsWritten);
                charsWritten += quotientCharsWritten;
#else
            var charBuffer = new char[bufferSize];
            if (writeNegativeSign)
            {
                charBuffer[charsWritten++] = '-';
            }

            var quotientString = quotient.ToString();
            quotientString.CopyTo(0, charBuffer, charsWritten, quotientString.Length);
            charsWritten += quotientString.Length;
#endif
            charBuffer[charsWritten++] = '.';
            remainder = Math.Abs(remainder);
            do
            {
                var digit = Math.DivRem(remainder * 10, denominator, out remainder);

                charBuffer[charsWritten++] = (char)(digit + '0');
                if (remainder == 0)
                {
#if NET
                        writer.WriteRawValue(new string(charBuffer[..charsWritten]));
#else
                    writer.WriteRawValue(new string(charBuffer, 0, charsWritten));
#endif
                    return;
                }
            } while (charsWritten < bufferSize);

            // failed to format the value as a decimal number
            writer.WriteValue($"{numerator}/{denominator}");
        }
    }
}
