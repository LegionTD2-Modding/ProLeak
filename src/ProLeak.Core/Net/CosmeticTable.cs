using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace ProLeak.Core.Net;

public sealed class CosmeticTable
{
    private static readonly Lazy<CosmeticTable> Embedded = new(() =>
    {
        using var s = typeof(CosmeticTable).Assembly.GetManifestResourceStream("ProLeak.Core.Net.cosmetics.yml")
            ?? throw new InvalidOperationException("cosmetics.yml is not embedded");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    });

    private CosmeticTable(ISet<string> messages, ISet<string> fields, ISet<string> types, ISet<string> methods)
    {
        Messages = messages;
        Fields = fields;
        Types = types;
        Methods = methods;
    }

    public static CosmeticTable Default => Embedded.Value;

    public ISet<string> Messages { get; }
    public ISet<string> Fields { get; }
    public ISet<string> Types { get; }
    public ISet<string> Methods { get; }

    public static CosmeticTable Parse(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        var root = stream.Documents[0].RootNode as YamlMappingNode ?? throw new InvalidDataException("cosmetics.yml: the top level must be a mapping");
        ISet<string> List(string key)
        {
            if (!root.Children.TryGetValue(new YamlScalarNode(key), out var node)) { return new HashSet<string>(StringComparer.Ordinal); }
            var seq = node as YamlSequenceNode ?? throw new FormatException($"cosmetics.yml: {key} must be a list");
            return new HashSet<string>(seq.Children.Cast<YamlScalarNode>().Select(n => n.Value ?? ""), StringComparer.Ordinal);
        }
        return new CosmeticTable(List("messages"), List("fields"), List("types"), List("methods"));
    }

    public bool IsCosmeticMessage(string message) => Messages.Contains(message);
    public bool IsCosmeticField(string message, string field) => Fields.Contains(message + "." + field);
    public bool IsDeniedType(string fullName) => Types.Contains(fullName);
    public bool IsDeniedMethod(string fullName, string method) => Types.Contains(fullName) || Methods.Contains(fullName + ":" + method);
}
