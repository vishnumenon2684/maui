namespace Microsoft.Maui.Controls.BindingSourceGen;

using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;
using static Microsoft.Maui.Controls.BindingSourceGen.UnsafeAccessorsMethodName;


public static class AccessExpressionBuilder
{
	/// <summary>
	/// Extends an expression by accessing the next part of a binding path.
	/// This is used for getter paths (reading values), not for setter assignments.
	/// </summary>
	public static string ExtendExpression(string previousExpression, IPathPart nextPart)
		=> nextPart switch
		{
			Cast { TargetType: var targetType } => $"({previousExpression} as {CastTargetName(targetType)})",
			ConditionalAccess conditionalAccess => ExtendExpression(previousExpression: $"{previousExpression}?", conditionalAccess.Part),
			IndexAccess indexAccess => $"{previousExpression}[{FormatIndexKey(indexAccess.Index)}]",
			MemberAccess { Kind: AccessorKind.Field, IsGetterAccessible: false } memberAccess => $"{CreateUnsafeFieldAccessorMethodName(memberAccess.MemberName)}({previousExpression})",
			MemberAccess { Kind: AccessorKind.Property, IsGetterAccessible: false } memberAccess => $"{CreateUnsafePropertyAccessorGetMethodName(memberAccess.MemberName)}({previousExpression})",
			MemberAccess memberAccess => $"{previousExpression}.{memberAccess.MemberName}",
			_ => throw new NotSupportedException($"Unsupported path part type: {nextPart.GetType()}"),
		};

	private static string FormatIndexKey(object index) => index switch
	{
		int numericIndex => $"{numericIndex}",
		EnumIndex enumIndex => enumIndex.FullyQualifiedEnumValue,
		string stringIndex => $"\"{stringIndex}\"",
		char charIndex => SymbolDisplay.FormatLiteral(charIndex, quote: true),
		long longIndex => $"{longIndex.ToString(CultureInfo.InvariantCulture)}L",
		bool boolIndex => boolIndex ? "true" : "false",
		double doubleIndex when double.IsNaN(doubleIndex) => "double.NaN",
		double.PositiveInfinity => "double.PositiveInfinity",
		double.NegativeInfinity => "double.NegativeInfinity",
		double doubleIndex => $"{doubleIndex.ToString("R", CultureInfo.InvariantCulture)}D",
		_ => throw new NotSupportedException($"Unsupported index type: {index.GetType()}"),
	};

	private static string CastTargetName(TypeDescription targetType)
		=> targetType.IsValueType ? $"{targetType.GlobalName}?" : targetType.GlobalName;
}
