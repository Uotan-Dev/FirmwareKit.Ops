using System.Runtime.CompilerServices;

namespace FirmwareKit.Ops.Helpers;

/// <summary>
/// <para>提供统一的参数验证方法，用于在方法入口处验证参数的有效性。</para>
/// Provides unified parameter validation methods for validating argument validity at method entry points.
/// </summary>
internal static class Guard
{
    /// <summary>
    /// <para>如果指定的参数为 null，则抛出 <see cref="ArgumentNullException"/>。</para>
    /// Throws an <see cref="ArgumentNullException"/> if the specified argument is null.
    /// </summary>
    /// <param name="argument">
    /// <para>要验证的参数。</para>
    /// The argument to validate.
    /// </param>
    /// <param name="paramName">
    /// <para>参数名称。</para>
    /// The parameter name.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <para><paramref name="argument"/> 为 null。</para>
    /// <paramref name="argument"/> is null.
    /// </exception>
    public static void ThrowIfNull(object? argument, string? paramName = null)
    {
        if (argument is null)
            throw new ArgumentNullException(paramName);
    }

    /// <summary>
    /// <para>如果指定的字符串参数为 null、空或仅包含空白字符，则抛出 <see cref="ArgumentException"/>。</para>
    /// Throws an <see cref="ArgumentException"/> if the specified string argument is null, empty, or consists only of white-space characters.
    /// </summary>
    /// <param name="argument">
    /// <para>要验证的字符串参数。</para>
    /// The string argument to validate.
    /// </param>
    /// <param name="paramName">
    /// <para>参数名称。</para>
    /// The parameter name.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <para><paramref name="argument"/> 为 null、空或仅包含空白字符。</para>
    /// <paramref name="argument"/> is null, empty, or consists only of white-space characters.
    /// </exception>
    public static void ThrowIfNullOrWhiteSpace(string? argument, string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(argument))
            throw new ArgumentException("The value cannot be null, empty, or consist only of white-space characters.", paramName);
    }

    /// <summary>
    /// <para>如果指定的值为负数，则抛出 <see cref="ArgumentOutOfRangeException"/>。</para>
    /// Throws an <see cref="ArgumentOutOfRangeException"/> if the specified value is negative.
    /// </summary>
    /// <param name="value">
    /// <para>要验证的值。</para>
    /// The value to validate.
    /// </param>
    /// <param name="paramName">
    /// <para>参数名称。</para>
    /// The parameter name.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para><paramref name="value"/> 为负数。</para>
    /// <paramref name="value"/> is negative.
    /// </exception>
    public static void ThrowIfNegative(long value, string? paramName = null)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(paramName, value, "The value cannot be negative.");
    }

    /// <summary>
    /// <para>如果指定的值不在指定范围内，则抛出 <see cref="ArgumentOutOfRangeException"/>。</para>
    /// Throws an <see cref="ArgumentOutOfRangeException"/> if the specified value is outside the specified range.
    /// </summary>
    /// <param name="value">
    /// <para>要验证的值。</para>
    /// The value to validate.
    /// </param>
    /// <param name="min">
    /// <para>允许的最小值（包含）。</para>
    /// The minimum allowed value (inclusive).
    /// </param>
    /// <param name="max">
    /// <para>允许的最大值（包含）。</para>
    /// The maximum allowed value (inclusive).
    /// </param>
    /// <param name="paramName">
    /// <para>参数名称。</para>
    /// The parameter name.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <para><paramref name="value"/> 不在 <paramref name="min"/> 和 <paramref name="max"/> 范围内。</para>
    /// <paramref name="value"/> is not within the range of <paramref name="min"/> and <paramref name="max"/>.
    /// </exception>
    public static void ThrowIfOutOfRange(long value, long min, long max, string? paramName = null)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(paramName, value, $"The value must be between {min} and {max}.");
    }
}
