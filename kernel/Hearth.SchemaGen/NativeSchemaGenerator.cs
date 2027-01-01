using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Hearth.SchemaGen;

/// <summary>
/// Emits a native component's schema from its definition. A class marked <c>NativeComponent</c> holds
/// the component's fields, events and actions as constants, each carrying what the schema says of it
/// in an attribute; the generator reads it as the kernel compiles and emits one JSON text per minor
/// version, in the form the schema files are kept in, and the field names as constants beside the ids.
/// An id is written once, in its constant, and the attribute takes it from there.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class NativeSchemaGenerator : IIncrementalGenerator
{
    private const string ComponentAttribute = "Hearth.Kernel.Native.NativeComponentAttribute";

    private static readonly DiagnosticDescriptor NotAConstant = new(
        "HEARTH001", "A native schema's definition holds a constant", "A native component's ids and names are constants and this is not one", "Hearth.Schema", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor MisnamedMember = new(
        "HEARTH002", "A native field's constant ends in Field", "The constant for the field \"{0}\" is named \"{1}\" and its name constant is derived from it so it must end in Field", "Hearth.Schema", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var definitions = context.SyntaxProvider.ForAttributeWithMetadataName(
            ComponentAttribute,
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, _) => Read((ClassDeclarationSyntax)ctx.TargetNode, ctx.SemanticModel))
            .Where(static d => d is not null)
            .Select(static (d, _) => d!);

        context.RegisterSourceOutput(definitions.Collect(), static (production, list) => Emit(production, list));
    }

    // ------------------------------------------------------------------ the definition as read

    private sealed class Field
    {
        public string Member = string.Empty;

        public int Id;

        public string Name = string.Empty;

        public string Type = string.Empty;

        public string? Default;

        public string Replication = string.Empty;

        public string? Unit;

        public string? Hint;

        public int Since;

        public (string Kind, string Cardinality, string OnRemoved)? Relation;
    }

    private sealed class Port
    {
        public int Id;

        public string Name = string.Empty;

        public string[] Parameters = [];
    }

    private sealed class Definition
    {
        public string ClassName = string.Empty;

        public string Namespace = string.Empty;

        public string Modifiers = string.Empty;

        public string Name = string.Empty;

        public int Major = 1;

        public string Description = string.Empty;

        public string[] Implements = [];

        public string[] Affordances = [];

        public List<(int Minor, string Description)> Versions = [];

        public List<Field> Fields = [];

        public List<Port> Events = [];

        public List<Port> Actions = [];

        public List<Diagnostic> Problems = [];
    }

    private sealed class Reader(SemanticModel model, Definition definition)
    {
        public string? Text(ExpressionSyntax expression)
        {
            var constant = model.GetConstantValue(expression);
            if (!constant.HasValue || constant.Value is not { } held)
            {
                definition.Problems.Add(Diagnostic.Create(NotAConstant, expression.GetLocation()));
                return null;
            }

            return held as string ?? Convert.ToString(constant.Value, CultureInfo.InvariantCulture);
        }

        public string[] Texts(ExpressionSyntax expression) =>
            expression switch
            {
                ImplicitArrayCreationExpressionSyntax array => array.Initializer.Expressions.Select(Text).OfType<string>().ToArray(),
                CollectionExpressionSyntax collection => collection.Elements.Select(static e => AsExpression(e)).OfType<ExpressionSyntax>().Select(Text).OfType<string>().ToArray(),
                ArrayCreationExpressionSyntax created => created.Initializer?.Expressions.Select(Text).OfType<string>().ToArray() ?? [],
                _ => [],
            };

        public int Number(ExpressionSyntax expression)
        {
            var constant = model.GetConstantValue(expression);
            if (!constant.HasValue || constant.Value is not { } held)
            {
                definition.Problems.Add(Diagnostic.Create(NotAConstant, expression.GetLocation()));
                return 0;
            }

            return Convert.ToInt32(held, CultureInfo.InvariantCulture);
        }

        /// <summary>An enum member written in an attribute, as the schema's text: its name with its first letter lower-cased.</summary>
        public string Member(ExpressionSyntax expression)
        {
            var constant = model.GetConstantValue(expression);
            if (!constant.HasValue || constant.Value is null)
            {
                definition.Problems.Add(Diagnostic.Create(NotAConstant, expression.GetLocation()));
                return string.Empty;
            }

            var held = constant.Value;
            var name = held.ToString()!;
            if (model.GetTypeInfo(expression).Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumerated)
            {
                var value = Convert.ToInt64(held, CultureInfo.InvariantCulture);
                name = enumerated.GetMembers().OfType<IFieldSymbol>()
                    .FirstOrDefault(f => f.HasConstantValue && f.ConstantValue is not null && Convert.ToInt64(f.ConstantValue, CultureInfo.InvariantCulture) == value)?.Name ?? name;
            }

            return name.Length > 1 ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name.ToLowerInvariant();
        }

        public Port ReadPort(AttributeSyntax attribute)
        {
            var arguments = attribute.ArgumentList!.Arguments;
            return new Port
            {
                Id = Number(arguments[0].Expression),
                Name = Text(arguments[1].Expression) ?? string.Empty,
                // The parameters are the positional arguments after the name, each "name: type".
                Parameters = arguments.Skip(2).Select(static a => a.Expression).Select(Text).OfType<string>().ToArray(),
            };
        }

        public IEnumerable<(string Key, ExpressionSyntax Value)> Named(AttributeSyntax attribute, params string[] wanted) =>
            attribute.ArgumentList!.Arguments
                .Where(static a => a.NameEquals is not null)
                .Select(static a => (Key: a.NameEquals!.Name.Identifier.Text.ToLowerInvariant(), Value: a.Expression))
                .Where(pair => wanted.Contains(pair.Key));
    }

    private static Definition? Read(ClassDeclarationSyntax declaration, SemanticModel model)
    {
        var definition = new Definition
        {
            ClassName = declaration.Identifier.Text,
            Namespace = declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().LastOrDefault()?.Name.ToString() ?? string.Empty,
            Modifiers = string.Join(" ", declaration.Modifiers.Where(static m => m.IsKind(SyntaxKind.PartialKeyword) is false && m.IsKind(SyntaxKind.UnsafeKeyword) is false).Select(static m => m.Text)),
        };
        var reader = new Reader(model, definition);

        foreach (var attribute in declaration.AttributeLists.SelectMany(static list => list.Attributes))
        {
            switch (Kind(attribute))
            {
                case "NativeComponent":
                    definition.Name = reader.Text(attribute.ArgumentList!.Arguments[0].Expression) ?? string.Empty;
                    foreach (var (key, value) in reader.Named(attribute, "major", "description", "implements", "affordances"))
                    {
                        switch (key)
                        {
                            case "major":
                                definition.Major = reader.Number(value);
                                break;
                            case "description":
                                definition.Description = reader.Text(value) ?? string.Empty;
                                break;
                            case "implements":
                                definition.Implements = reader.Texts(value);
                                break;
                            case "affordances":
                                definition.Affordances = reader.Texts(value);
                                break;
                        }
                    }

                    break;
                case "NativeVersion":
                    var arguments = attribute.ArgumentList!.Arguments;
                    definition.Versions.Add((reader.Number(arguments[0].Expression), reader.Text(arguments[1].Expression) ?? string.Empty));
                    break;
            }
        }

        foreach (var member in declaration.Members.OfType<FieldDeclarationSyntax>())
        {
            var attributes = member.AttributeLists.SelectMany(static list => list.Attributes).ToArray();
            var fieldAttribute = attributes.FirstOrDefault(static a => Kind(a) == "NativeField");
            if (fieldAttribute is not null)
            {
                var arguments = fieldAttribute.ArgumentList!.Arguments;
                var field = new Field
                {
                    Id = reader.Number(arguments[0].Expression),
                    Name = reader.Text(arguments[1].Expression) ?? string.Empty,
                    Type = reader.Text(arguments[2].Expression) ?? string.Empty,
                    Member = member.Declaration.Variables[0].Identifier.Text,
                };
                foreach (var (key, value) in reader.Named(fieldAttribute, "default", "replication", "unit", "hint", "since"))
                {
                    switch (key)
                    {
                        case "default":
                            field.Default = reader.Text(value);
                            break;
                        case "replication":
                            field.Replication = reader.Member(value);
                            break;
                        case "unit":
                            field.Unit = reader.Text(value);
                            break;
                        case "hint":
                            field.Hint = reader.Text(value);
                            break;
                        case "since":
                            field.Since = reader.Number(value);
                            break;
                    }
                }

                var relation = attributes.FirstOrDefault(static a => Kind(a) == "NativeRelation");
                if (relation is not null)
                {
                    var r = relation.ArgumentList!.Arguments;
                    field.Relation = (reader.Member(r[0].Expression), reader.Member(r[1].Expression), reader.Member(r[2].Expression));
                }

                if (!field.Member.EndsWith("Field", StringComparison.Ordinal))
                {
                    definition.Problems.Add(Diagnostic.Create(MisnamedMember, member.GetLocation(), field.Name, field.Member));
                }

                definition.Fields.Add(field);
            }

            foreach (var attribute in attributes)
            {
                switch (Kind(attribute))
                {
                    case "NativeEvent":
                        definition.Events.Add(reader.ReadPort(attribute));
                        break;
                    case "NativeAction":
                        definition.Actions.Add(reader.ReadPort(attribute));
                        break;
                }
            }
        }

        // A minor's schema holds every field that had arrived by then, and the minors are listed in order.
        definition.Versions.Sort(static (a, b) => a.Minor.CompareTo(b.Minor));
        if (definition.Versions.Count == 0)
        {
            definition.Versions.Add((0, definition.Description));
        }
        else if (definition.Versions[0].Minor != 0)
        {
            definition.Versions.Insert(0, (0, definition.Description));
        }

        return definition;
    }

    private static string Kind(AttributeSyntax attribute) => attribute.Name.ToString().Split('.').Last().Replace("Attribute", string.Empty);

    private static ExpressionSyntax? AsExpression(CollectionElementSyntax element) => element as ExpressionElementSyntax is { } e ? e.Expression : null;

    // ------------------------------------------------------------------ what is written

    private static void Emit(SourceProductionContext production, ImmutableArray<Definition> definitions)
    {
        var ordered = definitions.OrderBy(static d => d.Name, StringComparer.Ordinal).ThenBy(static d => d.Major).ToArray();
        foreach (var definition in ordered)
        {
            foreach (var problem in definition.Problems)
            {
                production.ReportDiagnostic(problem);
            }

            production.AddSource($"NativeNames.{definition.Name}.g.cs", SourceText.From(Names(definition), Encoding.UTF8));
        }

        if (ordered.Length == 0)
        {
            return;
        }

        var b = new StringBuilder();
        Line(b, "// <auto-generated by Hearth.SchemaGen from the definitions under Native: do not edit. />");
        Line(b, "#nullable enable");
        Line(b, "namespace Hearth.Kernel.Native;");
        Line(b);
        Line(b, "/// <summary>The native schemas as the generator emitted them from their definitions: one text per minor version, in the form the schema files are kept in.</summary>");
        Line(b, "public static class NativeSchemas");
        Line(b, "{");
        var all = new List<string>();
        foreach (var definition in ordered)
        {
            foreach (var version in definition.Versions)
            {
                var member = Identifier(definition.Name) + "_" + definition.Major + "_" + version.Minor;
                all.Add(member);
                Line(b, $"    /// <summary>{definition.Name} {definition.Major}.{version.Minor}</summary>");
                Line(b, $"    public static readonly NativeSchemaFile {member} = new(\"{definition.Name}\", {definition.Major}, {version.Minor}, \"\"\"");
                b.Append(Json(definition, version.Minor, "    "));
                // The blank line keeps the file's final newline in the literal: the text is the schema file, byte for byte.
                Line(b);
                Line(b, "    \"\"\");");
            }
        }

        Line(b);
        Line(b, "    /// <summary>Every native schema, by name then version.</summary>");
        Line(b, $"    public static readonly IReadOnlyList<NativeSchemaFile> All = [{string.Join(", ", all)}];");
        Line(b, "}");
        production.AddSource("NativeSchemas.g.cs", SourceText.From(b.ToString(), Encoding.UTF8));
    }

    private static string Names(Definition definition)
    {
        var b = new StringBuilder();
        Line(b, "// <auto-generated by Hearth.SchemaGen from the definition: do not edit. />");
        Line(b, "#nullable enable");
        if (definition.Namespace.Length > 0)
        {
            Line(b, $"namespace {definition.Namespace};");
        }

        Line(b);
        Line(b, $"/// <summary>The names of {definition.Name}'s fields as the schema and the saved form write them, beside the ids the definition holds.</summary>");
        Line(b, $"{definition.Modifiers} partial class {definition.ClassName}");
        Line(b, "{");
        foreach (var field in definition.Fields)
        {
            Line(b, $"    /// <summary>The name of the field with id {field.Id}.</summary>");
            Line(b, $"    public const string {field.Member.Substring(0, field.Member.Length - "Field".Length)}Name = \"{Escape(field.Name)}\";");
        }

        Line(b, "}");
        return b.ToString();
    }

    /// <summary><c>core.entity</c> becomes <c>CoreEntity</c>.</summary>
    private static string Identifier(string name) =>
        string.Concat(name.Split('.').Select(static part => char.ToUpperInvariant(part[0]) + part.Substring(1)));

    /// <summary>The schema as JSON in the form the schema files are kept in: two spaces, a field to a line, each key where the files have it.</summary>
    private static string Json(Definition definition, int minor, string indent)
    {
        var b = new StringBuilder();
        Line(b, $"{indent}{{");
        Line(b, indent, "name", definition.Name);
        Line(b, indent, "major", definition.Major.ToString(CultureInfo.InvariantCulture), quoted: false);
        Line(b, indent, "minor", minor.ToString(CultureInfo.InvariantCulture), quoted: false);
        Line(b, indent, "description", definition.Versions.First(v => v.Minor == minor).Description);
        if (definition.Implements.Length > 0)
        {
            Line(b, $"{indent}  \"implements\": [{Items(definition.Implements)}],");
        }

        if (definition.Affordances.Length > 0)
        {
            Line(b, $"{indent}  \"affordances\": [{Items(definition.Affordances)}],");
        }

        var fields = definition.Fields.Where(f => f.Since <= minor).OrderBy(static f => f.Id).ToArray();
        Line(b, $"{indent}  \"fields\": [");
        for (var i = 0; i < fields.Length; i++)
        {
            var f = fields[i];
            b.Append($"{indent}    {{ \"id\": {f.Id}, \"name\": \"{Escape(f.Name)}\", \"type\": \"{Escape(f.Type)}\"");
            if (f.Default is { } defaults)
            {
                b.Append($", \"default\": {defaults}");
            }

            if (f.Replication.Length > 0)
            {
                b.Append($", \"replication\": \"{f.Replication}\"");
            }

            if (f.Unit is { } unit)
            {
                b.Append($", \"unit\": \"{Escape(unit)}\"");
            }

            if (f.Relation is { } relation)
            {
                b.Append($", \"relation\": {{ \"kind\": \"{relation.Kind}\", \"cardinality\": \"{relation.Cardinality}\", \"onRemoved\": \"{relation.OnRemoved}\" }}");
            }

            if (f.Hint is { } hint)
            {
                b.Append($", \"hint\": \"{Escape(hint)}\"");
            }

            b.Append(" }").Append(i < fields.Length - 1 ? "," : string.Empty).Append('\n');
        }

        var more = definition.Actions.Count > 0 || definition.Events.Count > 0;
        Line(b, $"{indent}  ]{(more ? "," : string.Empty)}");
        if (definition.Actions.Count > 0)
        {
            Line(b, $"{indent}  \"actions\": [");
            Ports(b, definition.Actions, indent);
            Line(b, $"{indent}  ]{(definition.Events.Count > 0 ? "," : string.Empty)}");
        }

        if (definition.Events.Count > 0)
        {
            Line(b, $"{indent}  \"events\": [");
            Ports(b, definition.Events, indent);
            Line(b, $"{indent}  ]");
        }

        Line(b, $"{indent}}}");
        return b.ToString();
    }

    private static string Items(string[] items) => string.Join(", ", items.Select(static i => "\"" + Escape(i) + "\""));

    /// <summary>A line ends with a line feed, whatever machine builds the kernel: the text is a schema file.</summary>
    private static void Line(StringBuilder b, string text) => b.Append(text).Append('\n');

    private static void Line(StringBuilder b) => b.Append('\n');

    private static void Line(StringBuilder b, string indent, string key, string value, bool quoted = true)
    {
        b.Append($"{indent}  \"{key}\": ");
        if (quoted)
        {
            b.Append('"').Append(Escape(value)).Append('"');
        }
        else
        {
            b.Append(value);
        }

        Line(b, ",");
    }

    private static void Ports(StringBuilder b, List<Port> ports, string indent)
    {
        var ordered = ports.OrderBy(static p => p.Id).ToArray();
        for (var i = 0; i < ordered.Length; i++)
        {
            b.Append($"{indent}    {{ \"id\": {ordered[i].Id}, \"name\": \"{Escape(ordered[i].Name)}\"");
            if (ordered[i].Parameters.Length > 0)
            {
                b.Append(", \"params\": { ");
                b.Append(string.Join(", ", ordered[i].Parameters.Select(static p => p.Split(':')).Select(static parts => $"\"{Escape(parts[0].Trim())}\": \"{Escape(parts[1].Trim())}\"")));
                b.Append(" }");
            }

            b.Append(" }").Append(i < ordered.Length - 1 ? "," : string.Empty).Append('\n');
        }
    }

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
}
